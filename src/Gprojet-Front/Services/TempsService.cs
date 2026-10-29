using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Front.Api;
using Gprojet.Front.Models.Temps;

namespace Gprojet.Front.Services;

/// <summary>Logique d'écran de la feuille de temps et de la validation. Les erreurs d'API (<see cref="ApiException"/>) remontent à la page.</summary>
public sealed class TempsService(TempsApiClient api, PlanificationApiClient planification, ChargementService chargement)
{
    public async Task<SemaineTemps> ChargerSemaineAsync(DateOnly lundi, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        var feuille = api.ObtenirFeuilleAsync(lundi, ct);
        var categories = api.ListerCategoriesAsync(ct);
        var tickets = await TicketsAsync(ct);
        var f = await feuille ?? new FeuilleTempsDto(null, lundi, StatutDeFeuilleTemps.Brouillon, null, []);
        // shortcut: toutes les tâches des projets où l'agent a des tickets ou des saisies ; filtrer côté serveur si un projet devient très gros.
        var projets = tickets.Select(k => k.ProjetId).Concat(f.Saisies.Where(s => s.ProjetId is not null).Select(s => s.ProjetId!.Value)).Distinct();
        var taches = new List<TacheDto>();
        foreach (var p in projets)
        {
            taches.AddRange(await TachesAsync(p, ct));
        }

        return new SemaineTemps(f, [.. (await categories).Where(c => c.Actif)], SemaineTemps.CiblesDe(tickets, taches));
    }

    // Les libellés des cibles sont un confort : une erreur de lecture ne doit pas empêcher d'ouvrir la feuille.
    private async Task<IReadOnlyList<TicketDto>> TicketsAsync(CancellationToken ct)
    {
        try { return await planification.ListerMesTicketsAsync(ct); }
        catch (Exception e) when (e is ApiException or HttpRequestException) { return []; }
    }

    private async Task<IReadOnlyList<TacheDto>> TachesAsync(Guid projetId, CancellationToken ct)
    {
        try { return await planification.ListerTachesAsync(projetId, ct); }
        catch (Exception e) when (e is ApiException or HttpRequestException) { return []; }
    }

    public async Task<FeuilleTempsDto> SoumettreAsync(DateOnly lundi, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.SoumettreAsync(lundi, ct) ?? throw new ApiException(500);
    }

    public async Task EnregistrerSaisieAsync(Guid? saisieId, SaisirTempsDto dto, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        if (saisieId is { } id)
        {
            await api.ModifierSaisieAsync(id, dto, ct);
        }
        else
        {
            await api.CreerSaisieAsync(dto, ct);
        }
    }

    public async Task SupprimerSaisieAsync(Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.SupprimerSaisieAsync(id, ct);
    }

    public async Task<FileValidation> ChargerFileAsync(CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        var categories = api.ListerCategoriesAsync(ct);
        var feuilles = await api.ListerValidationsAsync(ct);
        return new FileValidation(feuilles, await categories);
    }

    public async Task<FeuilleTempsDto?> ObtenirAValiderAsync(Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ObtenirValidationAsync(id, ct);
    }

    public async Task DeciderAsync(Guid id, bool valider, string? motif, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.DeciderAsync(id, new DeciderFeuilleTempsDto(valider, valider ? null : motif?.Trim()), ct);
    }

    /// <summary>Null si l'API refuse la consolidation (403) : le verrouillage de période est alors masqué.</summary>
    public async Task<IReadOnlyList<LigneConsolidationTempsDto>?> ConsoliderSiAutoriseAsync(DateOnly debut, DateOnly fin, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        try { return await api.ConsoliderAsync(debut, fin, ct); }
        catch (ApiException e) when (e.Statut == 403) { return null; }
    }

    public async Task<int> VerrouillerAsync(DateOnly debut, DateOnly fin, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return (await api.VerrouillerAsync(new VerrouillerPeriodeDto(debut, fin), ct))?.FeuillesVerrouillees ?? 0;
    }
}
