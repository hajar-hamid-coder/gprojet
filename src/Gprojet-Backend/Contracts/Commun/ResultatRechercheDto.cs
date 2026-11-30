namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Résultat de la recherche globale ; <paramref name="Type"/> = PROJET, TACHE, TICKET ou AGENT (localisé par le front).</summary>
public sealed record ResultatRechercheDto(string Type, Guid Id, Guid? ProjetId, string Titre, string? Extrait);
