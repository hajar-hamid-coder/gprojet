namespace Gprojet.Backend.Common.Reporting;

/// <summary>Fichier produit par un export de rapport.</summary>
public sealed record FichierExport(byte[] Contenu, string TypeMime, string Nom);
