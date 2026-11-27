namespace Gprojet.Backend.Services.Planification.Importation;

/// <summary>Bornes de lecture d'un fichier non fiable (la taille du fichier et les bornes de la demande sont dans <c>Contracts.Planification.LimitesImport</c>).</summary>
public static class LimitesLecture
{
    public const int ElementsMax = 1000;

    public const int ColonnesMax = 100;

    public const int ProfondeurJsonMax = 32;

    public const int TexteMax = 250;

    public const int DescriptionMax = 20000;
}
