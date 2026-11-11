namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Maillon lié à une exigence : code (ECR-001, numéro de ticket, nom technique, RG-001, référence GitLab) et libellé ; <c>Id</c> nul pour une merge request.</summary>
public sealed record ElementTraceDto(string Code, string Libelle, Guid? Id);
