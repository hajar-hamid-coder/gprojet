namespace Gprojet.Backend.Contracts.Temps;

/// <summary>Le code et le caractère projet / hors projet sont immuables : les saisies historiques s'appuient dessus.</summary>
public sealed record ModifierCategorieActiviteDto(string Libelle, bool Actif, uint Version);
