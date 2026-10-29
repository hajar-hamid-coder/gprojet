using Gprojet.Backend.Repositories.Planification;

namespace Gprojet.Backend.Services.Planification;

/// <summary>
/// Calcul pur (sans base) de la remontée ticket → tâche → phase → projet (H-103). Tout est arrondi à 0,01 ; avancement borné à 0..100.
/// </summary>
public static class CalculAvancement
{
    /// <summary>
    /// Tâche terminée : 100 %, reste 0. Sans ticket : charge propre, avancement 0. Avec tickets : charge = Σ estimations, reste = Σ restes
    /// des tickets non terminés (reste saisi, sinon estimation), avancement = (charge − reste) / charge ; sans estimation, part de tickets terminés
    /// (la charge propre sert alors de poids et le reste en découle).
    /// </summary>
    public static CumulAvancement Tache(decimal chargePropreH, bool terminee, IReadOnlyCollection<TicketAvancement> tickets)
    {
        var propre = Math.Max(chargePropreH, 0m);
        if (tickets.Count == 0)
        {
            return terminee ? new(propre, 0m, 100m) : new(propre, propre, 0m);
        }

        var charge = tickets.Sum(t => Math.Max(t.EstimationH ?? 0m, 0m));
        var reste = tickets.Sum(t => t.EstTermine ? 0m : Math.Max(t.ResteAFaireH ?? t.EstimationH ?? 0m, 0m));
        var pct = charge > 0m ? (charge - reste) / charge * 100m : tickets.Count(t => t.EstTermine) * 100m / tickets.Count;
        pct = terminee ? 100m : Math.Clamp(pct, 0m, 100m);
        if (charge <= 0m)
        {
            charge = propre;
            reste = propre * (100m - pct) / 100m;
        }

        return new(Arrondir(charge), terminee ? 0m : Arrondir(reste), Arrondir(pct));
    }

    /// <summary>Phase ou projet : charges et restes additionnés, avancement pondéré par la charge (moyenne simple si toutes les charges sont nulles).</summary>
    public static CumulAvancement Agreger(IEnumerable<CumulAvancement> elements)
    {
        var liste = elements.ToList();
        var charge = liste.Sum(e => e.ChargeH);
        var pct = charge > 0m ? liste.Sum(e => e.Pct * e.ChargeH) / charge : liste.Count > 0 ? liste.Average(e => e.Pct) : 0m;
        return new(Arrondir(charge), Arrondir(liste.Sum(e => e.ResteH)), Arrondir(Math.Clamp(pct, 0m, 100m)));
    }

    private static decimal Arrondir(decimal valeur) => Math.Round(valeur, 2, MidpointRounding.AwayFromZero);
}
