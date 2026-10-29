using System.Globalization;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Repositories.Commun;

namespace Gprojet.Backend.Services.Temps;

public sealed class ParametresTempsService(IParametreRepository parametres) : IParametresTempsService
{
    private const string CleHeuresParJour = "temps.heures_par_jour";

    public async Task DefinirHeuresParJourAsync(decimal heures, CancellationToken ct = default)
    {
        var valeur = heures.ToString(CultureInfo.InvariantCulture);
        var parametre = await parametres.GetByCleAsync(CleHeuresParJour, ct);
        if (parametre is null)
        {
            parametres.Ajouter(new Parametre
            {
                Cle = CleHeuresParJour,
                Valeur = valeur,
                TypeValeur = TypeValeurParametre.Decimal,
                Description = "Conversion heures → jours-homme",
            });
        }
        else
        {
            parametre.Valeur = valeur;
        }
    }
}
