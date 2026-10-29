using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Planification;

public sealed class TicketService(ITicketRepository tickets, IWorkflowService workflows, ISuiviProjetService suivi) : ITicketService
{
    public async Task CreerAsync(Projet projet, Tache tache, Ticket saisie, int? rang, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureTachesAsync(projet, acteurId, jour, ct);
        ExigerAssigne(projet, saisie.AssigneId, jour);
        var type = await tickets.ObtenirTypeAsync(saisie.TypeTicketId, ct);
        if (type is not { Actif: true })
        {
            throw new RequeteInvalideException("Type de ticket inconnu ou inactif.");
        }

        saisie.StatutId = await tickets.StatutInitialIdAsync(type.WorkflowId, ct)
            ?? throw new RegleMetierException("Le workflow du type de ticket n'a pas de statut initial.");
        saisie.Numero = $"{projet.Code}-T{await tickets.ProchainNumeroAsync(projet.Id, ct)}";
        saisie.ProjetId = projet.Id;
        saisie.TacheId = tache.Id;
        saisie.RapporteurId = acteurId;
        tickets.Ajouter(saisie);
        var liste = await tickets.ListerSuivisDeLaTacheAsync(tache.Id, ct);
        liste.Insert(Math.Clamp((rang ?? int.MaxValue) - 1, 0, liste.Count), saisie);
        Renumeroter(liste);
    }

    public async Task ModifierAsync(Projet projet, Ticket existant, Ticket saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureTachesAsync(projet, acteurId, jour, ct);
        if (saisie.AssigneId != existant.AssigneId)
        {
            ExigerAssigne(projet, saisie.AssigneId, jour);
        }

        existant.Titre = saisie.Titre;
        existant.Description = saisie.Description;
        existant.Priorite = saisie.Priorite;
        existant.Severite = saisie.Severite;
        existant.EstBloquant = saisie.EstBloquant;
        existant.Environnement = saisie.Environnement;
        existant.EtapesReproduction = saisie.EtapesReproduction;
        existant.CriteresAcceptation = saisie.CriteresAcceptation;
        existant.EstimationH = saisie.EstimationH;
        existant.ResteAFaireH = saisie.ResteAFaireH;
        existant.DateEcheance = saisie.DateEcheance;
        existant.AssigneId = saisie.AssigneId;
    }

    public async Task DeplacerAsync(Projet projet, Ticket ticket, int rang, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureTachesAsync(projet, acteurId, jour, ct);
        var liste = await tickets.ListerSuivisDeLaTacheAsync(ticket.TacheId, ct);
        var courant = liste.Single(t => t.Id == ticket.Id);
        liste.Remove(courant);
        liste.Insert(Math.Clamp(rang - 1, 0, liste.Count), courant);
        Renumeroter(liste);
    }

    public async Task TransiterAsync(Projet projet, Ticket ticket, Guid statutVersId, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureTachesAsync(projet, acteurId, jour, ct);
        var decision = await workflows.PeutTransiterAsync(projet.Id, ticket.StatutId, statutVersId, acteurId, ct);
        if (!decision.Autorise)
        {
            throw new RegleMetierException(decision.Motif!);
        }

        ticket.StatutId = statutVersId;
    }

    public async Task SupprimerAsync(Projet projet, Ticket ticket, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureTachesAsync(projet, acteurId, jour, ct);
        if (await tickets.ATempsSaisiAsync(ticket.Id, ct))
        {
            throw new ConflitException("Du temps a été saisi sur ce ticket : il ne peut pas être supprimé.");
        }

        tickets.Supprimer(ticket);
        Renumeroter((await tickets.ListerSuivisDeLaTacheAsync(ticket.TacheId, ct)).Where(t => t.Id != ticket.Id).ToList());
    }

    public async Task AjouterLienAsync(Projet projet, Ticket source, Ticket cible, TypeLienTicket type, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureTachesAsync(projet, acteurId, jour, ct);
        if (source.Id == cible.Id)
        {
            throw new RequeteInvalideException("Un ticket ne peut pas être lié à lui-même.");
        }

        if (source.ProjetId != cible.ProjetId)
        {
            throw new RequeteInvalideException("Les deux tickets doivent appartenir au même projet.");
        }

        if (await tickets.LienExisteAsync(source.Id, cible.Id, type, ct))
        {
            throw new ConflitException("Ces deux tickets ont déjà ce lien dans ce sens.");
        }

        tickets.AjouterLien(new LienTicket { SourceId = source.Id, CibleId = cible.Id, TypeLien = type });
    }

    public async Task SupprimerLienAsync(Projet projet, LienTicket lien, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureTachesAsync(projet, acteurId, jour, ct);
        tickets.SupprimerLien(lien);
    }

    private static void Renumeroter(List<Ticket> liste)
    {
        for (var i = 0; i < liste.Count; i++)
        {
            liste[i].Rang = i + 1;
        }
    }

    private static void ExigerAssigne(Projet projet, Guid? assigneId, DateOnly jour)
    {
        if (assigneId is { } id
            && !projet.MembreProjets.Any(m => m.AgentId == id && m.RoleProjet != RoleProjet.Observateur && m.EstActifLe(jour)))
        {
            throw new RequeteInvalideException("L'assigné doit être un membre actif de l'équipe du projet.");
        }
    }
}
