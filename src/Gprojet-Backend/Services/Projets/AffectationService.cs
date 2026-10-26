using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Services.Projets.Evenements;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Organisation;

namespace Gprojet.Backend.Services.Projets;

/// <summary>
/// Invariant de la chaîne : <c>precedente_id</c> désigne toujours l'affectation acceptée qui a amené le projet à l'entité
/// source (null si la source est l'entité créatrice). Un renvoi ou une annulation réactive donc simplement la précédente.
/// </summary>
public sealed class AffectationService(
    IProjetRepository projets,
    IEntiteOrganisationnelleRepository entites,
    IDroitsService droits) : IAffectationService
{
    public async Task<TransitionAffectation> AffecterAsync(Projet projet, AffectationProjet saisie, Guid acteurId, DateTimeOffset maintenant, DateOnly jour, CancellationToken ct = default)
    {
        var detentriceId = projet.EntitePorteuseId ?? projet.EntiteCreatriceId;
        await ExigerDroitAsync(acteurId, detentriceId, jour, "Seuls le chef de l'entité qui détient le projet et ses délégataires (droit d'affecter) l'affectent.", ct);
        if (projet.AffectationProjets.Any(a => a.Statut == StatutAffectation.EnAttente))
        {
            throw new ConflitException("Le projet a déjà une affectation en attente de réponse : annulez-la ou réaffectez-la.");
        }

        if (projet.Statut != StatutProjet.EnAffectation)
        {
            throw new RegleMetierException("Seul un projet en affectation peut être affecté.");
        }

        var cible = await CibleAsync(detentriceId, saisie.EntiteCibleId, ct);
        var precedente = projet.AffectationProjets.SingleOrDefault(a => a.EstActive);
        if (precedente is not null)
        {
            precedente.EstActive = false;
        }

        var nouvelle = Nouvelle(projet, saisie, detentriceId, cible, precedente?.Id, acteurId, maintenant);
        return new(nouvelle, new ProjetAffecte(projet.Id, nouvelle.Id, detentriceId, cible.Id, acteurId), () => projets.AjouterAffectation(nouvelle));
    }

    public async Task<TransitionAffectation> AccepterAsync(Projet projet, Guid affectationId, Guid acteurId, DateTimeOffset maintenant, DateOnly jour, CancellationToken ct = default)
    {
        var affectation = EnAttente(projet, affectationId);
        await ExigerDroitAsync(acteurId, affectation.EntiteCibleId, jour, "Seuls le chef de l'entité cible et ses délégataires (droit d'affecter) acceptent l'affectation.", ct);
        var cible = await entites.GetByIdAsync(affectation.EntiteCibleId, ct)
                    ?? throw new RegleMetierException("L'entité cible n'existe plus.");

        affectation.Statut = StatutAffectation.Acceptee;
        affectation.ReponduParId = acteurId;
        affectation.DateReponse = maintenant;
        projet.EntitePorteuseId = cible.Id;
        projet.CheminEntite = cible.Chemin;
        projet.Statut = cible.Niveau == NiveauEntite.Service ? StatutProjet.EnCours : StatutProjet.EnAffectation;
        return new(affectation, new AffectationAcceptee(projet.Id, affectation.Id, affectation.EntiteSourceId, cible.Id, acteurId), null);
    }

    public async Task<TransitionAffectation> RenvoyerAsync(Projet projet, Guid affectationId, string motif, Guid acteurId, DateTimeOffset maintenant, DateOnly jour, CancellationToken ct = default)
    {
        Exiger(motif, "Le motif du renvoi est obligatoire.");
        var affectation = EnAttente(projet, affectationId);
        await ExigerDroitAsync(acteurId, affectation.EntiteCibleId, jour, "Seuls le chef de l'entité cible et ses délégataires (droit d'affecter) renvoient l'affectation.", ct);

        affectation.Statut = StatutAffectation.Renvoyee;
        affectation.MotifReponse = motif.Trim();
        affectation.ReponduParId = acteurId;
        affectation.DateReponse = maintenant;
        var precedente = await RevenirALaSourceAsync(projet, affectation, ct);
        return new(
            affectation,
            new AffectationRenvoyee(projet.Id, affectation.Id, affectation.EntiteSourceId, affectation.EntiteCibleId, acteurId, affectation.MotifReponse),
            precedente is null ? null : () => precedente.EstActive = true);
    }

    public async Task<TransitionAffectation> AnnulerAsync(Projet projet, Guid affectationId, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        var affectation = EnAttente(projet, affectationId);
        await ExigerDroitAsync(acteurId, affectation.EntiteSourceId, jour, "Seuls le chef de l'entité émettrice et ses délégataires (droit d'affecter) annulent l'affectation.", ct);

        affectation.Statut = StatutAffectation.Annulee;
        var precedente = await RevenirALaSourceAsync(projet, affectation, ct);
        return new(
            affectation,
            new AffectationAnnulee(projet.Id, affectation.Id, affectation.EntiteSourceId, affectation.EntiteCibleId, acteurId),
            precedente is null ? null : () => precedente.EstActive = true);
    }

    public async Task<TransitionAffectation> ReaffecterAsync(Projet projet, Guid affectationId, AffectationProjet saisie, string motif, Guid acteurId, DateTimeOffset maintenant, DateOnly jour, CancellationToken ct = default)
    {
        Exiger(motif, "Le motif de la réaffectation est obligatoire.");
        var ancienne = Trouver(projet, affectationId);
        // Active = la plus récente de la chaîne : une affectation acceptée puis redescendue plus bas n'est plus active.
        if (!ancienne.EstActive || ancienne.Statut is not (StatutAffectation.EnAttente or StatutAffectation.Acceptee))
        {
            throw new ConflitException("Seule l'affectation active du projet (en attente, ou acceptée sans affectation plus bas) peut être réaffectée.");
        }

        await ExigerDroitAsync(acteurId, ancienne.EntiteSourceId, jour, "Seuls le chef de l'entité émettrice et ses délégataires (droit d'affecter) réaffectent le projet.", ct);
        if (saisie.EntiteCibleId == ancienne.EntiteCibleId)
        {
            throw new RegleMetierException("La nouvelle cible doit être différente de l'actuelle.");
        }

        var cible = await CibleAsync(ancienne.EntiteSourceId, saisie.EntiteCibleId, ct);
        ancienne.Statut = StatutAffectation.Annulee;
        ancienne.MotifReponse = motif.Trim();
        await RevenirALaSourceAsync(projet, ancienne, ct);

        // precedente_id = celle de l'ancienne (l'acceptée qui a amené le projet à la source), pas l'ancienne annulée :
        // un renvoi de la nouvelle ramène ainsi le projet à l'émetteur en réactivant la bonne affectation.
        var nouvelle = Nouvelle(projet, saisie, ancienne.EntiteSourceId, cible, ancienne.PrecedenteId, acteurId, maintenant);
        return new(
            nouvelle,
            new ProjetReaffecte(projet.Id, ancienne.Id, nouvelle.Id, ancienne.EntiteSourceId, ancienne.EntiteCibleId, cible.Id, acteurId, ancienne.MotifReponse),
            () => projets.AjouterAffectation(nouvelle));
    }

    private static AffectationProjet Nouvelle(Projet projet, AffectationProjet saisie, Guid sourceId, EntiteOrganisationnelle cible, Guid? precedenteId, Guid acteurId, DateTimeOffset maintenant) => new()
    {
        ProjetId = projet.Id,
        PrecedenteId = precedenteId,
        EntiteSourceId = sourceId,
        EntiteCibleId = cible.Id,
        NiveauCible = cible.Niveau == NiveauEntite.Service ? NiveauCible.Service : NiveauCible.Division,
        Statut = StatutAffectation.EnAttente,
        Instructions = saisie.Instructions,
        EcheanceSouhaitee = saisie.EcheanceSouhaitee,
        ChargePrevueJh = saisie.ChargePrevueJh,
        AffecteParId = acteurId,
        DateAffectation = maintenant,
        EstActive = true,
    };

    /// <summary>Cible = sous-entité directe active de la source, de niveau division ou service (la cascade ne saute pas de niveau).</summary>
    private async Task<EntiteOrganisationnelle> CibleAsync(Guid sourceId, Guid cibleId, CancellationToken ct)
    {
        var cible = await entites.GetByIdAsync(cibleId, ct) ?? throw new RequeteInvalideException("Entité cible inconnue.");
        if (cible.ParentId != sourceId || !cible.Actif || cible.Niveau == NiveauEntite.Direction)
        {
            throw new RegleMetierException("La cible doit être une sous-entité directe et active de l'entité qui affecte (division ou service).");
        }

        return cible;
    }

    /// <summary>
    /// Désactive <paramref name="affectation"/> et rend le projet à sa source (EN_AFFECTATION, chemin de la source ; porteuse
    /// vide si la source est l'entité créatrice qui ne l'a jamais porté). Renvoie l'affectation précédente à réactiver.
    /// </summary>
    private async Task<AffectationProjet?> RevenirALaSourceAsync(Projet projet, AffectationProjet affectation, CancellationToken ct)
    {
        var source = await entites.GetByIdAsync(affectation.EntiteSourceId, ct)
                     ?? throw new RegleMetierException("L'entité source n'existe plus.");
        var precedente = projet.AffectationProjets.FirstOrDefault(a => a.Id == affectation.PrecedenteId);

        affectation.EstActive = false;
        projet.EntitePorteuseId = precedente is null && source.Id == projet.EntiteCreatriceId ? null : source.Id;
        projet.CheminEntite = source.Chemin;
        projet.Statut = StatutProjet.EnAffectation;
        return precedente;
    }

    private async Task ExigerDroitAsync(Guid acteurId, Guid entiteId, DateOnly jour, string refus, CancellationToken ct)
    {
        var autorisees = await droits.EntitesAutoriseesAsync(acteurId, DroitDelegable.Affecter, jour, ct);
        if (!autorisees.Any(e => e.Id == entiteId))
        {
            throw new AccesRefuseException(refus);
        }
    }

    private static AffectationProjet Trouver(Projet projet, Guid affectationId) =>
        projet.AffectationProjets.FirstOrDefault(a => a.Id == affectationId) ?? throw new IntrouvableException("Affectation introuvable.");

    private static AffectationProjet EnAttente(Projet projet, Guid affectationId)
    {
        var affectation = Trouver(projet, affectationId);
        return affectation is { EstActive: true, Statut: StatutAffectation.EnAttente }
            ? affectation
            : throw new ConflitException("Cette affectation n'est plus en attente de réponse.");
    }

    private static void Exiger(string? motif, string message)
    {
        if (string.IsNullOrWhiteSpace(motif))
        {
            throw new RequeteInvalideException(message);
        }
    }
}
