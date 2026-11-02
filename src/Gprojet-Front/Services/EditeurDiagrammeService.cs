using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Front.Api;
using Gprojet.Front.Models.Modelisation;

namespace Gprojet.Front.Services;

/// <summary>
/// Logique d'écran de l'éditeur de diagrammes. Le modèle sémantique reste la source de vérité : entités, attributs et héritage passent par
/// les routes du métamodèle, le lien (association + 2 pattes) par la route dédiée du diagramme ; seul le placement est propre à la vue.
/// Chaque écriture renvoie la vue mise à jour à partir des réponses du serveur. Les erreurs d'API (<see cref="ApiException"/>) remontent.
/// </summary>
public sealed class EditeurDiagrammeService(ModelisationApiClient modelisation, DiagrammesApiClient diagrammes, ChargementService chargement)
{
    public async Task<IReadOnlyList<ModeleDto>> ListerModelesAsync(Guid projetId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return [.. (await modelisation.ListerModelesAsync(projetId, ct)).OrderByDescending(m => m.NumeroVersion)];
    }

    public async Task<ModeleDto?> CreerModeleAsync(Guid projetId, FormulaireModele f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await modelisation.CreerModeleAsync(projetId, f.VersDto(), ct);
    }

    public async Task<IReadOnlyList<DiagrammeDto>> ListerDiagrammesAsync(Guid projetId, Guid modeleId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return [.. (await diagrammes.ListerAsync(projetId, modeleId, ct)).Where(d => d.Type is TypeDiagrammeDto.Mcd or TypeDiagrammeDto.Classes)];
    }

    public async Task<DiagrammeDto?> CreerDiagrammeAsync(Guid projetId, Guid modeleId, FormulaireDiagramme f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await diagrammes.CreerAsync(projetId, modeleId, f.VersDto(), ct);
    }

    public async Task<VueDiagramme> ChargerAsync(Guid projetId, Guid modeleId, Guid diagrammeId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        var diagramme = diagrammes.ObtenirAsync(projetId, modeleId, diagrammeId, ct);
        var modules = modelisation.ListerModulesAsync(projetId, modeleId, ct);
        var entites = modelisation.ListerEntitesAsync(projetId, modeleId, ct);
        var associations = modelisation.ListerAssociationsAsync(projetId, modeleId, ct);
        await Task.WhenAll(diagramme, modules, entites, associations);
        var d = await diagramme ?? throw new ApiException(404);
        var placees = d.Elements.Where(e => e.TypeElement == TypeElementDiagrammeDto.Entite).Select(e => e.ElementId)
            .Intersect((await entites).Select(e => e.Id)).ToList();
        var attributs = await Task.WhenAll(placees.Select(async id => (id, await modelisation.ListerAttributsAsync(projetId, modeleId, id, ct))));
        return new VueDiagramme(d, await modules, await entites, await associations, attributs.ToDictionary(x => x.id, x => x.Item2));
    }

    /// <summary>Ne touche que la position de l'élément (la vue garde le jeton de concurrence renvoyé pour le déplacement suivant).</summary>
    public async Task<VueDiagramme> DeplacerAsync(Guid projetId, VueDiagramme vue, DeplacementElement d, CancellationToken ct = default)
    {
        var element = vue.Element(d.ElementId) ?? throw new ApiException(404);
        using var _ = chargement.Demarrer();
        var maj = await diagrammes.DeplacerAsync(projetId, vue.Diagramme.ModeleId, vue.Diagramme.Id, element.Id,
            new PositionElementDto(Math.Round(d.X, 2), Math.Round(d.Y, 2), element.Largeur, element.Hauteur, element.Version), ct) ?? throw new ApiException(404);
        return AvecElement(vue, maj);
    }

