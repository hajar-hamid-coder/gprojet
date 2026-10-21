using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Front.Api;
using Gprojet.Front.Services;

namespace Gprojet.Front.State;

/// <summary>Délégations reçues et actives aujourd'hui (bandeau « vous agissez par délégation »), chargées une fois par session.</summary>
public sealed class DelegationsState(OrganisationService service, UtilisateurCourantState utilisateur)
{
    private bool _charge;

    public IReadOnlyList<DelegationDto> Actives { get; private set; } = [];

    public event Action? Changed;

    public async Task ChargerAsync()
    {
        if (_charge)
        {
            return;
        }

        _charge = true;
        try
        {
            var moi = (await utilisateur.ObtenirAsync()).Id;
            var jour = DateOnly.FromDateTime(DateTime.Today);
            // Le serveur reste l'autorité (délégant toujours responsable) ; le bandeau est informatif, une erreur le masque.
            Actives = [.. (await service.ListerDelegationsAsync()).Where(d => d.DelegataireId == moi && d.DateDebut <= jour && jour <= d.DateFin)];
        }
        catch (Exception e) when (e is ApiException or HttpRequestException)
        {
            Actives = [];
        }

        Changed?.Invoke();
    }
}
