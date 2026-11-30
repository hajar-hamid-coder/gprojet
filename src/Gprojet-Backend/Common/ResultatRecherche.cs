namespace Gprojet.Backend.Common;

/// <summary>Résultat de recherche globale : <paramref name="Type"/> = PROJET, TACHE, TICKET ou AGENT ; <paramref name="ProjetId"/> sert à bâtir le lien (null pour un agent).</summary>
public sealed record ResultatRecherche(string Type, Guid Id, Guid? ProjetId, string Titre, string? Extrait, float Rang);
