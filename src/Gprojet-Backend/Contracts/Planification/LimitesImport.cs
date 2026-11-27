namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Bornes d'un import (fichiers non fiables).</summary>
public static class LimitesImport
{
    /// <summary>Taille maximale du fichier décodé.</summary>
    public const int OctetsMax = 5 * 1024 * 1024;

    /// <summary>Taille maximale du contenu encodé en base 64 (4/3 du fichier).</summary>
    public const int Base64Max = OctetsMax / 3 * 4 + 4;

    /// <summary>Nombre maximal d'éléments (tâches, tickets) par import.</summary>
    public const int ElementsMax = 1000;

    public const int ColonnesMax = 100;
}
