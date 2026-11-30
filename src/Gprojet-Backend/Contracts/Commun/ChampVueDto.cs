namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Champ filtrable d'une cible, pour l'aide à la saisie. <paramref name="Type"/> : TEXTE, NOMBRE, DATE, BOOLEEN, ENUM ou AGENT ; <paramref name="Valeurs"/> : valeurs admises d'une énumération, dans l'ordre.</summary>
public sealed record ChampVueDto(string Nom, string Type, IReadOnlyList<string> Valeurs);
