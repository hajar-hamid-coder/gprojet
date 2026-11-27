using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Mapping.Planification;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Commun.Evenements;
using Gprojet.Backend.Services.Planification;
using Gprojet.Backend.Services.Planification.Evenements;

namespace Gprojet.Backend.Orchestration.Planification;

/// <summary>
/// Cas d'usage des tickets (H-101). Projet hors périmètre de lecture, tâche, ticket ou lien absent (y compris d'un autre projet) = 404 ;
/// droit d'écriture et règles : <see cref="ITicketService"/>. Les tickets ne modifient pas le planning (pas de recalcul CPM) mais remontent avancement et charge (<see cref="IAvancementService"/>).
/// </summary>
public sealed class TicketOrchestrator(
    ITicketRepository tickets,
    ITacheRepository taches,
    IProjetRepository projets,
    ITicketService service,
    IAvancementService avancement,
    IWorkflowService workflows,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IPublicateurEvenements evenements,
    IValidator<SaisieTicketDto> validateur,
    IValidator<DeplacerTicketDto> validateurDeplacement,
    IValidator<TransiterTicketDto> validateurTransition,
    IValidator<SaisieLienTicketDto> validateurLien)
{
    public async Task<IReadOnlyList<TicketDto>> ListerAsync(Guid projetId, Guid? tacheId, CancellationToken ct = default)
    {
        await ExigerVisibleAsync(projetId, ct);
        return [.. (await tickets.ListerAsync(projetId, tacheId, ct)).Select(TicketMapper.VersDto)];
    }

    /// <summary>Transitions de ticket permises à l'utilisateur courant dans ce projet (le Kanban refuse les autres sans appel).</summary>
    public async Task<IReadOnlyList<TransitionAutoriseeDto>> ListerTransitionsAutoriseesAsync(Guid projetId, CancellationToken ct = default)
    {
        await ExigerVisibleAsync(projetId, ct);
        return [.. (await workflows.ListerTransitionsAutoriseesAsync(projetId, utilisateur.Id, TypeElementWorkflow.Ticket, ct)).Select(t => WorkflowMapper.VersAutorisee(t, projetId))];
    }

    public async Task<TicketDto> CreerAsync(Guid projetId, SaisieTicketDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var tacheId = dto.TacheId ?? throw new RequeteInvalideException("La tâche est obligatoire.");
        var typeId = dto.TypeTicketId ?? throw new RequeteInvalideException("Le type de ticket est obligatoire.");
        var ticket = Saisir(dto);
        ticket.TypeTicketId = typeId;
        await EcrireAsync(projetId, async (projet, c) =>
            await service.CreerAsync(projet, await ObtenirTacheAsync(projetId, tacheId, c), ticket, dto.Rang, utilisateur.Id, horloge.Aujourdhui, c), ct);
        await evenements.PublierAsync(new TicketCree(ticket.Id, projetId, utilisateur.Id), ct);
        return TicketMapper.VersDto(ticket);
    }

    public async Task<TicketDto> ModifierAsync(Guid projetId, Guid ticketId, SaisieTicketDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        Ticket? existant = null;
        await EcrireAsync(projetId, async (projet, c) =>
        {
            existant = await ObtenirAsync(projetId, ticketId, c);
            tickets.AppliquerVersionAttendue(existant, dto.Version);
            await service.ModifierAsync(projet, existant, Saisir(dto), utilisateur.Id, horloge.Aujourdhui, c);
        }, ct);
        return TicketMapper.VersDto(existant!);
    }

    /// <summary>Déplace le ticket dans sa tâche et renvoie les tickets de la tâche renumérotés.</summary>
    public async Task<IReadOnlyList<TicketDto>> DeplacerAsync(Guid projetId, Guid ticketId, DeplacerTicketDto dto, CancellationToken ct = default)
    {
        await validateurDeplacement.ValidateAndThrowAsync(dto, ct);
        Guid tacheId = default;
        await EcrireAsync(projetId, async (projet, c) =>
        {
            var ticket = await ObtenirAsync(projetId, ticketId, c);
            tacheId = ticket.TacheId;
            await service.DeplacerAsync(projet, ticket, dto.Rang, utilisateur.Id, horloge.Aujourdhui, c);
        }, ct);
        return [.. (await tickets.ListerAsync(projetId, tacheId, ct)).Select(TicketMapper.VersDto)];
    }

    public async Task<TicketDto> TransiterAsync(Guid projetId, Guid ticketId, TransiterTicketDto dto, CancellationToken ct = default)
    {
        await validateurTransition.ValidateAndThrowAsync(dto, ct);
        Ticket? ticket = null;
        await EcrireAsync(projetId, async (projet, c) =>
        {
            ticket = await ObtenirAsync(projetId, ticketId, c);
            tickets.AppliquerVersionAttendue(ticket, dto.Version);
            await service.TransiterAsync(projet, ticket, dto.StatutVersId, utilisateur.Id, horloge.Aujourdhui, c);
        }, ct);
        await evenements.PublierAsync(new StatutElementModifie(TypeCibleCommentaire.Ticket, ticketId, projetId, utilisateur.Id), ct);
        return TicketMapper.VersDto(ticket!);
    }

    public Task SupprimerAsync(Guid projetId, Guid ticketId, CancellationToken ct = default) =>
        EcrireAsync(projetId, async (projet, c) =>
            await service.SupprimerAsync(projet, await ObtenirAsync(projetId, ticketId, c), utilisateur.Id, horloge.Aujourdhui, c), ct);

    public async Task<IReadOnlyList<LienTicketDto>> ListerLiensAsync(Guid projetId, Guid ticketId, CancellationToken ct = default)
    {
        await ExigerVisibleAsync(projetId, ct);
        await ObtenirAsync(projetId, ticketId, ct);
        return [.. (await tickets.ListerLiensAsync(ticketId, ct)).Select(TicketMapper.VersDto)];
    }

    public async Task<LienTicketDto> AjouterLienAsync(Guid projetId, Guid ticketId, SaisieLienTicketDto dto, CancellationToken ct = default)
    {
        await validateurLien.ValidateAndThrowAsync(dto, ct);
        var type = TicketMapper.VersEntite(dto.TypeLien);
        await EcrireAsync(projetId, async (projet, c) =>
            await service.AjouterLienAsync(projet, await ObtenirAsync(projetId, ticketId, c), await ObtenirAsync(projetId, dto.CibleId, c), type,
                utilisateur.Id, horloge.Aujourdhui, c), ct);
        var lien = (await tickets.ListerLiensAsync(ticketId, ct)).Single(l => l.SourceId == ticketId && l.CibleId == dto.CibleId && l.TypeLien == type);
        return TicketMapper.VersDto(lien);
    }

    public Task SupprimerLienAsync(Guid projetId, Guid ticketId, Guid lienId, CancellationToken ct = default) =>
        EcrireAsync(projetId, async (projet, c) =>
        {
            await ObtenirAsync(projetId, ticketId, c);
            var lien = await tickets.ObtenirLienAsync(ticketId, lienId, c) ?? throw new IntrouvableException("Lien introuvable.");
            await service.SupprimerLienAsync(projet, lien, utilisateur.Id, horloge.Aujourdhui, c);
        }, ct);

    private async Task ExigerVisibleAsync(Guid projetId, CancellationToken ct)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw new IntrouvableException("Projet introuvable.");
        }
    }

    /// <summary>Verrou du projet (sérialise aussi la numérotation), opération, commit.</summary>
    private async Task EcrireAsync(Guid projetId, Func<Projet, CancellationToken, Task> operation, CancellationToken ct)
    {
        var visibles = await perimetre.ObtenirAsync(ct);
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            var projet = await projets.VerrouillerPourSuiviAsync(projetId, visibles, c) ?? throw new IntrouvableException("Projet introuvable.");
            await operation(projet, c);
            await unite.CommitAsync(c);
            await avancement.RecalculerAsync(projet, c); // caches tâche / phase / projet, même transaction et même verrou
            await unite.CommitAsync(c);
        }, ct);
    }

    private async Task<Ticket> ObtenirAsync(Guid projetId, Guid ticketId, CancellationToken ct) =>
        await tickets.ObtenirAsync(projetId, ticketId, ct) ?? throw new IntrouvableException("Ticket introuvable.");

    private async Task<Tache> ObtenirTacheAsync(Guid projetId, Guid tacheId, CancellationToken ct) =>
        await taches.ObtenirAsync(projetId, tacheId, ct) ?? throw new IntrouvableException("Tâche introuvable.");

    private static Ticket Saisir(SaisieTicketDto dto) => new()
    {
        Titre = dto.Titre.Trim(),
        Description = dto.Description,
        Priorite = Enum.Parse<Priorite>(dto.Priorite.ToString()),
        Severite = dto.Severite is { } s ? Enum.Parse<Severite>(s.ToString()) : null,
        EstBloquant = dto.EstBloquant,
        Environnement = dto.Environnement,
        EtapesReproduction = dto.EtapesReproduction,
        CriteresAcceptation = dto.CriteresAcceptation,
        EstimationH = dto.EstimationH,
        ResteAFaireH = dto.ResteAFaireH,
        DateEcheance = dto.DateEcheance,
        AssigneId = dto.AssigneId,
    };
}
