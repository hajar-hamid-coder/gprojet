using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Front.Api;
using Gprojet.Front.Models.Modelisation;

namespace Gprojet.Front.Services;

/// <summary>Logique d'écran des diagrammes documentaires. Les erreurs d'API (<see cref="ApiException"/>) remontent.</summary>
public sealed class DiagrammeTexteService(DiagrammesApiClient diagrammes, PlanificationApiClient planification, ChargementService chargement)
{
    public async Task<VueDiagrammeTexte> ChargerAsync(Guid projetId, Guid modeleId, Guid diagrammeId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        var diagramme = diagrammes.ObtenirAsync(projetId, modeleId, diagrammeId, ct);
        var tickets = planification.ListerTicketsAsync(projetId, ct);
        await Task.WhenAll(diagramme, tickets);
        return new VueDiagrammeTexte(await diagramme ?? throw new ApiException(404), await tickets);
    }

    public async Task<DiagrammeDto> EnregistrerAsync(Guid projetId, Guid modeleId, Guid diagrammeId, FormulaireDiagrammeTexte f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await diagrammes.ModifierAsync(projetId, modeleId, diagrammeId, f.VersDto(), ct) ?? throw new ApiException(404);
    }

    public async Task SupprimerAsync(Guid projetId, Guid modeleId, Guid diagrammeId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await diagrammes.SupprimerAsync(projetId, modeleId, diagrammeId, ct);
    }
}
