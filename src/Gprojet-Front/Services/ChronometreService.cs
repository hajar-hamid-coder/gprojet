using Gprojet.Backend.Contracts.Temps;
using Gprojet.Front.Api;

namespace Gprojet.Front.Services;

/// <summary>Chronomètre actif de l'utilisateur, partagé entre le widget de la barre d'application et les pages qui le démarrent.</summary>
public sealed class ChronometreService(TempsApiClient api)
{
    public ChronometreDto? Actif { get; private set; }

    /// <summary>Saisie créée par le dernier arrêt, affichée par le widget jusqu'au prochain démarrage.</summary>
    public SaisieTempsDto? DerniereSaisie { get; private set; }

    public event Action? Changed;

    public async Task ChargerAsync(CancellationToken ct = default)
    {
        Actif = await api.ObtenirChronometreAsync(ct);
        Changed?.Invoke();
    }

    public async Task DemarrerAsync(Guid ticketId, CancellationToken ct = default)
    {
        Actif = await api.DemarrerChronometreAsync(new DemarrerChronometreDto(ticketId, null), ct);
        DerniereSaisie = null;
        Changed?.Invoke();
    }

    public async Task ArreterAsync(CancellationToken ct = default)
    {
        DerniereSaisie = await api.ArreterChronometreAsync(ct);
        Actif = null;
        Changed?.Invoke();
    }
}
