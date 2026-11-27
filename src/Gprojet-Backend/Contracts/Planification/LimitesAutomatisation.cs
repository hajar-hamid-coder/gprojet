namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Bornes des règles d'automatisation.</summary>
public static class LimitesAutomatisation
{
    public const int NomMax = 150;

    public const int ActionsMax = 5;

    public const int JoursInactifMax = 365;

    /// <summary>Profondeur maximale d'une chaîne de règles déclenchées en cascade ; au-delà, la chaîne est arrêtée, journalisée BOUCLE et signalée au chef de projet.</summary>
    public const int ProfondeurMax = 5;
}
