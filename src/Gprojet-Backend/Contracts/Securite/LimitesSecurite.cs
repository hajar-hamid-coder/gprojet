namespace Gprojet.Backend.Contracts.Securite;

/// <summary>Bornes anti-abus de la gestion des vulnérabilités, des checklists et des menaces.</summary>
public static class LimitesSecurite
{
    public const int RapportMax = 5_000_000;

    public const int TexteMax = 4000;
}
