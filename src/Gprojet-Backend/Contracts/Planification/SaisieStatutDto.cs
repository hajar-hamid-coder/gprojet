namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Création ou modification d'un statut ; le code est ignoré en modification (immuable), <paramref name="Version"/> n'est lue qu'en modification.</summary>
public sealed record SaisieStatutDto(string Code, string Libelle, CategorieDeStatut Categorie, string? Couleur, short Ordre, bool EstInitial, uint Version);
