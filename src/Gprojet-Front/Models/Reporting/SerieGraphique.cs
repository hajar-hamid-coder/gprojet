namespace Gprojet.Front.Models.Reporting;

/// <summary>Série d'un graphique ; <paramref name="Couleurs"/> = noms de variables CSS de la charte (une par valeur).</summary>
public sealed record SerieGraphique(string Libelle, IReadOnlyList<decimal> Valeurs, IReadOnlyList<string> Couleurs);
