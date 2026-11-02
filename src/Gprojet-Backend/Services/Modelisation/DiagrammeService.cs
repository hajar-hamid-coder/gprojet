using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Modelisation;

public sealed class DiagrammeService(IDiagrammeRepository diagrammes, IModeleRepository modeles, ISuiviProjetService suivi) : IDiagrammeService
{
    public async Task CreerAsync(ContexteEcriture c, Diagramme saisie, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureVueAsync(c, ct);
        saisie.ModeleId = c.ModeleRequis.Id;
        diagrammes.Ajouter(saisie);
    }

    public Task ModifierAsync(ContexteEcriture c, CancellationToken ct = default) => suivi.ExigerEcritureVueAsync(c, ct);

    public async Task SupprimerAsync(ContexteEcriture c, Diagramme diagramme, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureVueAsync(c, ct);
        foreach (var element in diagramme.ElementDiagrammes.ToList())
        {
            diagrammes.Supprimer(element);
        }

        diagrammes.Supprimer(diagramme);
    }

    public async Task AjouterElementAsync(ContexteEcriture c, Diagramme diagramme, ElementDiagramme saisie, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureVueAsync(c, ct);
        var modeleId = c.ModeleRequis.Id;
        var duModele = saisie.TypeElement switch
        {
            TypeElementDiagramme.Entite => await modeles.ObtenirEntiteAsync(modeleId, saisie.ElementId, ct) is not null,
            TypeElementDiagramme.Association => await modeles.ObtenirAssociationAsync(modeleId, saisie.ElementId, ct) is not null,
            TypeElementDiagramme.Enumeration => await modeles.ObtenirEnumerationAsync(modeleId, saisie.ElementId, ct) is not null,
            _ => throw new RegleMetierException("Seules les entités, associations et énumérations se placent sur un diagramme MCD ou de classes."),
        };
        if (!duModele)
        {
            throw new RegleMetierException("L'élément n'appartient pas à ce modèle.");
        }

        Placer(diagramme, saisie);
    }

    public async Task PlacerAssociationAsync(ContexteEcriture c, Diagramme diagramme, Association association, ElementDiagramme saisie, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureVueAsync(c, ct);
        if (association.ModeleId != c.ModeleRequis.Id)
        {
            throw new RegleMetierException("L'élément n'appartient pas à ce modèle.");
        }

        saisie.TypeElement = TypeElementDiagramme.Association;
        saisie.ElementId = association.Id;
        Placer(diagramme, saisie);
    }

    public Task DeplacerElementAsync(ContexteEcriture c, CancellationToken ct = default) => suivi.ExigerEcritureVueAsync(c, ct);

    public async Task RetirerElementAsync(ContexteEcriture c, ElementDiagramme element, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureVueAsync(c, ct);
        diagrammes.Supprimer(element);
    }

    private void Placer(Diagramme diagramme, ElementDiagramme saisie)
    {
        if (diagramme.ElementDiagrammes.Any(e => e.TypeElement == saisie.TypeElement && e.ElementId == saisie.ElementId && !e.EstSupprime))
        {
            throw new ConflitException("Cet élément figure déjà sur le diagramme.");
        }

        saisie.DiagrammeId = diagramme.Id;
        diagrammes.Ajouter(saisie);
    }
}
