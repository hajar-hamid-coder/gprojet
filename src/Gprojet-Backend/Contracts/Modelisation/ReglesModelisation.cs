using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Règles de nommage partagées par les validateurs du métamodèle (mêmes motifs que les CHECK SQL).</summary>
public static class ReglesModelisation
{
    /// <summary>Nom technique : snake_case ASCII (\z et non $, qui accepterait un saut de ligne final).</summary>
    public const string MotifNomTechnique = @"^[a-z][a-z0-9_]*\z";

    /// <summary>
    /// Valeur par défaut d'un attribut, reprise dans le DDL (P10-T04) : nombre signé, true, false, null, texte entre apostrophes (apostrophes internes
    /// doublées), now(), current_date, current_timestamp, uuidv7(), gen_random_uuid() ; insensible à la casse. Même motif que GenerateurMpdPostgres.
    /// </summary>
    public const string MotifValeurDefautSql =
        @"^([+-]?[0-9]+(\.[0-9]+)?|true|false|null|'([^']|'')*'|now\(\)|current_date|current_timestamp|uuidv7\(\)|gen_random_uuid\(\))\z";

    private const string MotifIdentifiant = @"^[A-Za-z_][A-Za-z0-9_]*\z";

    private const string MotifEspace = @"^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*\z";

    public static IRuleBuilderOptions<T, string> NomTechnique<T>(this IRuleBuilder<T, string> regle, int max = 63) =>
        regle.NotEmpty().MaximumLength(max).Matches(MotifNomTechnique)
            .WithMessage("Le nom technique doit être en snake_case (minuscules, chiffres et _, commençant par une lettre).");

    public static IRuleBuilderOptions<T, string?> NomTechniqueOptionnel<T>(this IRuleBuilder<T, string?> regle, int max = 63) =>
        regle.MaximumLength(max).Matches(MotifNomTechnique).When(v => v is not null)
            .WithMessage("Le rôle doit être en snake_case (minuscules, chiffres et _, commençant par une lettre).");

    /// <summary>Identifiant de code (méthode, paramètre).</summary>
    public static IRuleBuilderOptions<T, string> Identifiant<T>(this IRuleBuilder<T, string> regle, int max = 100) =>
        regle.NotEmpty().MaximumLength(max).Matches(MotifIdentifiant)
            .WithMessage("L'identifiant ne doit contenir que des lettres, chiffres et _, sans commencer par un chiffre.");

    /// <summary>Espace de noms pointé (A.B.C).</summary>
    public static IRuleBuilderOptions<T, string> EspaceDeNoms<T>(this IRuleBuilder<T, string> regle, int max = 100) =>
        regle.NotEmpty().MaximumLength(max).Matches(MotifEspace)
            .WithMessage("L'espace de noms doit être une suite d'identifiants séparés par des points.");
}
