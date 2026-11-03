namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Garde-fous du bac à sable (les templates surchargeables en base sont une frontière de confiance) : durée et itérations par rendu,
/// profondeur d'appels, taille d'un template et d'une sortie (caractères UTF-16), nombre de fichiers d'une génération.
/// </summary>
public sealed record LimitesGeneration(
    TimeSpan DureeMaxRendu,
    int IterationsMax,
    int RecursionMax,
    int TailleMaxTemplate,
    int TailleMaxSortie,
    int FichiersMax)
{
    public static LimitesGeneration Defaut { get; } = new(TimeSpan.FromSeconds(5), 200_000, 50, 256 * 1024, 2 * 1024 * 1024, 10_000);
}
