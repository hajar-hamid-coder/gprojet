namespace Gprojet.Backend.Contracts.Planification;

public sealed record ComparaisonBaselineDto(BaselineDto Baseline, IReadOnlyList<LigneComparaisonDto> Phases, IReadOnlyList<LigneComparaisonDto> Taches);
