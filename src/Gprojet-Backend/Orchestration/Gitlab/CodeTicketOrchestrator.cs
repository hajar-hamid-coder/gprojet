using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Gitlab;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Mapping.Gitlab;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Gitlab;

namespace Gprojet.Backend.Orchestration.Gitlab;

/// <summary>Onglet « Code » d'un ticket. Projet hors périmètre, ticket d'un autre projet : 404 ; création de branche : mêmes droits que les écritures de ticket (403 observateur).</summary>
public sealed class CodeTicketOrchestrator(
    ITicketGitlabService service,
    IProjetRepository projets,
    ITicketRepository tickets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge)
{
    public async Task<CodeTicketDto> ConsulterAsync(Guid projetId, Guid ticketId, CancellationToken ct = default)
    {
        var (projet, ticket) = await ChargerAsync(projetId, ticketId, ct);
        return CodeTicketMapper.VersDto(await service.ConsulterAsync(projet, ticket, utilisateur.Id, horloge.Aujourdhui, ct));
    }

    public async Task<BrancheGitlabDto> CreerBrancheAsync(Guid projetId, Guid ticketId, CancellationToken ct = default)
    {
        var (projet, ticket) = await ChargerAsync(projetId, ticketId, ct);
        return CodeTicketMapper.VersDto(await service.CreerBrancheAsync(projet, ticket, utilisateur.Id, horloge.Aujourdhui, ct));
    }

    private async Task<(Projet, Ticket)> ChargerAsync(Guid projetId, Guid ticketId, CancellationToken ct)
    {
        var projet = await projets.ObtenirPourSuiviAsync(projetId, await perimetre.ObtenirAsync(ct), ct) ?? throw new IntrouvableException("Projet introuvable.");
        var ticket = await tickets.ObtenirAsync(projetId, ticketId, ct) ?? throw new IntrouvableException("Ticket introuvable.");
        return (projet, ticket);
    }
}
