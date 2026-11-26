namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Bornes anti-abus du cahier de recette (alignées sur les colonnes de qualite.*).</summary>
public static class LimitesQualite
{
    public const int PlanTitreMax = 200;
    public const int CasTitreMax = 250;
    public const int CampagneTitreMax = 200;
    public const int VersionMax = 100;
    public const int NomAutomatiseMax = 300;
    public const int TexteMax = 4000;
    public const int TicketTitreMax = 200;
    public const int RapportMax = 5_000_000;
    public const int PipelineIdMax = 30;
}
