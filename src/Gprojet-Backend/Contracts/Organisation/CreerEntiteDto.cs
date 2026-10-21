namespace Gprojet.Backend.Contracts.Organisation;

/// <summary>Une direction n'a pas de parent ; une division a pour parent une direction, un service une division.</summary>
public sealed record CreerEntiteDto(string Code, string Libelle, string? Sigle, NiveauOrganigramme Niveau, Guid? ParentId);
