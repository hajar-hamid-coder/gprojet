namespace Gprojet.Backend.Services.Temps;

/// <summary>Conversion d'une durée de chronomètre en heures saisies (H-116).</summary>
public static class ArrondiChronometre
{
    private const decimal Quart = 15m;

    /// <summary>Durée arrondie au quart d'heure supérieur, au moins 0,25 h : 1 h 08 donne 1,25 h, 60 min pile 1,00 h, 0 min 0,25 h.</summary>
    public static decimal EnHeures(TimeSpan duree) =>
        Math.Max(1m, Math.Ceiling(duree.Ticks / (decimal)TimeSpan.TicksPerMinute / Quart)) * 0.25m;
}
