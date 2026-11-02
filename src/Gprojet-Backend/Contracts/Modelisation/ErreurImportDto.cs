namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Erreur d'un fichier d'import : chemin JSON de l'élément fautif (<c>$.modules[0].entites[1].nomTechnique</c>) et message.</summary>
public sealed record ErreurImportDto(string Chemin, string Message);
