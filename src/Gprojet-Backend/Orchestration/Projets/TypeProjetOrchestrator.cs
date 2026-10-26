using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Mapping.Projets;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Orchestration.Projets;

/// <summary>
/// Types de projet et modèles de phases : lecture pour tout authentifié, écriture réservée par le contrôleur
/// (politique Administration). Une transaction par méthode d'écriture.
/// </summary>
public sealed class TypeProjetOrchestrator(
    ITypeProjetRepository types,
    ITypeProjetService service,
    IUnitOfWork unite,
    IValidator<CreerTypeProjetDto> validateurCreer,
    IValidator<ModifierTypeProjetDto> validateurModifier,
    IValidator<DefinirModelePhaseDto> validateurModele,
    IValidator<ReordonnerModelesPhasesDto> validateurOrdre)
{
    /// <summary>Décalage temporaire des ordres : l'index unique (type, ordre) n'est pas différable.</summary>
    private const short Decalage = 10000;

    public async Task<IReadOnlyList<TypeProjetDto>> ListerAsync(CancellationToken ct = default) =>
        [.. (await types.ListerAsync(ct)).Select(TypeProjetMapper.VersDto)];

    public async Task<TypeProjetDto> ObtenirAsync(Guid id, CancellationToken ct = default) =>
        TypeProjetMapper.VersDto(await ChargerAsync(id, ct));

    public async Task<TypeProjetDto> CreerAsync(CreerTypeProjetDto dto, CancellationToken ct = default)
    {
        await validateurCreer.ValidateAndThrowAsync(dto, ct);
        TypeProjet? cree = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            cree = await service.CreerAsync(dto.Code, dto.Libelle, dto.Description, c);
            await unite.CommitAsync(c);
        }, ct);
        return TypeProjetMapper.VersDto(cree!);
    }

    public async Task<TypeProjetDto> ModifierAsync(Guid id, ModifierTypeProjetDto dto, CancellationToken ct = default)
    {
        await validateurModifier.ValidateAndThrowAsync(dto, ct);
        var type = await ChargerAsync(id, ct);
        types.AppliquerVersionAttendue(type, dto.Version);
        type.Libelle = dto.Libelle;
        type.Description = dto.Description;
        type.Actif = dto.Actif;
        await unite.CommitAsync(ct);
        return TypeProjetMapper.VersDto(type);
    }

    public async Task SupprimerAsync(Guid id, CancellationToken ct = default)
    {
        var type = await ChargerAsync(id, ct);
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            await service.SupprimerAsync(type, c);
            await unite.CommitAsync(c);
        }, ct);
    }

    public async Task<IReadOnlyList<ModelePhaseDto>> ListerModelesAsync(Guid typeId, CancellationToken ct = default)
    {
        await ChargerAsync(typeId, ct);
        return [.. (await types.ListerModelesAsync(typeId, ct)).Select(TypeProjetMapper.VersDto)];
    }

    public async Task<ModelePhaseDto> AjouterModeleAsync(Guid typeId, DefinirModelePhaseDto dto, CancellationToken ct = default)
    {
        await validateurModele.ValidateAndThrowAsync(dto, ct);
        var type = await ChargerAsync(typeId, ct);
        var modele = Renseigner(new ModelePhase(), dto);
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            await service.AjouterModeleAsync(type, modele, c);
            await unite.CommitAsync(c);
        }, ct);
        return TypeProjetMapper.VersDto(modele);
    }

    public async Task<ModelePhaseDto> ModifierModeleAsync(Guid typeId, Guid modeleId, DefinirModelePhaseDto dto, CancellationToken ct = default)
    {
        await validateurModele.ValidateAndThrowAsync(dto, ct);
        var modele = await ChargerModeleAsync(typeId, modeleId, ct);
        types.AppliquerVersionAttendue(modele, dto.Version);
        Renseigner(modele, dto);
        await unite.CommitAsync(ct);
        return TypeProjetMapper.VersDto(modele);
    }

    public async Task SupprimerModeleAsync(Guid typeId, Guid modeleId, CancellationToken ct = default)
    {
        var modele = await ChargerModeleAsync(typeId, modeleId, ct);
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            var restants = await service.SupprimerModeleAsync(modele, c);
            await unite.CommitAsync(c);
            await RenumeroterAsync(restants, c);
        }, ct);
    }

    public async Task<IReadOnlyList<ModelePhaseDto>> ReordonnerAsync(Guid typeId, ReordonnerModelesPhasesDto dto, CancellationToken ct = default)
    {
        await validateurOrdre.ValidateAndThrowAsync(dto, ct);
        await ChargerAsync(typeId, ct);
        IReadOnlyList<ModelePhase> ordonnes = [];
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            ordonnes = await service.OrdonnerAsync(typeId, dto.Ids, c);
            await RenumeroterAsync(ordonnes, c);
        }, ct);
        return [.. ordonnes.Select(TypeProjetMapper.VersDto)];
    }

    /// <summary>Réattribue 1..n en deux temps (décalage puis valeur finale) pour ne jamais violer l'index unique en cours d'écriture.</summary>
    private async Task RenumeroterAsync(IReadOnlyList<ModelePhase> ordonnes, CancellationToken ct)
    {
        var cibles = ordonnes.Select((m, i) => (Modele: m, Ordre: (short)(i + 1))).Where(x => x.Modele.Ordre != x.Ordre).ToList();
        if (cibles.Count == 0)
        {
            return;
        }

        foreach (var (modele, _) in cibles)
        {
            modele.Ordre += Decalage;
        }

        await unite.CommitAsync(ct);
        foreach (var (modele, ordre) in cibles)
        {
            modele.Ordre = ordre;
        }

        await unite.CommitAsync(ct);
    }

    private static ModelePhase Renseigner(ModelePhase modele, DefinirModelePhaseDto dto)
    {
        modele.Nom = dto.Nom;
        modele.Objectif = dto.Objectif;
        modele.CriteresEntree = dto.CriteresEntree;
        modele.CriteresSortie = dto.CriteresSortie;
        modele.ModeEnchainement = TypeProjetMapper.VersEntite(dto.ModeEnchainement);
        modele.PctMinChevauchement = dto.PctMinChevauchement;
        return modele;
    }

    private async Task<TypeProjet> ChargerAsync(Guid id, CancellationToken ct) =>
        await types.GetByIdAsync(id, ct) ?? throw new IntrouvableException("Type de projet introuvable.");

    private async Task<ModelePhase> ChargerModeleAsync(Guid typeId, Guid modeleId, CancellationToken ct) =>
        await types.GetModeleAsync(typeId, modeleId, ct) ?? throw new IntrouvableException("Modèle de phase introuvable.");
}