    /// <summary>Crée l'association et ses deux pattes en un appel, placée au milieu des deux entités.</summary>
    public async Task<VueDiagramme> CreerLienAsync(Guid projetId, VueDiagramme vue, FormulaireLien f, CancellationToken ct = default)
    {
        var points = vue.EntitesPlacees().Where(x => x.Entite.Id == f.SourceId || x.Entite.Id == f.CibleId).Select(x => x.Element).ToList();
        var (x, y) = points.Count == 0 ? (0m, 0m) : (Math.Round(points.Average(p => p.X), 2), Math.Round(points.Average(p => p.Y), 2));
        using var _ = chargement.Demarrer();
        var lien = await diagrammes.CreerLienAsync(projetId, vue.Diagramme.ModeleId, vue.Diagramme.Id, f.VersDto(x, y), ct) ?? throw new ApiException(404);
        return AvecElement(vue, lien.Element) with { Associations = [.. vue.Associations, lien.Association] };
    }

    /// <summary>Crée l'entité dans le modèle puis la place sur une case libre (deux appels : en cas d'échec du placement, l'entité reste plaçable).</summary>
    public async Task<VueDiagramme> CreerEntiteAsync(Guid projetId, VueDiagramme vue, FormulaireEntiteDiagramme f, CancellationToken ct = default)
    {
        EntiteDto entite;
        using (chargement.Demarrer())
        {
            entite = await modelisation.CreerEntiteAsync(projetId, vue.Diagramme.ModeleId, f.VersDto(), ct) ?? throw new ApiException(404);
        }

        return await PlacerAsync(projetId, vue with { Entites = [.. vue.Entites, entite] }, entite.Id, ct);
    }

    public async Task<VueDiagramme> PlacerAsync(Guid projetId, VueDiagramme vue, Guid entiteId, CancellationToken ct = default)
    {
        var n = vue.Diagramme.Elements.Count;
        using var _ = chargement.Demarrer();
        var element = await diagrammes.AjouterElementAsync(projetId, vue.Diagramme.ModeleId, vue.Diagramme.Id,
            new SaisieElementDiagrammeDto(TypeElementDiagrammeDto.Entite, entiteId, 140 + n % 4 * 260, 100 + n / 4 * 200), ct) ?? throw new ApiException(404);
        var attributs = await modelisation.ListerAttributsAsync(projetId, vue.Diagramme.ModeleId, entiteId, ct);
        return AvecElement(vue, element) with { Attributs = new Dictionary<Guid, IReadOnlyList<AttributDto>>(vue.Attributs) { [entiteId] = attributs } };
    }

    public async Task<VueDiagramme> RetirerAsync(Guid projetId, VueDiagramme vue, Guid elementId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await diagrammes.RetirerElementAsync(projetId, vue.Diagramme.ModeleId, vue.Diagramme.Id, elementId, ct);
        return vue with { Diagramme = vue.Diagramme with { Elements = [.. vue.Diagramme.Elements.Where(e => e.Id != elementId)] } };
    }

    public async Task<VueDiagramme> AjouterAttributAsync(Guid projetId, VueDiagramme vue, FormulaireAttributDiagramme f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        var attribut = await modelisation.CreerAttributAsync(projetId, vue.Diagramme.ModeleId, f.EntiteId, f.VersDto(), ct) ?? throw new ApiException(404);
        var existants = vue.Attributs.GetValueOrDefault(f.EntiteId) ?? [];
        return vue with { Attributs = new Dictionary<Guid, IReadOnlyList<AttributDto>>(vue.Attributs) { [f.EntiteId] = [.. existants, attribut] } };
    }

    public async Task<VueDiagramme> DefinirParentAsync(Guid projetId, VueDiagramme vue, FormulaireHeritage f, CancellationToken ct = default)
    {
        var entite = vue.Entite(f.EntiteId) ?? throw new ApiException(404);
        using var _ = chargement.Demarrer();
        var maj = await modelisation.ModifierEntiteAsync(projetId, vue.Diagramme.ModeleId, entite.Id, FormulaireHeritage.VersDto(entite, f.ParentId), ct) ?? throw new ApiException(404);
        return vue with { Entites = [.. vue.Entites.Select(e => e.Id == maj.Id ? maj : e)] };
    }

    private static VueDiagramme AvecElement(VueDiagramme vue, ElementDiagrammeDto element) =>
        vue with { Diagramme = vue.Diagramme with { Elements = [.. vue.Diagramme.Elements.Where(e => e.Id != element.Id), element] } };
}
