using Microsoft.JSInterop;

namespace Gprojet.Front.Services;

/// <summary>
/// État PWA vu par l'interface : installation proposée par le navigateur, connexion réseau. Le refus de l'invitation est mémorisé
/// dans le localStorage (illisible ou bloqué : l'invitation reste simplement fermable pour la session).
/// </summary>
public sealed class PwaService(IJSRuntime js) : IDisposable
{
    public const string CleRefus = "gp.pwa.invitation-refusee";

    private bool _installable;
    private bool _refusee;
    private DotNetObjectReference<PwaService>? _ref;

    public event Action? Change;

    public bool InvitationVisible => _installable && !_refusee;

    public bool EnLigne { get; private set; } = true;

    public async Task DemarrerAsync()
    {
        if (_ref is not null)
        {
            return;
        }

        try
        {
            _refusee = await js.InvokeAsync<string?>("gpStockage.lire", CleRefus) == "1";
            _ref = DotNetObjectReference.Create(this);
            await js.InvokeVoidAsync("gpPwa.demarrer", _ref);
        }
        catch (Exception e) when (e is JSException or InvalidOperationException)
        {
            // PWA indisponible (pré-rendu, navigateur ancien) : l'application fonctionne sans.
        }
    }

    [JSInvokable]
    public void SurEtat(bool installable, bool enLigne)
    {
        _installable = installable;
        EnLigne = enLigne;
        Change?.Invoke();
    }

    public async Task InstallerAsync()
    {
        try
        {
            await js.InvokeVoidAsync("gpPwa.installer");
        }
        catch (JSException)
        {
            // Invitation déjà consommée : rien à faire.
        }
    }

    public async Task RefuserAsync()
    {
        _refusee = true;
        Change?.Invoke();
        await js.InvokeVoidAsync("gpStockage.ecrire", CleRefus, "1");
    }

    // La référence libérée fait échouer l'appel JS suivant, que gpPwa ignore : pas d'aller-retour de fermeture.
    public void Dispose()
    {
        _ref?.Dispose();
        _ref = null;
    }
}
