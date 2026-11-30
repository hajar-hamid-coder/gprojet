using System.Text.Json;
using Gprojet.Front.Models;
using Gprojet.Front.State;
using Microsoft.JSInterop;

namespace Gprojet.Front.Services;

/// <summary>
/// Favoris et pages récentes de l'utilisateur courant, dans le localStorage du navigateur (une clé par utilisateur).
/// Seules les pages du catalogue sont stockées : aucune donnée métier, donc aucun titre qui survivrait à une perte d'accès.
/// Stockage indisponible : listes vides ou non sauvegardées, sans erreur affichée.
/// </summary>
public sealed class FavorisNavigationService(IJSRuntime js, UtilisateurCourantState utilisateur)
{
    public const int NbRecents = 5;

    private List<string> _favoris = [];
    private List<string> _recents = [];
    private string? _cle;
    private bool _charge;

    public IReadOnlyList<CommandePalette> Favoris => Commandes(_favoris);

    public IReadOnlyList<CommandePalette> Recents => Commandes(_recents);

    public bool EstFavori(string href) => _favoris.Contains(href);

    public async Task ChargerAsync()
    {
        if (_charge)
        {
            return;
        }

        _charge = true;
        if ((await utilisateur.ObtenirAsync()).Id is not { } id)
        {
            return;
        }

        _cle = $"gp.nav.{id}";
        _favoris = await LireAsync(_cle + ".favoris");
        _recents = await LireAsync(_cle + ".recents");
    }

    public async Task BasculerFavoriAsync(string href)
    {
        if (_cle is null || Trouver(href) is null)
        {
            return;
        }

        if (!_favoris.Remove(href))
        {
            _favoris.Add(href);
        }

        await EcrireAsync(_cle + ".favoris", _favoris);
    }

    public async Task EnregistrerVisiteAsync(string href)
    {
        if (_cle is null || Trouver(href) is null)
        {
            return;
        }

        _recents.Remove(href);
        _recents.Insert(0, href);
        if (_recents.Count > NbRecents)
        {
            _recents.RemoveRange(NbRecents, _recents.Count - NbRecents);
        }

        await EcrireAsync(_cle + ".recents", _recents);
    }

    private static CommandePalette? Trouver(string href) => CommandePalette.Catalogue.FirstOrDefault(c => c.Href == href);

    private static List<CommandePalette> Commandes(IEnumerable<string> hrefs) => [.. hrefs.Select(Trouver).OfType<CommandePalette>()];

    private async Task<List<string>> LireAsync(string cle)
    {
        try
        {
            var json = await js.InvokeAsync<string?>("gpStockage.lire", cle);
            var liste = json is null ? null : JsonSerializer.Deserialize<List<string>>(json);
            return [.. (liste ?? []).Where(h => Trouver(h) is not null).Distinct()];
        }
        catch (Exception e) when (e is JSException or JSDisconnectedException or JsonException)
        {
            return [];
        }
    }

    private async Task EcrireAsync(string cle, List<string> valeurs)
    {
        try
        {
            await js.InvokeVoidAsync("gpStockage.ecrire", cle, JsonSerializer.Serialize(valeurs));
        }
        catch (Exception e) when (e is JSException or JSDisconnectedException)
        {
            // Stockage indisponible : la liste reste valable pour la session.
        }
    }
}
