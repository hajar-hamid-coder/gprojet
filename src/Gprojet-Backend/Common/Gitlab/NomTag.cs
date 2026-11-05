using System.Text.RegularExpressions;

namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Nom de tag ou de référence accepté : alphanumérique au départ, puis lettres, chiffres, point, tiret, soulignement (et barre pour une référence), 100 caractères au plus, sans « .. ».</summary>
public static partial class NomTag
{
    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9._-]{0,99}$")]
    private static partial Regex Motif();

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9._/-]{0,99}$")]
    private static partial Regex MotifReference();

    public static bool EstValide(string? nom) => nom is not null && Motif().IsMatch(nom) && !nom.Contains("..", StringComparison.Ordinal);

    public static bool EstReferenceValide(string? nom) => nom is not null && MotifReference().IsMatch(nom) && !nom.Contains("..", StringComparison.Ordinal);
}
