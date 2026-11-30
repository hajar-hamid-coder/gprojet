using Gprojet.Backend.Contracts.Commun;
using Gprojet.Front.Models;
using Gprojet.Front.State;
using Microsoft.JSInterop;

namespace Gprojet.Front.Services;

/// <summary>
/// Parcours d'accueil par rôle, affiché une seule fois par utilisateur (localStorage, une clé par utilisateur).
/// Stockage indisponible : le refus reste en mémoire, donc le parcours ne s'affiche qu'une fois par session, sans boucle.
/// </summary>
public sealed class ParcoursAccueilService(IJSRuntime js, UtilisateurCourantState utilisateur)
{
    private static readonly string[] RolesChef = [RolesApplication.Directeur, RolesApplication.ChefDivision, RolesApplication.ChefService, RolesApplication.ResponsableEntite];
    private static readonly string[] RolesAffectation = [RolesApplication.DroitAffecterDivision, RolesApplication.DroitAffecterService, RolesApplication.DroitGererEquipe];

    private static readonly EtapeAccueil[] EtapesAgent =
    [
        new("AccAgent1Titre", "AccAgent1Texte", "ma-journee"),
        new("AccAgent2Titre", "AccAgent2Texte", "temps"),
        new("AccAgent3Titre", "AccAgent3Texte", "taches"),
        new("AccAgent4Titre", "AccAgent4Texte", "aide"),
    ];

    private static readonly EtapeAccueil[] EtapesChef =
    [
        new("AccChef1Titre", "AccChef1Texte", "projets"),
        new("AccChef2Titre", "AccChef2Texte", "projets/nouveau", [RolesApplication.DroitCreerProjet]),
        new("AccChef3Titre", "AccChef3Texte", "projets/a-affecter", RolesAffectation),
        new("AccChef4Titre", "AccChef4Texte", "reporting"),
    ];

    private bool _charge;
    private bool _vu;
    private string? _cle;
    private IReadOnlyList<EtapeAccueil> _etapes = [];

    public event Action? Change;

    public bool Visible { get; private set; }

    public IReadOnlyList<EtapeAccueil> Etapes => _etapes;

    public int Pas { get; private set; }

    public bool EstDernierePas => Pas >= _etapes.Count - 1;

    public async Task ChargerAsync()
    {
        if (_charge)
        {
            return;
        }

        _charge = true;
        var u = await utilisateur.ObtenirAsync();
        if (!u.Authentifie || u.Id is not { } id)
        {
            return;
        }

        _cle = $"gp.accueil.{id}.vu";
        _etapes = EtapesPour(u.Roles);
        _vu = _vu || await LireVuAsync();
        Visible = !_vu && _etapes.Count > 0;
        Change?.Invoke();
    }

    // Rejouable depuis la page Aide : sans effet tant que l'utilisateur n'est pas chargé.
    public void Rejouer()
    {
        if (_cle is null || _etapes.Count == 0)
        {
            return;
        }

        Pas = 0;
        Visible = true;
        Change?.Invoke();
    }

    public void Suivant()
    {
        if (!EstDernierePas)
        {
            Pas++;
            Change?.Invoke();
        }
    }

    public void Precedent()
    {
        if (Pas > 0)
        {
            Pas--;
            Change?.Invoke();
        }
    }

    public async Task FermerAsync()
    {
        if (!Visible)
        {
            return;
        }

        Visible = false;
        _vu = true;
        Change?.Invoke();
        await EcrireVuAsync();
    }

    // Filtre par rôle : une étape n'est proposée que si la page qu'elle ouvre est accessible au rôle (mêmes rôles que le menu).
    internal static IReadOnlyList<EtapeAccueil> EtapesPour(IReadOnlyList<string> roles)
    {
        var source = roles.Any(r => RolesChef.Contains(r)) ? EtapesChef : EtapesAgent;
        return [.. source.Where(e => e.RolesRequis is null || roles.Any(r => e.RolesRequis.Contains(r)))];
    }

    private async Task<bool> LireVuAsync()
    {
        try
        {
            return await js.InvokeAsync<string?>("gpStockage.lire", _cle) == "1";
        }
        catch (Exception e) when (e is JSException or JSDisconnectedException or InvalidOperationException)
        {
            return false;
        }
    }

    private async Task EcrireVuAsync()
    {
        try
        {
            await js.InvokeVoidAsync("gpStockage.ecrire", _cle, "1");
        }
        catch (Exception e) when (e is JSException or JSDisconnectedException or InvalidOperationException)
        {
            // Stockage indisponible : le refus reste en mémoire pour la session.
        }
    }
}
