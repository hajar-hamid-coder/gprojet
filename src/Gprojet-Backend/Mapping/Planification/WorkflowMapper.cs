using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Entities.Planification;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Planification;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class WorkflowMapper
{
    [MapProperty(nameof(StatutWorkflow.VersionLigne), nameof(StatutWorkflowDto.Version))]
    public static partial StatutWorkflowDto VersDto(StatutWorkflow statut);

    [MapProperty(nameof(Transition.VersionLigne), nameof(TransitionDto.Version))]
    public static partial TransitionDto VersDto(Transition transition);

    public static TransitionAutoriseeDto VersAutorisee(Transition transition, Guid projetId) =>
        new(transition.Id, projetId, transition.StatutDepuisId, transition.StatutVersId, transition.Libelle);

    public static WorkflowDto VersDto(Workflow workflow, IReadOnlyList<string> anomalies) => new(
        workflow.Id,
        workflow.Code,
        workflow.Libelle,
        VersDto(workflow.TypeElement),
        workflow.EstDefaut,
        anomalies,
        [.. workflow.StatutWorkflows.OrderBy(s => s.Ordre).ThenBy(s => s.Id).Select(VersDto)],
        [.. workflow.Transitions.OrderBy(t => t.Id).Select(VersDto)],
        workflow.VersionLigne);

    public static partial TypeDElement VersDto(TypeElementWorkflow type);

    public static partial TypeElementWorkflow VersEntite(TypeDElement type);

    public static partial CategorieStatut VersEntite(CategorieDeStatut categorie);
}
