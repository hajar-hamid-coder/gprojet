namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Paramètre de méthode du format d'échange.</summary>
public sealed record ParametreMethodeEchangeDto(string Nom, string Type, short Ordre, bool EstOptionnel, string? ValeurDefaut = null);
