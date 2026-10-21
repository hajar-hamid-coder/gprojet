namespace Gprojet.Backend.Contracts.Organisation;

/// <summary>Entrée du référentiel des compétences.</summary>
public sealed record CompetenceDto(Guid Id, string Code, string Libelle, string? Categorie);
