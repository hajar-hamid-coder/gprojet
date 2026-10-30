namespace Gprojet.Front.Models.Reporting;

/// <summary>Un niveau du fil d'Ariane ; <see cref="Href"/> est absent pour le niveau courant.</summary>
public sealed record ElementFilAriane(string Libelle, string? Href);
