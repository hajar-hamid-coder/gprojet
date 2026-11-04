namespace Gprojet.Backend.Contracts.Generation;

/// <summary>Résultat d'une génération ZIP : l'archive et son nom de fichier, ou (<see cref="Echec"/>) les erreurs qui l'ont empêchée.</summary>
public sealed record ArchiveGenerationDto(byte[]? Contenu, string NomFichier, int NbFichiers, ErreursGenerationDto? Echec);
