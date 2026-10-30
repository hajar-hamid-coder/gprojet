using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Modelisation;

public sealed class MethodeService(IModeleRepository modeles, ISuiviProjetService suivi) : IMethodeService
{
    public async Task CreerAsync(ContexteEcriture c, Entite entite, Methode saisie, CancellationToken ct = default)
    {
        await ControlerAsync(c, saisie, ct);
        saisie.EntiteId = entite.Id;
        modeles.Ajouter(saisie);
    }

    public Task ModifierAsync(ContexteEcriture c, Methode methode, CancellationToken ct = default) => ControlerAsync(c, methode, ct);

    public async Task SupprimerAsync(ContexteEcriture c, Methode methode, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        foreach (var parametre in methode.ParametreMethodes.ToList())
        {
            modeles.Supprimer(parametre);
        }

        modeles.Supprimer(methode);
    }

    public async Task AjouterParametreAsync(ContexteEcriture c, Methode methode, ParametreMethode saisie, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        ControlerParametre(methode, saisie);
        saisie.MethodeId = methode.Id;
        modeles.Ajouter(saisie);
    }

    public async Task ModifierParametreAsync(ContexteEcriture c, Methode methode, ParametreMethode parametre, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        ControlerParametre(methode, parametre);
    }

    public async Task SupprimerParametreAsync(ContexteEcriture c, ParametreMethode parametre, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        modeles.Supprimer(parametre);
    }

    private async Task ControlerAsync(ContexteEcriture c, Methode methode, CancellationToken ct)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        RegleNommage.ExigerIdentifiant(methode.Nom, "Le nom de la méthode");
    }

    private static void ControlerParametre(Methode methode, ParametreMethode parametre)
    {
        RegleNommage.ExigerIdentifiant(parametre.Nom, "Le nom du paramètre");
        if (parametre.ValeurDefaut is not null && !parametre.EstOptionnel)
        {
            throw new RegleMetierException("Une valeur par défaut suppose un paramètre optionnel.");
        }

        var autres = methode.ParametreMethodes.Where(p => p.Id != parametre.Id && !p.EstSupprime).ToList();
        if (autres.Any(p => p.Nom == parametre.Nom))
        {
            throw new ConflitException("Un paramètre de cette méthode porte déjà ce nom.");
        }

        // Un paramètre obligatoire ne peut pas suivre un paramètre optionnel (ordre d'appel).
        var tous = autres.Append(parametre).OrderBy(p => p.Ordre).ToList();
        var premierOptionnel = tous.FindIndex(p => p.EstOptionnel);
        if (premierOptionnel >= 0 && tous.Skip(premierOptionnel).Any(p => !p.EstOptionnel))
        {
            throw new RegleMetierException("Un paramètre obligatoire ne peut pas suivre un paramètre optionnel.");
        }
    }
}
