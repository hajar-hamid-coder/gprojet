using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Modelisation;

public sealed class EnumerationService(IModeleRepository modeles, ISuiviProjetService suivi) : IEnumerationService
{
    public async Task CreerAsync(ContexteEcriture c, Enumeration saisie, CancellationToken ct = default)
    {
        await ControlerAsync(c, saisie, null, ct);
        modeles.Ajouter(saisie);
    }

    public async Task ModifierAsync(ContexteEcriture c, Enumeration enumeration, CancellationToken ct = default)
    {
        await ControlerAsync(c, enumeration, enumeration.Id, ct);
        foreach (var valeur in enumeration.ValeurEnumerations)
        {
            ControlerStockage(enumeration, valeur);
        }
    }

    public async Task SupprimerAsync(ContexteEcriture c, Enumeration enumeration, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        if (await modeles.EnumerationUtiliseeAsync(enumeration.Id, ct))
        {
            throw new ConflitException("Cette énumération est utilisée par un attribut : elle ne peut pas être supprimée.");
        }

        foreach (var valeur in enumeration.ValeurEnumerations.ToList())
        {
            modeles.Supprimer(valeur);
        }

        modeles.Supprimer(enumeration);
    }

    public async Task AjouterValeurAsync(ContexteEcriture c, Enumeration enumeration, ValeurEnumeration saisie, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        ControlerValeur(enumeration, saisie);
        saisie.EnumerationId = enumeration.Id;
        modeles.Ajouter(saisie);
    }

    public async Task ModifierValeurAsync(ContexteEcriture c, Enumeration enumeration, ValeurEnumeration valeur, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        ControlerValeur(enumeration, valeur);
    }

    public async Task SupprimerValeurAsync(ContexteEcriture c, ValeurEnumeration valeur, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        modeles.Supprimer(valeur);
    }

    private async Task ControlerAsync(ContexteEcriture c, Enumeration e, Guid? exclureId, CancellationToken ct)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        _ = await modeles.ObtenirModuleAsync(c.ModeleRequis.Id, e.ModuleId, ct) ?? throw new RegleMetierException("Le module n'appartient pas à ce modèle.");
        RegleNommage.ExigerNomTechnique(e.NomTechnique, "Le nom technique");
        if (await modeles.EnumerationNomExisteAsync(e.ModuleId, e.NomTechnique, exclureId, ct))
        {
            throw new ConflitException("Une énumération de ce module porte déjà ce nom technique.");
        }
    }

    private static void ControlerStockage(Enumeration enumeration, ValeurEnumeration valeur)
    {
        if (enumeration.Stockage == StockageEnumeration.Entier && valeur.Valeur is null)
        {
            throw new RegleMetierException("Une énumération stockée en ENTIER exige une valeur entière pour chaque élément.");
        }

        if (enumeration.Stockage == StockageEnumeration.Texte && valeur.Valeur is not null)
        {
            throw new RegleMetierException("Une énumération stockée en TEXTE n'admet pas de valeur entière.");
        }
    }

    private static void ControlerValeur(Enumeration enumeration, ValeurEnumeration valeur)
    {
        ControlerStockage(enumeration, valeur);
        var autres = enumeration.ValeurEnumerations.Where(v => v.Id != valeur.Id && !v.EstSupprime).ToList();
        if (autres.Any(v => v.Code == valeur.Code))
        {
            throw new ConflitException("Une valeur de cette énumération porte déjà ce code.");
        }

        if (valeur.Valeur is { } entier && autres.Any(v => v.Valeur == entier))
        {
            throw new ConflitException("Une valeur de cette énumération porte déjà cette valeur entière.");
        }
    }
}
