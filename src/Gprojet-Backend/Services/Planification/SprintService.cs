using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Planification;

public sealed class SprintService(
    ISprintRepository sprints,
    ISuiviProjetService suivi,
    ITicketService tickets,
    ICalendrierRepository calendrier,
    IAbsenceRepository absences,
    IHorloge horloge) : ISprintService
{
    public async Task CreerAsync(Projet projet, Phase phase, Sprint saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        await ExigerPlacementAsync(phase, saisie.DateDebut, saisie.DateFin, Guid.Empty, ct);
        saisie.ProjetId = projet.Id;
        saisie.PhaseId = phase.Id;
        saisie.Numero = await sprints.ProchainNumeroAsync(projet.Id, ct);
        saisie.Statut = StatutSprint.Planifie;
        sprints.Ajouter(saisie);
    }

    public async Task ModifierAsync(Projet projet, Sprint existant, Phase phase, Sprint saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        var deplace = phase.Id != existant.PhaseId || saisie.DateDebut != existant.DateDebut || saisie.DateFin != existant.DateFin;
        if (deplace)
        {
            ExigerPlanifie(existant, "La phase et les dates ne changent plus une fois le sprint démarré.");
            await ExigerPlacementAsync(phase, saisie.DateDebut, saisie.DateFin, existant.Id, ct);
            existant.PhaseId = phase.Id;
            existant.DateDebut = saisie.DateDebut;
            existant.DateFin = saisie.DateFin;
        }

        existant.Nom = saisie.Nom;
        existant.Objectif = saisie.Objectif;
    }

    public async Task SupprimerAsync(Projet projet, Sprint sprint, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerPlanifie(sprint, "Seul un sprint planifié peut être supprimé.");
        sprints.Supprimer(sprint);
    }

    public async Task DefinirMembresAsync(Projet projet, Sprint sprint, IReadOnlyList<(Guid AgentId, decimal? DisponibiliteJh)> membres, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerNonCloture(sprint);
        foreach (var (agentId, _) in membres)
        {
            if (!projet.MembreProjets.Any(m => m.AgentId == agentId && m.EstActifLe(jour)))
            {
                throw new RequeteInvalideException("Chaque membre du sprint doit être un membre actif de l'équipe du projet.");
            }
        }

        var existants = await sprints.ListerMembresAsync(sprint.Id, ct);
        foreach (var e in existants.Where(e => membres.All(m => m.AgentId != e.AgentId)))
        {
            sprints.Supprimer(e);
        }

        var ouvres = membres.Any(m => m.DisponibiliteJh is null) ? await JoursOuvresAsync(sprint.DateDebut, sprint.DateFin, ct) : [];
        foreach (var (agentId, dispo) in membres)
        {
            var valeur = dispo ?? CalculSprint.DisponibiliteParDefaut(ouvres,
                (await absences.ListerAsync(agentId, sprint.DateDebut, sprint.DateFin, ct)).Select(a => (a.DateDebut, a.DateFin, a.DemiJournee)));
            if (existants.FirstOrDefault(e => e.AgentId == agentId) is { } existant)
            {
                existant.DisponibiliteJh = valeur;
            }
            else
            {
                sprints.Ajouter(new SprintMembre { SprintId = sprint.Id, AgentId = agentId, DisponibiliteJh = valeur });
            }
        }
    }

    public async Task AjouterTicketAsync(Projet projet, Sprint sprint, Ticket ticket, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerNonCloture(sprint);
        if (await sprints.ObtenirTicketAsync(sprint.Id, ticket.Id, ct) is not null)
        {
            throw new ConflitException("Ce ticket est déjà dans le sprint.");
        }

        if (await sprints.TicketDansSprintOuvertAsync(ticket.Id, sprint.Id, ct))
        {
            throw new ConflitException("Ce ticket est déjà dans un autre sprint non clôturé.");
        }

        sprints.Ajouter(new SprintTicket { SprintId = sprint.Id, TicketId = ticket.Id, AjouteLe = jour });
    }

    public async Task RetirerTicketAsync(Projet projet, Sprint sprint, SprintTicket ticket, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerPlanifie(sprint, "Un ticket ne se retire que d'un sprint planifié (sinon le burndown perdrait son périmètre).");
        sprints.Supprimer(ticket);
    }

    public async Task DemarrerAsync(Projet projet, Sprint sprint, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerPlanifie(sprint, "Seul un sprint planifié peut démarrer.");
        if (await sprints.ASprintEnCoursAsync(projet.Id, sprint.Id, ct))
        {
            throw new ConflitException("Un autre sprint du projet est déjà en cours.");
        }

        sprint.Statut = StatutSprint.EnCours;
    }

    public async Task CloturerAsync(Projet projet, Sprint sprint, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (sprint.Statut != StatutSprint.EnCours)
        {
            throw new RegleMetierException("Seul un sprint en cours peut être clôturé.");
        }

        var liste = await sprints.ListerTicketsAsync(sprint.Id, ct);
        sprint.PointsEngages = liste.Sum(t => t.Points ?? 0m);
        sprint.PointsTermines = liste.Where(t => t.Ticket.Statut.Categorie == CategorieStatut.Termine).Sum(t => t.Points ?? 0m);
        sprint.Statut = StatutSprint.Termine;
    }

    public async Task VoterAsync(Projet projet, Sprint sprint, SprintTicket ticket, decimal valeur, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerNonCloture(sprint);
        if (ticket.PokerRevele)
        {
            throw new RegleMetierException("Les votes sont révélés : ouvrir un nouveau tour pour revoter.");
        }

        var votes = await sprints.ListerVotesAsync(ticket.Id, ct);
        if (votes.FirstOrDefault(v => v.AgentId == acteurId) is { } existant)
        {
            existant.Valeur = valeur;
        }
        else
        {
            sprints.Ajouter(new VotePoker { SprintTicketId = ticket.Id, AgentId = acteurId, Valeur = valeur });
        }
    }

    public async Task RevelerAsync(Projet projet, Sprint sprint, SprintTicket ticket, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerNonCloture(sprint);
        if ((await sprints.ListerVotesAsync(ticket.Id, ct)).Count == 0)
        {
            throw new RegleMetierException("Aucun vote à révéler.");
        }

        ticket.PokerRevele = true;
    }

    public async Task NouveauTourAsync(Projet projet, Sprint sprint, SprintTicket ticket, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerNonCloture(sprint);
        foreach (var vote in await sprints.ListerVotesAsync(ticket.Id, ct))
        {
            sprints.Supprimer(vote);
        }

        ticket.PokerRevele = false;
    }

    public async Task ValiderPointsAsync(Projet projet, Sprint sprint, SprintTicket ticket, decimal points, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerNonCloture(sprint);
        if (!ticket.PokerRevele)
        {
            throw new RegleMetierException("Révéler les votes avant de retenir les points.");
        }

        ticket.Points = points;
    }

    public async Task<EtatPoker> EtatPokerAsync(SprintTicket ticket, Guid lecteurId, CancellationToken ct = default)
    {
        var votes = await sprints.ListerVotesAsync(ticket.Id, ct);
        var stats = ticket.PokerRevele ? CalculSprint.StatistiquesVotes([.. votes.Select(v => v.Valeur)]) : null;
        return new EtatPoker(
            ticket.PokerRevele,
            ticket.Points,
            [.. votes.Select(v => (v.AgentId, ticket.PokerRevele || v.AgentId == lecteurId ? (decimal?)v.Valeur : null))],
            stats);
    }

    public async Task AjouterPointAsync(Projet projet, Sprint sprint, PointRetrospective saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        saisie.SprintId = sprint.Id;
        saisie.AuteurId = acteurId;
        saisie.Texte = saisie.Texte.Trim();
        sprints.Ajouter(saisie);
    }

    public async Task SupprimerPointAsync(Projet projet, PointRetrospective point, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        sprints.Supprimer(point);
    }

    public async Task ActionVersTicketAsync(Projet projet, PointRetrospective point, Tache tache, Ticket saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (point.TypePoint != TypePointRetrospective.Action)
        {
            throw new RegleMetierException("Seule une action devient un ticket.");
        }

        if (point.TicketId is not null)
        {
            throw new ConflitException("Cette action a déjà son ticket.");
        }

        await tickets.CreerAsync(projet, tache, saisie, null, acteurId, jour, ct);
        point.TicketId = saisie.Id;
    }

    public async Task<IReadOnlyList<JourSprint>> SuivreAsync(Sprint sprint, CancellationToken ct = default)
    {
        var jours = await JoursOuvresAsync(sprint.DateDebut, sprint.DateFin, ct);
        var liste = await sprints.ListerTicketsAsync(sprint.Id, ct);
        var changements = (await sprints.ListerChangementsStatutAsync([.. liste.Select(t => t.TicketId)], ct)).ToLookup(c => c.TicketId);
        var categories = await sprints.CategoriesAsync([.. changements.SelectMany(g => g).Select(c => c.StatutId).Distinct()], ct);
        var historiques = liste.Select(t => new TicketSprintHistorique(
            t.Points ?? 0m,
            t.AjouteLe,
            CategorieStatut.AFaire,
            [.. changements[t.TicketId].Where(c => categories.ContainsKey(c.StatutId)).Select(c => new ChangementCategorie(horloge.DateDe(c.Instant), categories[c.StatutId]))])).ToList();
        return CalculSprint.Suivre(jours, historiques, sprint.Statut == StatutSprint.Termine ? DateOnly.MaxValue : horloge.Aujourdhui);
    }

    private async Task ExigerPlacementAsync(Phase phase, DateOnly debut, DateOnly fin, Guid sprintId, CancellationToken ct)
    {
        if ((phase.DateDebutPrevue is { } d && debut < d) || (phase.DateFinPrevue is { } f && fin > f))
        {
            throw new RegleMetierException("Le sprint doit tenir dans les dates prévues de sa phase.");
        }

        if (await sprints.ARecoupementAsync(phase.Id, debut, fin, sprintId, ct))
        {
            throw new RegleMetierException("Le sprint recouvre un autre sprint de la même phase.");
        }
    }

    private async Task<IReadOnlyList<DateOnly>> JoursOuvresAsync(DateOnly debut, DateOnly fin, CancellationToken ct)
    {
        var feries = (await calendrier.ListerAsync(debut, fin, ct)).Select(j => j.DateFerie).ToHashSet();
        var cal = new CalendrierOuvre(debut, await calendrier.ObtenirJoursSemaineOuvresAsync(ct), feries);
        List<DateOnly> jours = [];
        for (var jour = debut; jour <= fin; jour = jour.AddDays(1))
        {
            if (cal.EstOuvre(jour))
            {
                jours.Add(jour);
            }
        }

        return jours;
    }

    private static void ExigerPlanifie(Sprint sprint, string message)
    {
        if (sprint.Statut != StatutSprint.Planifie)
        {
            throw new RegleMetierException(message);
        }
    }

    private static void ExigerNonCloture(Sprint sprint)
    {
        if (sprint.Statut == StatutSprint.Termine)
        {
            throw new RegleMetierException("Le sprint est clôturé.");
        }
    }
}
