namespace Gprojet.Backend.Common;

/// <summary>Le fichier dépasse la taille maximale autorisée (HTTP 413).</summary>
public sealed class FichierTropGrosException(string message) : Exception(message);
