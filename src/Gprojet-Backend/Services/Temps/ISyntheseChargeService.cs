namespace Gprojet.Backend.Services.Temps;

/// <summary>Prévu, consommé, reste à faire et écarts d'un projet, de ses phases et de ses tâches (lecture seule).</summary>
public interface ISyntheseChargeService
{
    /// <summary>Synthèse au jour <paramref name="aujourdhui"/>, ou null si le projet n'existe pas. Le périmètre est contrôlé par l'appelant.</summary>
    Task<SyntheseCalculee?> CalculerAsync(Guid projetId, DateOnly aujourdhui, CancellationToken ct = default);
}
