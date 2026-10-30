using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Modelisation;

public sealed class IndexService(IModeleRepository modeles, ISuiviProjetService suivi) : IIndexService
{
    public async Task CreerAsync(ContexteEcriture c, Entite entite, IndexEntite saisie, CancellationToken ct = default)
    {
        saisie.EntiteId = entite.Id;
        await ControlerAsync(c, saisie, null, ct);
        modeles.Ajouter(saisie);
    }

    public Task ModifierAsync(ContexteEcriture c, IndexEntite index, CancellationToken ct = default) => ControlerAsync(c, index, index.Id, ct);

    public async Task SupprimerAsync(ContexteEcriture c, IndexEntite index, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        foreach (var ligne in index.IndexAttributs.ToList())
        {
            modeles.Supprimer(ligne);
        }

        modeles.Supprimer(index);
    }

    public async Task AjouterAttributAsync(ContexteEcriture c, IndexEntite index, IndexAttribut saisie, CancellationToken ct = default)
    {
        await ControlerAttributAsync(c, index, saisie, ct);
        saisie.IndexId = index.Id;
        modeles.Ajouter(saisie);
    }

    public Task ModifierAttributAsync(ContexteEcriture c, IndexEntite index, IndexAttribut ligne, CancellationToken ct = default) =>
        ControlerAttributAsync(c, index, ligne, ct);

    public async Task SupprimerAttributAsync(ContexteEcriture c, IndexAttribut ligne, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        modeles.Supprimer(ligne);
    }

    private async Task ControlerAsync(ContexteEcriture c, IndexEntite index, Guid? exclureId, CancellationToken ct)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        RegleNommage.ExigerNomTechnique(index.Nom, "Le nom de l'index");
        if (await modeles.IndexNomExisteAsync(index.EntiteId, index.Nom, exclureId, ct))
        {
            throw new ConflitException("Un index de cette entité porte déjà ce nom.");
        }
    }

    private async Task ControlerAttributAsync(ContexteEcriture c, IndexEntite index, IndexAttribut ligne, CancellationToken ct)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        if (await modeles.ObtenirAttributEntiteAsync(index.EntiteId, ligne.AttributId, ct) is null)
        {
            throw new RegleMetierException("L'attribut doit appartenir à l'entité de l'index.");
        }

        if (index.IndexAttributs.Any(l => l.Id != ligne.Id && l.AttributId == ligne.AttributId && !l.EstSupprime))
        {
            throw new ConflitException("Cet attribut figure déjà dans l'index.");
        }
    }
}
