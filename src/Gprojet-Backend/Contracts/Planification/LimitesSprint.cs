namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Bornes du mode Scrum et cartes du planning poker (suite de Fibonacci).</summary>
public static class LimitesSprint
{
    public const int NomMax = 150;

    public const int TexteRetroMax = 500;

    public const decimal DisponibiliteMaxJh = 999m;

    /// <summary>Valeurs permises d'un vote et des points retenus.</summary>
    public static readonly IReadOnlyList<decimal> CartesPoker = [0m, 0.5m, 1m, 2m, 3m, 5m, 8m, 13m, 21m, 34m, 55m, 89m];
}
