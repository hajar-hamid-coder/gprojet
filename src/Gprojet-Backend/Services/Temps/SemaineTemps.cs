namespace Gprojet.Backend.Services.Temps;

/// <summary>Semaine ISO d'une feuille de temps.</summary>
public static class SemaineTemps
{
    /// <summary>Lundi de la semaine ISO de <paramref name="jour"/>.</summary>
    public static DateOnly LundiDe(DateOnly jour) => jour.AddDays(-(((int)jour.DayOfWeek + 6) % 7));
}
