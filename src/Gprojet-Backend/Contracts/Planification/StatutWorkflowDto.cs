namespace Gprojet.Backend.Contracts.Planification;

public sealed record StatutWorkflowDto(
    Guid Id, Guid WorkflowId, string Code, string Libelle, CategorieDeStatut Categorie, string? Couleur, short Ordre, bool EstInitial, uint Version);
