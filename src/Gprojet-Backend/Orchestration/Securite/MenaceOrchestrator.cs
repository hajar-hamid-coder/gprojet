using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Securite;
using Gprojet.Backend.Entities.Securite;
using Gprojet.Backend.Mapping.Securite;
using Gprojet.Backend.Orchestration.Exigences;
using Gprojet.Backend.Repositories.Securite;
using Gprojet.Backend.Services.Securite;

namespace Gprojet.Backend.Orchestration.Securite;

/// <summary>Cas d'usage des menaces STRIDE. Projet hors périmètre, menace ou diagramme d'un autre projet : 404 ; règles : <see cref="IMenaceService"/>.</summary>
public sealed class MenaceOrchestrator(
    AccesProjet acces,
    IMenaceRepository menaces,
    IMenaceService service,
    IHorloge horloge,
    IValidator<SaisieMenaceDto> validateur)
{
    public async Task<IReadOnlyList<MenaceDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return [.. (await menaces.ListerAsync(projetId, ct)).Select(MenaceMapper.VersDto)];
    }

    public async Task<MenaceDto> CreerAsync(Guid projetId, SaisieMenaceDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var menace = MenaceMapper.VersEntite(dto);
        await acces.EcrireAsync(projetId, (projet, p, c) => service.CreerAsync(projet, menace, p.AgentId, horloge.Aujourdhui, c), ct);
        return MenaceMapper.VersDto(menace);
    }

    public async Task<MenaceDto> ModifierAsync(Guid projetId, Guid menaceId, SaisieMenaceDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        Menace? existante = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            existante = await menaces.ObtenirAsync(projetId, menaceId, c) ?? throw new IntrouvableException("Menace introuvable.");
            await service.ModifierAsync(projet, existante, MenaceMapper.VersEntite(dto), p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return MenaceMapper.VersDto(existante!);
    }
}
