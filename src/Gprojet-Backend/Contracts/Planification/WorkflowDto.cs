namespace Gprojet.Backend.Contracts.Planification;

/// <summary><paramref name="Anomalies"/> : raisons pour lesquelles le workflow est invalide (vide = valide).</summary>
public sealed record WorkflowDto(
    Guid Id,
    string Code,
    string Libelle,
    TypeDElement TypeElement,
    bool EstDefaut,
    IReadOnlyList<string> Anomalies,
    IReadOnlyList<StatutWorkflowDto> Statuts,
    IReadOnlyList<TransitionDto> Transitions,
    uint Version);
