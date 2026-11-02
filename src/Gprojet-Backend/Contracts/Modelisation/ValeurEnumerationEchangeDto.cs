namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Valeur d'énumération du format d'échange.</summary>
public sealed record ValeurEnumerationEchangeDto(string Code, string Libelle, short Ordre, int? Valeur = null);
