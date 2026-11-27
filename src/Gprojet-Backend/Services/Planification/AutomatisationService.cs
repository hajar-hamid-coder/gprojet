using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Services.Organisation;

namespace Gprojet.Backend.Services.Planification;

public sealed class AutomatisationService(IAutomatisationRepository regles, IDroitsService droits) : IAutomatisationService
{
    public async Task CreerAsync(Projet projet, RegleAutomatisation saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerGestionAsync(projet, acteurId, jour, ct);
        await ExigerSaisieAsync(projet, saisie, jour, ct);
        saisie.ProjetId = projet.Id;
        regles.Ajouter(saisie);
    }

    public async Task ModifierAsync(Projet projet, RegleAutomatisation existante, RegleAutomatisation saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerGestionAsync(projet, acteurId, jour, ct);
        await ExigerSaisieAsync(projet, saisie, jour, ct);
        existante.Nom = saisie.Nom;
        existante.EstActive = saisie.EstActive;
        existante.Declencheur = saisie.Declencheur;
        existante.SiStatutId = saisie.SiStatutId;
        existante.SiPriorite = saisie.SiPriorite;
        existante.SiTypeTicketId = saisie.SiTypeTicketId;
        existante.SiBloquant = saisie.SiBloquant;
        existante.SiJoursInactif = saisie.SiJoursInactif;
        // Mise à jour en place par rang : supprimer puis réinsérer heurterait l'unicité (regle_id, ordre) dans le même enregistrement.
        var anciennes = existante.Actions.OrderBy(a => a.Ordre).ToList();
        var nouvelles = saisie.Actions.OrderBy(a => a.Ordre).ToList();
        for (var i = 0; i < nouvelles.Count; i++)
        {
            if (i >= anciennes.Count)
            {
                existante.Actions.Add(nouvelles[i]);
                continue;
            }

            anciennes[i].TypeAction = nouvelles[i].TypeAction;
            anciennes[i].AgentId = nouvelles[i].AgentId;
            anciennes[i].StatutId = nouvelles[i].StatutId;
            anciennes[i].Destinataire = nouvelles[i].Destinataire;
        }

        foreach (var enTrop in anciennes.Skip(nouvelles.Count))
        {
            regles.SupprimerAction(enTrop);
        }
    }

    public async Task SupprimerAsync(Projet projet, RegleAutomatisation regle, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerGestionAsync(projet, acteurId, jour, ct);
        regles.Supprimer(regle);
    }

    public bool EstSatisfaite(RegleAutomatisation regle, Ticket ticket, CategorieStatut categorie, int? joursDansStatut) =>
        (regle.SiStatutId is not { } statut || ticket.StatutId == statut)
        && (regle.SiPriorite is not { } priorite || ticket.Priorite == priorite)
        && (regle.SiTypeTicketId is not { } type || ticket.TypeTicketId == type)
        && (regle.SiBloquant is not { } bloquant || (ticket.EstBloquant && categorie != CategorieStatut.Termine) == bloquant)
        && (regle.SiJoursInactif is not { } jours || joursDansStatut > jours);

    public async Task<EffetsAutomatisation> AppliquerAsync(Projet projet, RegleAutomatisation regle, Ticket ticket, DateOnly jour, CancellationToken ct = default)
    {
        // Garde de périmètre : une règle ne touche qu'un ticket de son propre projet.
        if (regle.ProjetId != projet.Id || ticket.ProjetId != projet.Id)
        {
            throw new RegleMetierException("La règle et le ticket doivent appartenir au même projet.");
        }

        if (projet.Statut is StatutProjet.Cloture or StatutProjet.Archive)
        {
            throw new RegleMetierException("Un projet clôturé ou archivé est en lecture seule.");
        }

        var actions = regle.Actions.OrderBy(a => a.Ordre).ToList();
        foreach (var action in actions)
        {
            if (action is { TypeAction: TypeActionAutomatisation.Assigner, AgentId: { } agent } && !EstAssignable(projet, agent, jour))
            {
                throw new RegleMetierException("L'agent à assigner n'est plus un membre actif de l'équipe du projet.");
            }

            if (action is { TypeAction: TypeActionAutomatisation.ChangerStatut, StatutId: { } cible } && !await regles.MemeWorkflowAsync(ticket.StatutId, cible, ct))
            {
                throw new RegleMetierException("Le statut visé n'appartient pas au workflow du ticket.");
            }
        }

        var statutAvant = ticket.StatutId;
        var notifies = new List<Guid>();
        var escalades = new List<Guid>();
        foreach (var action in actions)
        {
            switch (action.TypeAction)
            {
                case TypeActionAutomatisation.Assigner:
                    ticket.AssigneId = action.AgentId;
                    break;
                case TypeActionAutomatisation.ChangerStatut:
                    ticket.StatutId = action.StatutId!.Value;
                    break;
                case TypeActionAutomatisation.Notifier:
                    var destinataire = action.Destinataire switch
                    {
                        DestinataireAutomatisation.ChefProjet => projet.ChefProjetId,
                        DestinataireAutomatisation.Assigne => ticket.AssigneId,
                        _ => ticket.RapporteurId,
                    };
                    if (destinataire is { } d)
                    {
                        notifies.Add(d);
                    }

                    break;
                default: // Escalader : priorité relevée d'un cran (jusqu'à CRITIQUE), chef de projet alerté.
                    if (ticket.Priorite < Priorite.Critique)
                    {
                        ticket.Priorite++;
                    }

                    if (projet.ChefProjetId is { } chef)
                    {
                        escalades.Add(chef);
                    }

                    break;
            }
        }

        return new(ticket.StatutId != statutAvant, notifies, escalades);
    }

    private async Task ExigerGestionAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct)
    {
        var detentrice = projet.EntitePorteuseId ?? projet.EntiteCreatriceId;
        if (projet.ChefProjetId != acteurId && !(await droits.EntitesAutoriseesAsync(acteurId, DroitDelegable.Affecter, jour, ct)).Any(e => e.Id == detentrice))
        {
            throw new AccesRefuseException("Seuls le chef de projet et le chef de l'entité détentrice (et ses délégataires) gèrent les règles d'automatisation.");
        }

        if (projet.Statut is StatutProjet.Cloture or StatutProjet.Archive)
        {
            throw new RegleMetierException("Un projet clôturé ou archivé est en lecture seule.");
        }
    }

    private async Task ExigerSaisieAsync(Projet projet, RegleAutomatisation saisie, DateOnly jour, CancellationToken ct)
    {
        if (saisie.SiStatutId is { } statut && !await regles.EstStatutDeTicketAsync(statut, ct))
        {
            throw new RequeteInvalideException("Le statut de la condition doit être un statut de ticket.");
        }

        if (saisie.SiTypeTicketId is { } type && !await regles.TypeTicketExisteAsync(type, ct))
        {
            throw new RequeteInvalideException("Type de ticket inconnu.");
        }

        foreach (var action in saisie.Actions)
        {
            if (action.AgentId is { } agent && !EstAssignable(projet, agent, jour))
            {
                throw new RequeteInvalideException("L'agent à assigner doit être un membre actif de l'équipe du projet.");
            }

            if (action.StatutId is { } cible && !await regles.EstStatutDeTicketAsync(cible, ct))
            {
                throw new RequeteInvalideException("Le statut visé doit être un statut de ticket.");
            }
        }
    }

    private static bool EstAssignable(Projet projet, Guid agentId, DateOnly jour) =>
        projet.MembreProjets.Any(m => m.AgentId == agentId && m.RoleProjet != RoleProjet.Observateur && m.EstActifLe(jour));
}
