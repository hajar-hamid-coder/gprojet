namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Le code d'un type est immuable ; <paramref name="Actif"/> permet de retirer de la création de projets un type déjà utilisé.</summary>
public sealed record ModifierTypeProjetDto(string Libelle, string? Description, bool Actif, uint Version);
