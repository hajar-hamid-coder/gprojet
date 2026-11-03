using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Modelisation;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Modelisation;

public sealed class DiagrammeService(IDiagrammeRepository diagrammes, IModeleRepository modeles, ITicketRepository tickets, ISuiviProjetService suivi) : IDiagrammeService
{
    public async Task CreerAsync(ContexteEcriture c, Diagramme saisie, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureVueAsync(c, ct);
        await ControlerLiensAsync(c, saisie, ct);
        saisie.ModeleId = c.ModeleRequis.Id;
        diagrammes.Ajouter(saisie);
    }

    public async Task ModifierAsync(ContexteEcriture c, Diagramme diagramme, TypeDiagramme ancienType, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureVueAsync(c, ct);
        if (EstDocumentaire(ancienType) != EstDocumentaire(diagramme.Type))
        {
            throw new RegleMetierException("Le type d'un diagramme ne peut pas passer de MCD / classes à documentaire (ni l'inverse).");
        }

        await ControlerLiensAsync(c, diagramme, ct);
    }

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

    private static bool EstDocumentaire(TypeDiagramme type) => type is not (TypeDiagramme.Mcd or TypeDiagramme.Classes);

    /// <summary>Les cibles doivent être des tickets du projet du modèle ; autre projet ou absent : même message (pas d'existence révélée).</summary>
    private async Task ControlerLiensAsync(ContexteEcriture c, Diagramme diagramme, CancellationToken ct)
    {
        foreach (var lien in ContenuDiagramme.Lire(diagramme.Contenu).Liens)
        {
            if (lien.Type == TypeCibleLienDiagramme.Exigence)
            {
                throw new RegleMetierException("Les exigences ne sont pas encore disponibles : seuls les tickets se lient.");
            }

            if (await tickets.ObtenirAsync(c.Projet.Id, lien.Id, ct) is null)
            {
                throw new RegleMetierException("Ticket introuvable dans ce projet.");
            }
        }
    }

    private void Placer(Diagramme diagramme, ElementDiagramme saisie)
    {
        if (EstDocumentaire(diagramme.Type))
        {
            throw new RegleMetierException("Seuls les diagrammes MCD et de classes placent des éléments du modèle.");
        }

        if (diagramme.ElementDiagrammes.Any(e => e.TypeElement == saisie.TypeElement && e.ElementId == saisie.ElementId && !e.EstSupprime))
        {
            throw new ConflitException("Cet élément figure déjà sur le diagramme.");
        }

        saisie.DiagrammeId = diagramme.Id;
        diagrammes.Ajouter(saisie);
    }
}
