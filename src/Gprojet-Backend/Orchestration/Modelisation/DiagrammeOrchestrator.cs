using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Mapping.Modelisation;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Modelisation;

namespace Gprojet.Backend.Orchestration.Modelisation;

/// <summary>Cas d'usage des diagrammes (éditeur MCD / classes, diagrammes documentaires) : diagrammes, placement des éléments et liens (association + pattes).</summary>
public sealed class DiagrammeOrchestrator(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IDiagrammeRepository diagrammes,
    IDiagrammeService service,
    IAssociationService associations,
    IValidator<SaisieDiagrammeDto> validateurDiagramme,
    IValidator<SaisieElementDiagrammeDto> validateurElement,
    IValidator<PositionElementDto> validateurPosition,
    IValidator<SaisieLienDiagrammeDto> validateurLien)
    : OrchestrateurModelisation(modeles, projets, perimetre, utilisateur, horloge, unite)
{
    public async Task<IReadOnlyList<DiagrammeDto>> ListerAsync(Guid projetId, Guid modeleId, CancellationToken ct = default)
    {
        await LireModeleAsync(projetId, modeleId, ct);
        return [.. (await diagrammes.ListerAsync(modeleId, ct)).Select(ModelisationMapper.VersDto)];
    }

    public async Task<DiagrammeDto> ObtenirAsync(Guid projetId, Guid modeleId, Guid diagrammeId, CancellationToken ct = default)
    {
        await LireModeleAsync(projetId, modeleId, ct);
        return ModelisationMapper.VersDto(await DiagrammeAsync(modeleId, diagrammeId, ct));
    }

    public async Task<DiagrammeDto> CreerAsync(Guid projetId, Guid modeleId, SaisieDiagrammeDto dto, CancellationToken ct = default)
    {
        await validateurDiagramme.ValidateAndThrowAsync(dto, ct);
        var diagramme = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var neuf = new Diagramme();
            SaisieModelisationMapper.Appliquer(dto, neuf);
            await service.CreerAsync(c, neuf, t);
            return neuf;
        }, ct);
        return ModelisationMapper.VersDto(diagramme);
    }

    public async Task<DiagrammeDto> ModifierAsync(Guid projetId, Guid modeleId, Guid diagrammeId, SaisieDiagrammeDto dto, CancellationToken ct = default)
    {
        await validateurDiagramme.ValidateAndThrowAsync(dto, ct);
        var diagramme = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var existant = await DiagrammeAsync(modeleId, diagrammeId, t);
            var ancienType = existant.Type;
            diagrammes.AppliquerVersionAttendue(existant, dto.Version);
            SaisieModelisationMapper.Appliquer(dto, existant);
            await service.ModifierAsync(c, existant, ancienType, t);
            return existant;
        }, ct);
        return ModelisationMapper.VersDto(diagramme);
    }

    public Task SupprimerAsync(Guid projetId, Guid modeleId, Guid diagrammeId, CancellationToken ct = default) =>
        EcrireAsync(projetId, modeleId, async (c, t) => await service.SupprimerAsync(c, await DiagrammeAsync(modeleId, diagrammeId, t), t), ct);

    public async Task<ElementDiagrammeDto> AjouterElementAsync(Guid projetId, Guid modeleId, Guid diagrammeId, SaisieElementDiagrammeDto dto, CancellationToken ct = default)
    {
        await validateurElement.ValidateAndThrowAsync(dto, ct);
        var element = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var diagramme = await DiagrammeAsync(modeleId, diagrammeId, t);
            var neuf = new ElementDiagramme();
            SaisieModelisationMapper.Appliquer(dto, neuf);
            await service.AjouterElementAsync(c, diagramme, neuf, t);
            return neuf;
        }, ct);
        return ModelisationMapper.VersDto(element);
    }

    /// <summary>Ne modifie que la ligne <c>element_diagramme</c> (position, taille) : l'élément sémantique n'est ni chargé ni touché.</summary>
    public async Task<ElementDiagrammeDto> DeplacerElementAsync(Guid projetId, Guid modeleId, Guid diagrammeId, Guid elementId, PositionElementDto dto, CancellationToken ct = default)
    {
        await validateurPosition.ValidateAndThrowAsync(dto, ct);
        var element = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var existant = ElementDe(await DiagrammeAsync(modeleId, diagrammeId, t), elementId);
            diagrammes.AppliquerVersionAttendue(existant, dto.Version);
            SaisieModelisationMapper.Appliquer(dto, existant);
            await service.DeplacerElementAsync(c, t);
            return existant;
        }, ct);
        return ModelisationMapper.VersDto(element);
    }

    public Task RetirerElementAsync(Guid projetId, Guid modeleId, Guid diagrammeId, Guid elementId, CancellationToken ct = default) =>
        EcrireAsync(projetId, modeleId, async (c, t) =>
            await service.RetirerElementAsync(c, ElementDe(await DiagrammeAsync(modeleId, diagrammeId, t), elementId), t), ct);

    /// <summary>Lien tracé entre deux entités : association, pattes source et cible, puis placement, dans une seule transaction.</summary>
    public async Task<LienDiagrammeDto> CreerLienAsync(Guid projetId, Guid modeleId, Guid diagrammeId, SaisieLienDiagrammeDto dto, CancellationToken ct = default)
    {
        await validateurLien.ValidateAndThrowAsync(dto, ct);
        var (association, element) = await EcrireRetourAsync(projetId, modeleId, async (c, t) =>
        {
            var diagramme = await DiagrammeAsync(modeleId, diagrammeId, t);
            var neuve = new Association();
            SaisieModelisationMapper.Appliquer(dto.Association, neuve);
            await associations.CreerAsync(c, neuve, t);
            foreach (var saisie in new[] { dto.Source, dto.Cible })
            {
                var patte = new Patte();
                SaisieModelisationMapper.Appliquer(saisie, patte);
                // Le suivi d'EF rattache la patte à neuve.Pattes : le contrôle R7 de la seconde patte voit la première.
                await associations.AjouterPatteAsync(c, neuve, patte, t);
            }

            var placement = new ElementDiagramme { X = dto.X, Y = dto.Y };
            await service.PlacerAssociationAsync(c, diagramme, neuve, placement, t);
            return (neuve, placement);
        }, ct);
        return new LienDiagrammeDto(ModelisationMapper.VersDto(association), ModelisationMapper.VersDto(element));
    }

    private async Task<Diagramme> DiagrammeAsync(Guid modeleId, Guid diagrammeId, CancellationToken ct) =>
        Trouve(await diagrammes.ObtenirAsync(modeleId, diagrammeId, ct), "Diagramme");

    private static ElementDiagramme ElementDe(Diagramme diagramme, Guid elementId) =>
        Trouve(diagramme.ElementDiagrammes.FirstOrDefault(e => e.Id == elementId), "Élément");
}
