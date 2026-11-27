using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Mapping.Planification;
using Gprojet.Backend.Orchestration.Exigences;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Services.Planification;

namespace Gprojet.Backend.Orchestration.Planification;

/// <summary>
/// Cas d'usage du mode Scrum (P16-T03). Projet hors périmètre, sprint, phase, ticket, tâche ou point d'un autre projet : 404 ;
/// droits et règles : <see cref="ISprintService"/>. Les verrous de projet sérialisent la numérotation des sprints et les démarrages.
/// </summary>
public sealed class SprintOrchestrator(
    AccesProjet acces,
    ISprintRepository sprints,
    IPhaseRepository phases,
    ITicketRepository tickets,
    ITacheRepository taches,
    ISprintService service,
    IAvancementService avancement,
    IUnitOfWork unite,
    IPerimetreCourant perimetre,
    IHorloge horloge,
    IValidator<SaisieSprintDto> validateur,
    IValidator<SaisieMembresSprintDto> validateurMembres,
    IValidator<SaisieSprintTicketDto> validateurTicket,
    IValidator<SaisieVotePokerDto> validateurVote,
    IValidator<SaisiePointRetrospectiveDto> validateurPoint,
    IValidator<ActionVersTicketDto> validateurAction)
{
    public async Task<IReadOnlyList<SprintDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var totaux = await sprints.TotauxAsync(projetId, ct);
        return [.. (await sprints.ListerAsync(projetId, ct)).Select(s => SprintMapper.VersDto(s, totaux.GetValueOrDefault(s.Id).CapaciteJh, totaux.GetValueOrDefault(s.Id).Points))];
    }

    public async Task<SprintDetailDto> ObtenirAsync(Guid projetId, Guid sprintId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return await DetailAsync(await SprintAsync(projetId, sprintId, ct), ct);
    }

    public async Task<SprintDto> CreerAsync(Guid projetId, SaisieSprintDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var sprint = SprintMapper.VersEntite(dto);
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
            await service.CreerAsync(projet, await PhaseAsync(projetId, dto.PhaseId, c), sprint, p.AgentId, horloge.Aujourdhui, c), ct, verrou: true);
        return (await DetailAsync(sprint, ct)).Sprint;
    }

    public async Task<SprintDto> ModifierAsync(Guid projetId, Guid sprintId, SaisieSprintDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        Sprint? sprint = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            sprint = await SprintAsync(projetId, sprintId, c);
            await service.ModifierAsync(projet, sprint, await PhaseAsync(projetId, dto.PhaseId, c), SprintMapper.VersEntite(dto), p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return (await DetailAsync(sprint!, ct)).Sprint;
    }

    public Task SupprimerAsync(Guid projetId, Guid sprintId, CancellationToken ct = default) =>
        acces.EcrireAsync(projetId, async (projet, p, c) =>
            await service.SupprimerAsync(projet, await SprintAsync(projetId, sprintId, c), p.AgentId, horloge.Aujourdhui, c), ct);

    public async Task<SprintDetailDto> DefinirMembresAsync(Guid projetId, Guid sprintId, SaisieMembresSprintDto dto, CancellationToken ct = default)
    {
        await validateurMembres.ValidateAndThrowAsync(dto, ct);
        return await ModifierDetailAsync(projetId, sprintId, (projet, sprint, p, c) =>
            service.DefinirMembresAsync(projet, sprint, [.. dto.Membres.Select(m => (m.AgentId, m.DisponibiliteJh))], p.AgentId, horloge.Aujourdhui, c), ct);
    }

    public async Task<SprintDetailDto> AjouterTicketAsync(Guid projetId, Guid sprintId, SaisieSprintTicketDto dto, CancellationToken ct = default)
    {
        await validateurTicket.ValidateAndThrowAsync(dto, ct);
        return await ModifierDetailAsync(projetId, sprintId, async (projet, sprint, p, c) =>
            await service.AjouterTicketAsync(projet, sprint, await tickets.ObtenirAsync(projetId, dto.TicketId, c) ?? throw new IntrouvableException("Ticket introuvable."), p.AgentId, horloge.Aujourdhui, c), ct);
    }

    public async Task<SprintDetailDto> RetirerTicketAsync(Guid projetId, Guid sprintId, Guid ticketId, CancellationToken ct = default) =>
        await ModifierDetailAsync(projetId, sprintId, async (projet, sprint, p, c) =>
            await service.RetirerTicketAsync(projet, sprint, await SprintTicketAsync(sprint.Id, ticketId, c), p.AgentId, horloge.Aujourdhui, c), ct);

    public async Task<SprintDetailDto> DemarrerAsync(Guid projetId, Guid sprintId, CancellationToken ct = default) =>
        await ModifierDetailAsync(projetId, sprintId, (projet, sprint, p, c) => service.DemarrerAsync(projet, sprint, p.AgentId, horloge.Aujourdhui, c), ct, verrou: true);

    public async Task<SprintDetailDto> CloturerAsync(Guid projetId, Guid sprintId, CancellationToken ct = default) =>
        await ModifierDetailAsync(projetId, sprintId, (projet, sprint, p, c) => service.CloturerAsync(projet, sprint, p.AgentId, horloge.Aujourdhui, c), ct);

    public async Task<PokerDto> PokerAsync(Guid projetId, Guid sprintId, Guid ticketId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var sprint = await SprintAsync(projetId, sprintId, ct);
        return await EtatPokerAsync(await SprintTicketAsync(sprint.Id, ticketId, ct), ct);
    }

    public async Task<PokerDto> VoterAsync(Guid projetId, Guid sprintId, Guid ticketId, SaisieVotePokerDto dto, CancellationToken ct = default)
    {
        await validateurVote.ValidateAndThrowAsync(dto, ct);
        return await ModifierPokerAsync(projetId, sprintId, ticketId, (projet, sprint, st, p, c) =>
            service.VoterAsync(projet, sprint, st, dto.Valeur, p.AgentId, horloge.Aujourdhui, c), ct);
    }

    public async Task<PokerDto> RevelerAsync(Guid projetId, Guid sprintId, Guid ticketId, CancellationToken ct = default) =>
        await ModifierPokerAsync(projetId, sprintId, ticketId, (projet, sprint, st, p, c) => service.RevelerAsync(projet, sprint, st, p.AgentId, horloge.Aujourdhui, c), ct);

    public async Task<PokerDto> NouveauTourAsync(Guid projetId, Guid sprintId, Guid ticketId, CancellationToken ct = default) =>
        await ModifierPokerAsync(projetId, sprintId, ticketId, (projet, sprint, st, p, c) => service.NouveauTourAsync(projet, sprint, st, p.AgentId, horloge.Aujourdhui, c), ct);

    public async Task<PokerDto> ValiderPointsAsync(Guid projetId, Guid sprintId, Guid ticketId, SaisieVotePokerDto dto, CancellationToken ct = default)
    {
        await validateurVote.ValidateAndThrowAsync(dto, ct);
        return await ModifierPokerAsync(projetId, sprintId, ticketId, (projet, sprint, st, p, c) =>
            service.ValiderPointsAsync(projet, sprint, st, dto.Valeur, p.AgentId, horloge.Aujourdhui, c), ct);
    }

    public async Task<IReadOnlyList<PointRetrospectiveDto>> ListerPointsAsync(Guid projetId, Guid sprintId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var sprint = await SprintAsync(projetId, sprintId, ct);
        return [.. (await sprints.ListerPointsAsync(sprint.Id, ct)).Select(SprintMapper.VersDto)];
    }

    public async Task<PointRetrospectiveDto> AjouterPointAsync(Guid projetId, Guid sprintId, SaisiePointRetrospectiveDto dto, CancellationToken ct = default)
    {
        await validateurPoint.ValidateAndThrowAsync(dto, ct);
        var point = SprintMapper.VersEntite(dto);
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
            await service.AjouterPointAsync(projet, await SprintAsync(projetId, sprintId, c), point, p.AgentId, horloge.Aujourdhui, c), ct);
        return SprintMapper.VersDto(point);
    }

    public Task SupprimerPointAsync(Guid projetId, Guid sprintId, Guid pointId, CancellationToken ct = default) =>
        acces.EcrireAsync(projetId, async (projet, p, c) =>
            await service.SupprimerPointAsync(projet, await PointAsync(projetId, sprintId, pointId, c), p.AgentId, horloge.Aujourdhui, c), ct);

    public async Task<PointRetrospectiveDto> ActionVersTicketAsync(Guid projetId, Guid sprintId, Guid pointId, ActionVersTicketDto dto, CancellationToken ct = default)
    {
        await validateurAction.ValidateAndThrowAsync(dto, ct);
        PointRetrospective? point = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            point = await PointAsync(projetId, sprintId, pointId, c);
            var tache = await taches.ObtenirAsync(projetId, dto.TacheId, c) ?? throw new IntrouvableException("Tâche introuvable.");
            var typeId = dto.TypeTicketId ?? (await tickets.ObtenirTypeParCodeAsync("AMELIORATION", c))?.Id
                ?? throw new RequeteInvalideException("Type de ticket « amélioration » introuvable ou inactif.");
            var ticket = new Ticket
            {
                Titre = point.Texte.Length > 250 ? point.Texte[..250] : point.Texte,
                Description = "Action issue de la rétrospective d'un sprint.",
                TypeTicketId = typeId,
            };
            await service.ActionVersTicketAsync(projet, point, tache, ticket, p.AgentId, horloge.Aujourdhui, c);
            await unite.CommitAsync(c);
            await avancement.RecalculerAsync(projet, c); // le ticket remonte avancement et charge, comme à sa création ordinaire
        }, ct, verrou: true);
        return SprintMapper.VersDto(point!);
    }

    public async Task<SuiviSprintDto> SuivreAsync(Guid projetId, Guid sprintId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var sprint = await SprintAsync(projetId, sprintId, ct);
        var jours = await service.SuivreAsync(sprint, ct);
        return new SuiviSprintDto((await DetailAsync(sprint, ct)).Sprint, [.. jours.Select(SprintMapper.VersDto)]);
    }

    public async Task<VelociteDto> VelociteAsync(Guid projetId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var clotures = (await sprints.ListerAsync(projetId, ct)).Where(s => s.Statut == StatutSprint.Termine).ToList();
        return new VelociteDto(
            [.. clotures.Select(s => new VelociteSprintDto(s.Id, s.Numero, s.Nom, s.PointsEngages ?? 0m, s.PointsTermines ?? 0m))],
            CalculSprint.Velocite(clotures.Select(s => s.PointsTermines ?? 0m)));
    }

    private async Task<SprintDetailDto> ModifierDetailAsync(
        Guid projetId, Guid sprintId, Func<Entities.Projets.Projet, Sprint, Perimetre, CancellationToken, Task> operation, CancellationToken ct, bool verrou = false)
    {
        Sprint? sprint = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            sprint = await SprintAsync(projetId, sprintId, c);
            await operation(projet, sprint, p, c);
        }, ct, verrou);
        return await DetailAsync(sprint!, ct);
    }

    private async Task<PokerDto> ModifierPokerAsync(
        Guid projetId, Guid sprintId, Guid ticketId, Func<Entities.Projets.Projet, Sprint, SprintTicket, Perimetre, CancellationToken, Task> operation, CancellationToken ct)
    {
        SprintTicket? st = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            var sprint = await SprintAsync(projetId, sprintId, c);
            st = await SprintTicketAsync(sprint.Id, ticketId, c);
            await operation(projet, sprint, st, p, c);
        }, ct);
        return await EtatPokerAsync(st!, ct);
    }

    private async Task<PokerDto> EtatPokerAsync(SprintTicket st, CancellationToken ct)
    {
        var etat = await service.EtatPokerAsync(st, (await perimetre.ObtenirAsync(ct)).AgentId, ct);
        return new PokerDto(
            st.TicketId,
            etat.Revele,
            etat.Points,
            [.. etat.Votes.Select(v => new VotePokerDto(v.AgentId, v.Valeur))],
            etat.Statistiques?.Min,
            etat.Statistiques?.Max,
            etat.Statistiques?.Moyenne,
            etat.Statistiques?.Mediane);
    }

    private async Task<SprintDetailDto> DetailAsync(Sprint sprint, CancellationToken ct)
    {
        var totaux = (await sprints.TotauxAsync(sprint.ProjetId, ct)).GetValueOrDefault(sprint.Id);
        var membres = await sprints.ListerMembresAsync(sprint.Id, ct);
        var liste = await sprints.ListerTicketsAsync(sprint.Id, ct);
        return SprintMapper.VersDetail(SprintMapper.VersDto(sprint, totaux.CapaciteJh, totaux.Points), membres, liste);
    }

    private async Task<Sprint> SprintAsync(Guid projetId, Guid sprintId, CancellationToken ct) =>
        await sprints.ObtenirAsync(projetId, sprintId, ct) ?? throw new IntrouvableException("Sprint introuvable.");

    private async Task<Phase> PhaseAsync(Guid projetId, Guid phaseId, CancellationToken ct) =>
        await phases.ObtenirAsync(projetId, phaseId, ct) ?? throw new IntrouvableException("Phase introuvable.");

    private async Task<SprintTicket> SprintTicketAsync(Guid sprintId, Guid ticketId, CancellationToken ct) =>
        await sprints.ObtenirTicketAsync(sprintId, ticketId, ct) ?? throw new IntrouvableException("Ticket introuvable dans ce sprint.");

    private async Task<PointRetrospective> PointAsync(Guid projetId, Guid sprintId, Guid pointId, CancellationToken ct)
    {
        var sprint = await SprintAsync(projetId, sprintId, ct);
        return await sprints.ObtenirPointAsync(sprint.Id, pointId, ct) ?? throw new IntrouvableException("Point de rétrospective introuvable.");
    }
}
