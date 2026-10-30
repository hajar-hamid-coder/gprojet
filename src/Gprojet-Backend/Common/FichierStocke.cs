namespace Gprojet.Backend.Common;

/// <summary>Résultat d'une écriture : chemin relatif au dossier de stockage, taille et SHA-256 (hexadécimal minuscule, 64 caractères).</summary>
public sealed record FichierStocke(string Chemin, long TailleOctets, string EmpreinteSha256);
