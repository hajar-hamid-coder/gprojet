namespace Gprojet.Backend.Contracts.Wiki;

/// <summary>Différence ligne à ligne du contenu de la version <c>De</c> vers la version <c>Vers</c>.</summary>
public sealed record ComparaisonWikiDto(int De, int Vers, IReadOnlyList<LigneDiffWikiDto> Lignes);
