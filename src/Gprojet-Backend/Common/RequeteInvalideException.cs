namespace Gprojet.Backend.Common;

/// <summary>La demande est recevable mais viole une règle de structure (niveau, parent, cycle…) (HTTP 400).</summary>
public sealed class RequeteInvalideException(string message) : Exception(message);
