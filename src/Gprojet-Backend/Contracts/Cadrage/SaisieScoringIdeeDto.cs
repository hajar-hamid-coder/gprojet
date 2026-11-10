namespace Gprojet.Backend.Contracts.Cadrage;

/// <summary>
/// Critères de priorisation d'une idée. RICE = Reach × Impact × Confiance ÷ Effort (impact 0,25 / 0,5 / 1 / 2 / 3, confiance de 0 à 1) ;
/// valeur / effort = Valeur ÷ Effort (1 à 5). L'effort (1 à 5) sert aux deux méthodes. Un critère nul efface la valeur saisie.
/// </summary>
public sealed record SaisieScoringIdeeDto(int? Reach = null, decimal? Impact = null, decimal? Confiance = null, short? Valeur = null, short? Effort = null);
