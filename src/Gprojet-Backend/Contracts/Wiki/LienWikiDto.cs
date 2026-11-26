namespace Gprojet.Backend.Contracts.Wiki;

/// <summary>Lien d'une page vers un élément ; <c>Titre</c> est nul quand l'élément n'existe pas ou n'est pas visible de l'appelant (les deux cas sont indiscernables).</summary>
public sealed record LienWikiDto(string Type, string Reference, string? Titre);
