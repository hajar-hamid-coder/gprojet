namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Une campagne avec ses cas et leurs exécutions (cahier d'exécution pas à pas).</summary>
public sealed record DetailCampagneTestDto(CampagneTestDto Campagne, IReadOnlyList<CasTestDto> Cas, IReadOnlyList<ExecutionTestDto> Executions);
