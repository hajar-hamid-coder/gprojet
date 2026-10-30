using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Modelisation;

public sealed class ModeleService(IModeleRepository modeles, ISuiviProjetService suivi) : IModeleService
{
    public async Task CreerAsync(ContexteEcriture c, ModeleDomaine saisie, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        saisie.ProjetId = c.Projet.Id;
        saisie.Statut = StatutModeleDomaine.Brouillon;
        saisie.Version = await modeles.DerniereVersionAsync(c.Projet.Id, ct) + 1;
        modeles.Ajouter(saisie);
    }

    public Task ModifierAsync(ContexteEcriture c, CancellationToken ct = default) => suivi.ExigerEcritureAsync(c, ct);

    public async Task SupprimerAsync(ContexteEcriture c, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        if (await modeles.ModeleAContenuAsync(c.ModeleRequis.Id, ct))
        {
            throw new ConflitException("Ce modèle contient des modules ou des associations : il ne peut pas être supprimé.");
        }

        modeles.Supprimer(c.ModeleRequis);
    }

    public async Task CreerModuleAsync(ContexteEcriture c, Module saisie, CancellationToken ct = default)
    {
        await ControlerModuleAsync(c, saisie, null, ct);
        saisie.ModeleId = c.ModeleRequis.Id;
        modeles.Ajouter(saisie);
    }

    public Task ModifierModuleAsync(ContexteEcriture c, Module unModule, CancellationToken ct = default) => ControlerModuleAsync(c, unModule, unModule.Id, ct);

    public async Task SupprimerModuleAsync(ContexteEcriture c, Module unModule, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        if (await modeles.ModuleAContenuAsync(unModule.Id, ct))
        {
            throw new ConflitException("Ce module contient des entités ou des énumérations : il ne peut pas être supprimé.");
        }

        modeles.Supprimer(unModule);
    }

    private async Task ControlerModuleAsync(ContexteEcriture c, Module module, Guid? exclureId, CancellationToken ct)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        RegleNommage.ExigerNomTechnique(module.SchemaBd, "Le schéma de base");
        if (await modeles.ModuleCodeExisteAsync(c.ModeleRequis.Id, module.Code, exclureId, ct))
        {
            throw new ConflitException("Un module de ce modèle porte déjà ce code.");
        }
    }
}
