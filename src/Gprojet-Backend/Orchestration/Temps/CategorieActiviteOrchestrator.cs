using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Entities.Temps;
using Gprojet.Backend.Mapping.Temps;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Temps;
using Gprojet.Backend.Services.Temps;

namespace Gprojet.Backend.Orchestration.Temps;

/// <summary>
/// Catégories d'activité : lecture pour la saisie (actives) ou l'administration (toutes), écriture réservée par le contrôleur
/// (politique Administration). Une désactivation ne supprime jamais la ligne : les saisies historiques la gardent.
/// </summary>
public sealed class CategorieActiviteOrchestrator(
    ICategorieActiviteRepository categories,
    ICategorieActiviteService service,
    IUnitOfWork unite,
    IValidator<CreerCategorieActiviteDto> validateurCreer,
    IValidator<ModifierCategorieActiviteDto> validateurModifier)
{
    public async Task<IReadOnlyList<CategorieActiviteDto>> ListerPourSaisieAsync(CancellationToken ct = default) =>
        [.. (await categories.ListerAsync(seulementActives: true, ct)).Select(CategorieActiviteMapper.VersDto)];

    public async Task<IReadOnlyList<CategorieActiviteDto>> ListerToutesAsync(CancellationToken ct = default) =>
        [.. (await categories.ListerAsync(seulementActives: false, ct)).Select(CategorieActiviteMapper.VersDto)];

    public async Task<CategorieActiviteDto> CreerAsync(CreerCategorieActiviteDto dto, CancellationToken ct = default)
    {
        await validateurCreer.ValidateAndThrowAsync(dto, ct);
        CategorieActivite? cree = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            cree = await service.CreerAsync(dto.Code, dto.Libelle, dto.EstProjet, c);
            await unite.CommitAsync(c);
        }, ct);
        return CategorieActiviteMapper.VersDto(cree!);
    }

    public async Task<CategorieActiviteDto> ModifierAsync(Guid id, ModifierCategorieActiviteDto dto, CancellationToken ct = default)
    {
        await validateurModifier.ValidateAndThrowAsync(dto, ct);
        var categorie = await categories.GetByIdAsync(id, ct) ?? throw new IntrouvableException("Catégorie d'activité introuvable.");
        categories.AppliquerVersionAttendue(categorie, dto.Version);
        categorie.Libelle = dto.Libelle;
        categorie.Actif = dto.Actif;
        await unite.CommitAsync(ct);
        return CategorieActiviteMapper.VersDto(categorie);
    }
}
