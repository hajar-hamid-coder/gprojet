namespace Gprojet.Backend.Contracts.Planification;

public sealed record BaselineDetailDto(BaselineDto Baseline, IReadOnlyList<BaselineTacheDto> Taches);
