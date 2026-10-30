using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Modelisation;

public sealed class AssociationService(IModeleRepository modeles, ISuiviProjetService suivi) : IAssociationService
{
    public async Task CreerAsync(ContexteEcriture c, Association saisie, CancellationToken ct = default)
    {
        await ControlerAsync(c, saisie, null, ct);
        saisie.ModeleId = c.ModeleRequis.Id;
        modeles.Ajouter(saisie);
    }

    public Task ModifierAsync(ContexteEcriture c, Association association, CancellationToken ct = default) => ControlerAsync(c, association, association.Id, ct);

    public async Task SupprimerAsync(ContexteEcriture c, Association association, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        foreach (var patte in association.Pattes.ToList())
        {
            modeles.Supprimer(patte);
        }

        foreach (var attribut in association.Attributs.ToList())
        {
            modeles.Supprimer(attribut);
        }

        modeles.Supprimer(association);
    }

    public async Task AjouterPatteAsync(ContexteEcriture c, Association association, Patte saisie, CancellationToken ct = default)
    {
        await ControlerPatteAsync(c, association, saisie, ct);
        saisie.AssociationId = association.Id;
        modeles.Ajouter(saisie);
    }

    public Task ModifierPatteAsync(ContexteEcriture c, Association association, Patte patte, CancellationToken ct = default) =>
        ControlerPatteAsync(c, association, patte, ct);

    public async Task SupprimerPatteAsync(ContexteEcriture c, Patte patte, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        modeles.Supprimer(patte);
    }

    private async Task ControlerAsync(ContexteEcriture c, Association a, Guid? exclureId, CancellationToken ct)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        RegleNommage.ExigerNomTechnique(a.NomTechnique, "Le nom technique");
        if (await modeles.AssociationNomExisteAsync(c.ModeleRequis.Id, a.NomTechnique, exclureId, ct))
        {
            throw new ConflitException("Une association de ce modèle porte déjà ce nom technique.");
        }
    }

    private async Task ControlerPatteAsync(ContexteEcriture c, Association association, Patte patte, CancellationToken ct)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        if (patte.CardMin is not (0 or 1))
        {
            throw new RegleMetierException("La cardinalité minimale vaut 0 ou 1.");
        }

        if (patte.Role is not null)
        {
            RegleNommage.ExigerNomTechnique(patte.Role, "Le rôle");
        }

        _ = await modeles.ObtenirEntiteAsync(c.ModeleRequis.Id, patte.EntiteId, ct) ?? throw new RegleMetierException("L'entité n'appartient pas à ce modèle.");
        ExigerRolesSiReflexive(association.Pattes.Where(p => p.Id != patte.Id && !p.EstSupprime).Append(patte).ToList());
    }

    /// <summary>R7 : si une entité figure sur plusieurs pattes, chaque patte porte un rôle et deux pattes d'une même entité n'ont pas le même rôle.</summary>
    private static void ExigerRolesSiReflexive(List<Patte> pattes)
    {
        if (pattes.GroupBy(p => p.EntiteId).All(g => g.Count() == 1))
        {
            return;
        }

        if (pattes.Any(p => string.IsNullOrWhiteSpace(p.Role)))
        {
            throw new RegleMetierException("Association réflexive : chaque patte doit porter un rôle.");
        }

        if (pattes.GroupBy(p => (p.EntiteId, p.Role)).Any(g => g.Count() > 1))
        {
            throw new RegleMetierException("Association réflexive : les rôles d'une même entité doivent être distincts.");
        }
    }
}
