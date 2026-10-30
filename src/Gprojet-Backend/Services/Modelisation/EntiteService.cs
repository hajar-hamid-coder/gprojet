using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Modelisation;

public sealed class EntiteService(IModeleRepository modeles, ISuiviProjetService suivi) : IEntiteService
{
    private const int ProfondeurMax = 100;

    public async Task CreerAsync(ContexteEcriture c, Entite saisie, CancellationToken ct = default)
    {
        if (saisie.AttributLibelleId is not null)
        {
            throw new RegleMetierException("L'attribut libellé se désigne après la création de l'entité, parmi ses attributs.");
        }

        await ControlerAsync(c, saisie, null, ct);
        modeles.Ajouter(saisie);
    }

    public async Task ModifierAsync(ContexteEcriture c, Entite entite, CancellationToken ct = default)
    {
        await ControlerAsync(c, entite, entite.Id, ct);
        if (entite.AttributLibelleId is { } libelle && await modeles.ObtenirAttributEntiteAsync(entite.Id, libelle, ct) is null)
        {
            throw new RegleMetierException("L'attribut libellé doit être un attribut de l'entité.");
        }
    }

    public async Task SupprimerAsync(ContexteEcriture c, Entite entite, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        if (await modeles.EntiteADesEnfantsAsync(entite.Id, ct))
        {
            throw new ConflitException("Cette entité est le parent d'héritage d'une autre entité : elle ne peut pas être supprimée.");
        }

        foreach (var methode in entite.Methodes.ToList())
        {
            foreach (var parametre in methode.ParametreMethodes.ToList())
            {
                modeles.Supprimer(parametre);
            }

            modeles.Supprimer(methode);
        }

        foreach (var index in entite.IndexEntites.ToList())
        {
            foreach (var ligne in index.IndexAttributs.ToList())
            {
                modeles.Supprimer(ligne);
            }

            modeles.Supprimer(index);
        }

        foreach (var patte in entite.Pattes.ToList())
        {
            modeles.Supprimer(patte);
        }

        foreach (var attribut in entite.Attributs.ToList())
        {
            modeles.Supprimer(attribut);
        }

        modeles.Supprimer(entite);
    }

    private async Task ControlerAsync(ContexteEcriture c, Entite e, Guid? exclureId, CancellationToken ct)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        _ = await modeles.ObtenirModuleAsync(c.ModeleRequis.Id, e.ModuleId, ct) ?? throw new RegleMetierException("Le module n'appartient pas à ce modèle.");
        RegleNommage.ExigerNomTechnique(e.NomTechnique, "Le nom technique");
        if (await modeles.EntiteNomExisteAsync(e.ModuleId, e.NomTechnique, exclureId, ct))
        {
            throw new ConflitException("Une entité de ce module porte déjà ce nom technique.");
        }

        if (e.EntiteParentId is { } parentId)
        {
            await ControlerHeritageAsync(c, e, parentId, ct);
        }
    }

    private async Task ControlerHeritageAsync(ContexteEcriture c, Entite e, Guid parentId, CancellationToken ct)
    {
        if (parentId == e.Id)
        {
            throw new RegleMetierException("Une entité ne peut pas hériter d'elle-même.");
        }

        _ = await modeles.ObtenirEntiteAsync(c.ModeleRequis.Id, parentId, ct) ?? throw new RegleMetierException("L'entité parente n'appartient pas à ce modèle.");
        var courant = parentId;
        for (var i = 0; i < ProfondeurMax && await modeles.ParentDeAsync(courant, ct) is { } ancetre; i++)
        {
            if (ancetre == e.Id)
            {
                throw new RegleMetierException("Cet héritage créerait un cycle.");
            }

            courant = ancetre;
        }
    }
}
