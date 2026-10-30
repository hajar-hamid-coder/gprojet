using System.Text.RegularExpressions;
using Gprojet.Backend.Common;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>Noms exigés par le métamodèle (mêmes motifs que les CHECK SQL et les validateurs des contrats).</summary>
internal static partial class RegleNommage
{
    public static void ExigerNomTechnique(string? valeur, string libelle)
    {
        if (valeur is null || !NomTechnique().IsMatch(valeur))
        {
            throw new RegleMetierException($"{libelle} doit être en snake_case (minuscules, chiffres et _, commençant par une lettre).");
        }
    }

    public static void ExigerIdentifiant(string? valeur, string libelle)
    {
        if (valeur is null || !Identifiant().IsMatch(valeur))
        {
            throw new RegleMetierException($"{libelle} doit être un identifiant (lettres, chiffres et _, sans commencer par un chiffre).");
        }
    }

    [GeneratedRegex(@"^[a-z][a-z0-9_]*\z")]
    private static partial Regex NomTechnique();

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]*\z")]
    private static partial Regex Identifiant();
}
