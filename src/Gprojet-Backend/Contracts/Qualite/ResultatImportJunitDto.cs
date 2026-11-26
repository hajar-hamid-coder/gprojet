namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Résultat de l'import : exécutions enregistrées, et noms de tests du rapport sans cas automatisé actif correspondant dans le plan (ignorés).</summary>
public sealed record ResultatImportJunitDto(int Importes, IReadOnlyList<string> NonRapproches);
