using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Repositories.Commun;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Modelisation.Evenements;
using Gprojet.Backend.Services.Organisation;
using Gprojet.Backend.Services.Commun.Evenements;
using Gprojet.Backend.Services.Planification.Evenements;
using Gprojet.Backend.Services.Projets.Evenements;
using Gprojet.Backend.Services.Temps.Evenements;

namespace Gprojet.Backend.Services.Commun;

public sealed class NotificationService(
    INotificationRepository repository,
    IAbonnementRepository abonnements,
    ICommentaireRepository cibles,
    IPerimetreService perimetres,
    IHorloge horloge) : INotificationService
{
    private const string LienAffectations = "/projets/a-affecter";

    private sealed record Brouillon(Guid? Destinataire, Guid? Acteur, string Type, string Titre, string? Message, string Lien);

    private sealed record ChangementStatut(TypeCibleCommentaire Type, Guid CibleId, Guid ProjetId, Guid ActeurId, string Texte);

    public async Task<IReadOnlyList<Notification>> CreerPourAsync(IEvenementDomaine evenement, CancellationToken ct = default)
    {
        var creees = new List<Notification>();
        var brouillons = new List<Brouillon>(await RedigerAsync(evenement, ct));
        brouillons.AddRange(await AbonnesAsync(evenement, brouillons, ct));
        foreach (var b in brouillons)
        {
            if (b.Destinataire is not { } destinataire || destinataire == b.Acteur || !await repository.TypeActifAsync(destinataire, b.Type, ct))
            {
                continue;
            }

            var notification = new Notification { DestinataireId = destinataire, Type = b.Type, Titre = b.Titre, Message = b.Message, Lien = b.Lien };
            repository.Ajouter(notification);
            creees.Add(notification);
        }

        return creees;
    }

    // Les textes ne citent ni intitulé ni nom : seul le lien mène au contenu, et l'accès y reste soumis au périmètre du destinataire.
    private async Task<IReadOnlyList<Brouillon>> RedigerAsync(IEvenementDomaine evenement, CancellationToken ct)
    {
        switch (evenement)
        {
            case ProjetAffecte e:
                return [new(await Chef(e.EntiteCibleId, ct), e.ActeurId, TypesNotification.AffectationRecue, "Un projet attend votre réponse", null, LienAffectations)];
            case ProjetReaffecte e:
                return [new(await Chef(e.NouvelleCibleId, ct), e.ActeurId, TypesNotification.AffectationRecue, "Un projet attend votre réponse", null, LienAffectations),
                        new(await Chef(e.AncienneCibleId, ct), e.ActeurId, TypesNotification.AffectationReponse, "Une affectation vous a été retirée", Court(e.Motif), $"/projets/{e.ProjetId}")];
            case AffectationAcceptee e:
                return [new(await Chef(e.EntiteSourceId, ct), e.ActeurId, TypesNotification.AffectationReponse, "Une affectation a été acceptée", null, $"/projets/{e.ProjetId}")];
            case AffectationRenvoyee e:
                return [new(await Chef(e.EntiteSourceId, ct), e.ActeurId, TypesNotification.AffectationReponse, "Une affectation a été renvoyée", Court(e.Motif), $"/projets/{e.ProjetId}")];
            case AffectationAnnulee e:
                return [new(await Chef(e.EntiteCibleId, ct), e.ActeurId, TypesNotification.AffectationReponse, "Une affectation a été annulée", null, LienAffectations)];
            case AgentMentionne e:
                return [new(e.MentionneId, e.AuteurId, TypesNotification.Mention, "Vous avez été mentionné dans un commentaire", null, $"/projets/{e.ProjetId}")];
            case ValidationPhaseDemandee e:
                return [new(e.ValideurId, e.ActeurId, TypesNotification.ValidationDemandee, "Une phase attend votre validation", null, $"/projets/{e.ProjetId}/planification")];
            case PhaseValidee e:
                return [new(await repository.ChefProjetActifAsync(e.ProjetId, ct), e.ActeurId, TypesNotification.ValidationResultat, "Une phase a été validée", null, $"/projets/{e.ProjetId}/planification")];
            case PhaseRejetee e:
                return [new(await repository.ChefProjetActifAsync(e.ProjetId, ct), e.ActeurId, TypesNotification.ValidationResultat, "Une phase a été rejetée", Court(e.Motif), $"/projets/{e.ProjetId}/planification")];
            case ValidationModeleDemandee e:
                return [.. e.ValideurIds.Select(id => new Brouillon(id, e.ActeurId, TypesNotification.ValidationDemandee, "Un modèle attend votre validation", null, LienModelisation(e.ProjetId)))];
            case StatutModeleDecide e:
                var titreModele = e.Cible switch
                {
                    StatutModeleDomaine.Valide => "Un modèle a été validé",
                    StatutModeleDomaine.Fige => "Un modèle a été figé",
                    _ => "Un modèle a été renvoyé en brouillon",
                };
                return [new(await repository.ChefProjetActifAsync(e.ProjetId, ct), e.ActeurId, TypesNotification.ValidationResultat, titreModele,
                    e.Motif is null ? null : Court(e.Motif), LienModelisation(e.ProjetId))];
            case AlerteNonAffectation e:
                return [new(e.ResponsableId, null, TypesNotification.AlerteNonAffectation, "Un projet attend votre réponse depuis trop longtemps", $"{e.JoursEcoules} jour(s) sans réponse.", LienAffectations)];
            case AlerteChargeConsommee e:
                var titre = $"Charge consommée à {e.PctConsomme:0}% sur {e.ProjetCode}";
                var message = $"{e.Libelle} : {e.ConsommeJ:0.##} j consommés sur {e.EstimeJ:0.##} j estimés (seuil {e.SeuilPct:0}%).";
                return [.. new[] { e.ChefProjetId, e.ResponsableEntiteId }.Where(id => id is not null).Distinct()
                    .Select(id => new Brouillon(id, null, TypesNotification.AlerteCharge, titre, message, $"/projets/{e.ProjetId}"))];
            case FinProjetGlissee e:
                return [new(e.ChefProjetId, e.ActeurId, TypesNotification.FinProjetGlissee, "La fin prévue d'un projet a glissé",
                    $"Décalage de {e.GlissementJ} jour(s) ouvré(s) : fin prévue le {e.NouvelleFin:dd/MM/yyyy}.", $"/projets/{e.ProjetId}/planification")];
            case NotificationAutomatisation e:
                return [new(e.DestinataireId, null, TypesNotification.Automatisation,
                    e.Escalade ? "Un ticket a été escaladé par une règle d'automatisation" : "Une règle d'automatisation vous signale un ticket", null, $"/projets/{e.ProjetId}")];
            case BoucleAutomatisation e:
                return [new(e.ChefProjetId, null, TypesNotification.Automatisation, "Des règles d'automatisation se déclenchent en boucle",
                    "La chaîne a été arrêtée à la limite de profondeur : consultez le journal d'exécution des règles.", $"/projets/{e.ProjetId}")];
            default:
                return [];
        }
    }

    /// <summary>
    /// Abonnés de l'élément dont le statut change : agents actifs qui le voient encore dans leur périmètre, hors acteur et hors
    /// destinataires directs de l'événement (une seule notification par personne).
    /// </summary>
    private async Task<IReadOnlyList<Brouillon>> AbonnesAsync(IEvenementDomaine evenement, IReadOnlyList<Brouillon> directs, CancellationToken ct)
    {
        if (ChangementDeStatut(evenement) is not { } c)
        {
            return [];
        }

        var exclus = directs.Select(d => d.Destinataire).Where(d => d is not null).ToHashSet();
        var resultat = new List<Brouillon>();
        foreach (var agentId in (await abonnements.ListerAbonnesActifsAsync(c.Type, c.CibleId, ct)).Distinct())
        {
            if (agentId == c.ActeurId || exclus.Contains(agentId))
            {
                continue;
            }

            var perimetre = await perimetres.CalculerAsync(agentId, horloge.Aujourdhui, ct);
            if (await cibles.ProjetIdDeLaCibleAsync(c.Type, c.CibleId, perimetre, ct) is not null)
            {
                resultat.Add(new(agentId, c.ActeurId, TypesNotification.StatutSuivi, "Un élément que vous suivez a changé de statut", c.Texte, $"/projets/{c.ProjetId}"));
            }
        }

        return resultat;
    }

    private static ChangementStatut? ChangementDeStatut(IEvenementDomaine evenement) => evenement switch
    {
        PhaseValidee e => new(TypeCibleCommentaire.Phase, e.PhaseId, e.ProjetId, e.ActeurId, "La phase a été validée."),
        PhaseRejetee e => new(TypeCibleCommentaire.Phase, e.PhaseId, e.ProjetId, e.ActeurId, "La phase a été rejetée."),
        AffectationAcceptee e => new(TypeCibleCommentaire.Projet, e.ProjetId, e.ProjetId, e.ActeurId, "Le projet a été pris en charge par l'entité cible."),
        StatutElementModifie e => new(e.TypeCible, e.CibleId, e.ProjetId, e.ActeurId, $"{Nature(e.TypeCible)} : le statut a changé."),
        _ => null,
    };

    private static string Nature(TypeCibleCommentaire type) => type switch
    {
        TypeCibleCommentaire.Ticket => "Ticket",
        TypeCibleCommentaire.Tache => "Tâche",
        TypeCibleCommentaire.Phase => "Phase",
        _ => "Projet",
    };

    private static string LienModelisation(Guid projetId) => $"/projets/{projetId}/modelisation";

    private Task<Guid?> Chef(Guid entiteId, CancellationToken ct) => repository.ResponsableActifAsync(entiteId, ct);

    private static string? Court(string texte) => texte.Length <= 500 ? texte : texte[..500];

    public Task<PageResultat<Notification>> ListerAsync(Guid agentId, bool nonLuesSeulement, PageRequete page, CancellationToken ct = default) =>
        repository.ListerAsync(agentId, nonLuesSeulement, page, ct);

    public Task<int> CompterNonLuesAsync(Guid agentId, CancellationToken ct = default) => repository.CompterNonLuesAsync(agentId, ct);

    public async Task MarquerLueAsync(Guid agentId, Guid id, CancellationToken ct = default)
    {
        var notification = await repository.ObtenirAsync(id, agentId, ct) ?? throw new IntrouvableException("Notification introuvable.");
        Lire(notification, DateTimeOffset.UtcNow);
    }

    public async Task MarquerToutLuAsync(Guid agentId, CancellationToken ct = default)
    {
        var maintenant = DateTimeOffset.UtcNow;
        foreach (var n in await repository.ListerNonLuesSuiviesAsync(agentId, ct))
        {
            Lire(n, maintenant);
        }
    }

    private static void Lire(Notification notification, DateTimeOffset quand)
    {
        if (notification.EstLue)
        {
            return;
        }

        notification.EstLue = true;
        notification.DateLecture = quand;
    }

    public async Task<IReadOnlyList<(string Type, bool EstActive)>> ListerPreferencesAsync(Guid agentId, CancellationToken ct = default)
    {
        var desactives = (await repository.ListerPreferencesAsync(agentId, ct)).Where(p => !p.EstActive).Select(p => p.Type).ToHashSet();
        return [.. TypesNotification.Tous.Select(t => (t, !desactives.Contains(t)))];
    }

    public async Task DefinirPreferenceAsync(Guid agentId, string type, bool estActive, CancellationToken ct = default)
    {
        if (!TypesNotification.Tous.Contains(type))
        {
            throw new RequeteInvalideException($"Type de notification inconnu : {type}.");
        }

        var existante = (await repository.ListerPreferencesAsync(agentId, ct)).FirstOrDefault(p => p.Type == type);
        if (existante is null)
        {
            repository.AjouterPreference(new PreferenceNotification { AgentId = agentId, Type = type, EstActive = estActive });
        }
        else
        {
            existante.EstActive = estActive;
        }
    }

    public async Task<IReadOnlyList<ResumeNotifications>> ComposerResumesAsync(CancellationToken ct = default) =>
        [.. (await repository.ListerNonLuesActifsAsync(ct)).GroupBy(n => n.DestinataireId)
            .Select(g => new ResumeNotifications(g.First().Destinataire, [.. g]))];
}
