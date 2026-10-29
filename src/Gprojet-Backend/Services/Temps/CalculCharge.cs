namespace Gprojet.Backend.Services.Temps;

/// <summary>
/// Calcul pur (sans base) de la synthèse de charge (H-120). Heures → jours-homme par <c>temps.heures_par_jour</c>, arrondis à 0,01.
/// Le test d'alerte porte sur les heures brutes (jamais sur des valeurs arrondies).
/// </summary>
public static class CalculCharge
{
    /// <summary>
    /// Estimé = heures estimées / heures par jour ; écart = consommé − estimé ; % = consommé / estimé (absent sans estimation, donc jamais de
    /// division par zéro) ; alerte quand consommé / estimé ≥ seuil %.
    /// </summary>
    public static LigneSynthese Ligne(Guid id, Guid? parentId, string libelle, decimal estimeH, decimal consommeH, decimal resteH, decimal heuresParJour, decimal seuilPct)
    {
        var avecEstimation = estimeH > 0m;
        return new LigneSynthese(
            id,
            parentId,
            libelle,
            Jours(estimeH, heuresParJour),
            Jours(consommeH, heuresParJour),
            Jours(resteH, heuresParJour),
            Jours(consommeH - estimeH, heuresParJour),
            avecEstimation ? Math.Round(consommeH / estimeH * 100m, 2, MidpointRounding.AwayFromZero) : null,
            avecEstimation && consommeH * 100m >= seuilPct * estimeH);
    }

    public static decimal Jours(decimal heures, decimal heuresParJour) => Math.Round(heures / heuresParJour, 2, MidpointRounding.AwayFromZero);
}
