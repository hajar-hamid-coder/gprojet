namespace Gprojet.Backend.Services.Temps;

/// <summary>Écriture des paramètres du temps (pas de commit : le cas d'usage le gère).</summary>
public interface IParametresTempsService
{
    /// <summary>Crée le paramètre <c>temps.heures_par_jour</c> à la première écriture, le met à jour ensuite.</summary>
    Task DefinirHeuresParJourAsync(decimal heures, CancellationToken ct = default);
}
