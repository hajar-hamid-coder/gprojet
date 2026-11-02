using FluentValidation;

namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Bornes des positions et tailles d'un élément de diagramme (colonnes numeric(10,2)).</summary>
public static class ReglesDiagramme
{
    public const decimal Limite = 10_000_000m;

    /// <summary>Taille maximale (en caractères) du texte source d'un diagramme documentaire.</summary>
    public const int TailleMaxSource = 50_000;

    public const int MaxLiens = 50;

    public static IRuleBuilderOptions<T, decimal> Coordonnee<T>(this IRuleBuilder<T, decimal> regle) =>
        regle.ExclusiveBetween(-Limite, Limite);

    public static IRuleBuilderOptions<T, decimal?> Dimension<T>(this IRuleBuilder<T, decimal?> regle) =>
        regle.GreaterThan(0m).LessThan(Limite);
}
