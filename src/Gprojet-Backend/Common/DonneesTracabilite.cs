namespace Gprojet.Backend.Common;

/// <summary>
/// Données brutes de la matrice d'un projet : exigences courantes (numéro croissant), écrans (numéro croissant) et liens dont la cible appartient au même
/// projet (les cibles d'un autre projet ou supprimées n'y figurent jamais).
/// </summary>
public sealed record DonneesTracabilite(IReadOnlyList<ExigenceTracee> Exigences, IReadOnlyList<EcranTrace> Ecrans, IReadOnlyList<LienTrace> Liens);
