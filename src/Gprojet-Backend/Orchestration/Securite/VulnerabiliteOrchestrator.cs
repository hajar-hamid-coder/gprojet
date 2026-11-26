using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Securite;
using Gprojet.Backend.Mapping.Securite;
using Gprojet.Backend.Orchestration.Exigences;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Securite;
using Gprojet.Backend.Services.Securite;

namespace Gprojet.Backend.Orchestration.Securite;

/// <summary>Cas d'usage de la gestion des vulnérabilités. Projet hors périmètre ou tâche absente (y compris d'un autre projet) : 404 ; règles : <see cref="IVulnerabiliteService"/>.</summary>
public sealed class VulnerabiliteOrchestrator(
    AccesProjet acces,
    IVulnerabiliteRepository vulnerabilites,
    ITacheRepository taches,
    IVulnerabiliteService service,
    IHorloge horloge,
    IValidator<ImporterRapportSecuriteDto> validateur)
{
    public async Task<IReadOnlyList<VulnerabiliteDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return [.. (await vulnerabilites.ListerAsync(projetId, ct)).Select(VulnerabiliteMapper.VersDto)];
    }

    public async Task<ResultatImportSecuriteDto> ImporterAsync(Guid projetId, ImporterRapportSecuriteDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        (int Creees, int Doublons) resultat = default;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            var tache = await taches.ObtenirAsync(projetId, dto.TacheId, c) ?? throw new IntrouvableException("Tâche introuvable.");
            resultat = await service.ImporterAsync(projet, tache, VulnerabiliteMapper.VersEntite(dto.Source), dto.Rapport, p.AgentId, horloge.Aujourdhui, horloge.Maintenant, c);
        }, ct, verrou: true);
        return new ResultatImportSecuriteDto(resultat.Creees, resultat.Doublons);
    }
}
