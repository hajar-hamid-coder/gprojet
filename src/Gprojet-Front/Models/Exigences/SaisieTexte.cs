namespace Gprojet.Front.Models.Exigences;

internal static class SaisieTexte
{
    /// <summary>Texte rogné, ou null s'il est vide (le serveur stocke null plutôt qu'une chaîne vide).</summary>
    public static string? Vide(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
