namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary><see cref="Valeur"/> (entier) est obligatoire quand l'énumération est stockée en ENTIER, et interdite en TEXTE.</summary>
public sealed record SaisieValeurEnumerationDto(string Code, string Libelle, int? Valeur = null, short Ordre = 1, uint Version = 0);
