using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Mapping.Organisation;
using Gprojet.Backend.Repositories.Organisation;

namespace Gprojet.Backend.Orchestration.Organisation;

/// <summary>Lecture du référentiel des compétences (donnée commune, non soumise au périmètre).</summary>
public sealed class CompetenceOrchestrator(ICompetenceRepository competences)
{
    public async Task<IReadOnlyList<CompetenceDto>> ListerAsync(CancellationToken ct = default) =>
        [.. (await competences.ListerToutesAsync(ct)).Select(CompetenceMapper.VersDto)];
}
