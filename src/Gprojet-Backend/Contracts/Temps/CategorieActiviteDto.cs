namespace Gprojet.Backend.Contracts.Temps;

public sealed record CategorieActiviteDto(Guid Id, string Code, string Libelle, bool EstProjet, bool Actif, uint Version);
