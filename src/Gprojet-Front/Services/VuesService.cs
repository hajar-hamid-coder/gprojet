using Gprojet.Backend.Contracts.Commun;
using Gprojet.Front.Api;
using Gprojet.Front.Models.Commun;

namespace Gprojet.Front.Services;

/// <summary>
/// Logique d'écran des vues enregistrées. Le serveur analyse et exécute toujours dans le périmètre de l'agent : ici, seulement l'enchaînement
/// « analyser puis exécuter » et le lien de chaque ligne. Les erreurs d'API (<see cref="ApiException"/>) remontent à la page.
/// </summary>
public sealed class VuesService(VuesApiClient api, ChargementService chargement)
{
    public async Task<IReadOnlyList<VueDto>> ListerAsync(CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerAsync(ct);
    }

    public async Task<IReadOnlyList<ChampVueDto>> ChampsAsync(CibleDeVue cible, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ChampsAsync(cible, ct);
    }

    /// <summary>Analyse la requête ; si elle est valide, l'exécute (lignes) ; sinon renvoie le verdict d'erreur avec sa position et aucune ligne.</summary>
    public async Task<(AnalyseRequeteDto Analyse, IReadOnlyList<LigneVueDto> Lignes)> ExecuterAsync(FormulaireVue f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        var dto = f.VersRequete();
        var analyse = await api.AnalyserAsync(dto, ct);
        return analyse.Valide ? (analyse, await api.ExecuterAsync(dto, ct)) : (analyse, []);
    }

    public async Task<IReadOnlyList<LigneVueDto>> ResultatsAsync(Guid vueId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ResultatsAsync(vueId, ct);
    }

    /// <summary>Crée la vue, ou met à jour celle en cours de modification.</summary>
    public async Task<VueDto?> EnregistrerAsync(FormulaireVue f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return f.VueId is { } id ? await api.ModifierAsync(id, f.VersSaisie(), ct) : await api.CreerAsync(f.VersSaisie(), ct);
    }

    public async Task SupprimerAsync(Guid vueId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.SupprimerAsync(vueId, ct);
    }

    /// <summary>Lien relatif de la page qui présente la ligne (tâches et tickets : planification de leur projet).</summary>
    public static string Lien(CibleDeVue cible, LigneVueDto l) =>
        cible == CibleDeVue.Projet ? $"projets/{l.Id}" : $"projets/{l.ProjetId}/planification";
}
