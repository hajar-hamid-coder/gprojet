using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Services.Organisation;
using Gprojet.Backend.Services.Projets;
using Gprojet.Backend.Services.Securite;

namespace Gprojet.Backend.Services.Planification;

public sealed class ValidationPhaseService(
    IPhaseRepository phases,
    IEntiteOrganisationnelleRepository entites,
    ISuiviProjetService suivi,
    IDroitsService droits,
    IChecklistSecuriteService securite) : IValidationPhaseService
{
    public async Task DemarrerAsync(Projet projet, Phase phase, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (phase.Statut != StatutPhase.AVenir)
        {
            throw new RegleMetierException("Seule une phase à venir peut démarrer.");
        }

        var precedente = (await phases.ListerSuiviesAsync(projet.Id, ct)).FirstOrDefault(p => p.Ordre == phase.Ordre - 1);
        if (precedente is not null && precedente.Statut != StatutPhase.Validee)
        {
            switch (phase.ModeEnchainement)
            {
                case ModeEnchainement.Sequentiel:
                    throw new RegleMetierException($"Enchaînement séquentiel : la phase « {precedente.Nom} » doit d'abord être validée.");
                case ModeEnchainement.Chevauchement when precedente.AvancementPct < (phase.PctMinChevauchement ?? 100m):
                    throw new RegleMetierException(
                        $"Chevauchement : la phase « {precedente.Nom} » doit atteindre {phase.PctMinChevauchement:0.##} % d'avancement (actuellement {precedente.AvancementPct:0.##} %).");
            }
        }

        phase.Statut = StatutPhase.EnCours;
        phase.DateDebutReelle ??= jour;
    }

    public async Task<ValidationPhase> SoumettreAsync(Projet projet, Phase phase, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (phase.Statut != StatutPhase.EnCours)
        {
            throw new RegleMetierException("Seule une phase en cours peut être soumise à validation.");
        }

        await securite.ExigerCompletesAsync(phase, ct);
        var historique = await phases.ListerValidationsAsync(phase.Id, ct);
        var tour = (short)(historique.Count == 0 ? 1 : historique.Max(v => v.Tour) + 1);
        var niveau = OuvrirNiveau(phase, tour, 1, await NiveauxAsync(projet, ct));
        phase.Statut = StatutPhase.EnValidation;
        return niveau;
    }

    public async Task<ResultatDecisionPhase> DeciderAsync(Projet projet, Phase phase, bool approuver, string? commentaire, Guid acteurId,
        DateTimeOffset maintenant, DateOnly jour, CancellationToken ct = default)
    {
        if (projet.Statut is StatutProjet.Cloture or StatutProjet.Archive)
        {
            throw new RegleMetierException("Un projet clôturé ou archivé est en lecture seule.");
        }

        if (phase.Statut != StatutPhase.EnValidation)
        {
            throw new RegleMetierException("Cette phase n'est pas en attente de validation.");
        }

        var historique = await phases.ListerValidationsAsync(phase.Id, ct);
        var tour = historique.Max(v => v.Tour);
        var duTour = historique.Where(v => v.Tour == tour).ToList();
        var enAttente = duTour.Single(v => v.Decision == DecisionValidation.EnAttente);
        // Circuit recalculé à la décision : si le projet a changé de détentrice depuis la soumission, ce sont ses chefs actuels qui décident.
        var niveaux = await NiveauxAsync(projet, ct);
        var entite = niveaux[Math.Min(enAttente.OrdreNiveau, niveaux.Count) - 1];
        if (!await droits.PeutAsync(acteurId, DroitDelegable.Valider, entite.Chemin, jour, ct))
        {
            throw new AccesRefuseException("Seuls le chef de l'entité du niveau (ou un chef au-dessus) et ses délégataires habilités à valider décident de ce niveau.");
        }

        if (duTour.Single(v => v.OrdreNiveau == 1).CreePar == acteurId)
        {
            throw new AccesRefuseException("Le soumetteur d'une phase ne peut pas valider sa propre soumission.");
        }

        if (!approuver && string.IsNullOrWhiteSpace(commentaire))
        {
            throw new RequeteInvalideException("Un rejet doit être motivé.");
        }

        if (approuver && enAttente.OrdreNiveau >= niveaux.Count)
        {
            await securite.ExigerCompletesAsync(phase, ct);
        }

        enAttente.Decision = approuver ? DecisionValidation.Approuvee : DecisionValidation.Rejetee;
        enAttente.Commentaire = string.IsNullOrWhiteSpace(commentaire) ? null : commentaire.Trim();
        enAttente.DateDecision = maintenant;
        if (!approuver)
        {
            phase.Statut = StatutPhase.EnCours;
            return new(enAttente, null);
        }

        if (enAttente.OrdreNiveau < niveaux.Count)
        {
            return new(enAttente, OuvrirNiveau(phase, tour, (short)(enAttente.OrdreNiveau + 1), niveaux));
        }

        phase.Statut = StatutPhase.Validee;
        phase.DateFinReelle = jour;
        return new(enAttente, null);
    }

    private ValidationPhase OuvrirNiveau(Phase phase, short tour, short ordre, IReadOnlyList<EntiteOrganisationnelle> niveaux)
    {
        var entite = niveaux[ordre - 1];
        var valideur = entite.ResponsableId
            ?? throw new RegleMetierException($"L'entité « {entite.Libelle} » n'a pas de chef pour valider la phase.");
        var ligne = new ValidationPhase { PhaseId = phase.Id, Tour = tour, OrdreNiveau = ordre, ValideurId = valideur };
        phases.AjouterValidation(ligne);
        return ligne;
    }

    /// <summary>Entités dont le chef valide, dans l'ordre du circuit.</summary>
    private async Task<IReadOnlyList<EntiteOrganisationnelle>> NiveauxAsync(Projet projet, CancellationToken ct)
    {
        var detentrice = (projet.EntitePorteuseId is null ? projet.EntiteCreatrice : projet.EntitePorteuse)
            ?? throw new InvalidOperationException("Le projet doit être chargé avec ses entités (VerrouillerPourSuiviAsync).");
        if (detentrice.Niveau == NiveauEntite.Service && detentrice.ParentId is { } parentId
            && await phases.ValidationDivisionActiveAsync(ct)
            && await entites.GetByIdAsync(parentId, ct) is { } division)
        {
            return [detentrice, division];
        }

        return [detentrice];
    }

    private async Task ExigerEcritureAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct)
    {
        if (!await suivi.PeutEcrireAsync(projet, acteurId, jour, ct))
        {
            throw projet.Statut is StatutProjet.Cloture or StatutProjet.Archive
                ? new RegleMetierException("Un projet clôturé ou archivé est en lecture seule.")
                : new AccesRefuseException("Seuls le chef de l'entité détentrice (et ses délégataires), le chef de projet et les membres de l'équipe démarrent et soumettent les phases.");
        }
    }
}
