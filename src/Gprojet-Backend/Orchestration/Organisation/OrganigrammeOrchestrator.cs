using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Mapping.Organisation;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Services.Organisation;

namespace Gprojet.Backend.Orchestration.Organisation;

/// <summary>
/// Cas d'usage de l'organigramme. Lecture : limitée au périmètre de l'utilisateur (hors périmètre = 404).
/// Écriture : l'entité cible (et le nouveau parent) doivent être dans le périmètre (sinon 403) ; la politique
/// « Administration » est exigée par le contrôleur. Une transaction par méthode d'écriture.
/// </summary>
public sealed class OrganigrammeOrchestrator(
    IEntiteOrganisationnelleRepository entites,
    IOrganigrammeService organigramme,
    IPerimetreCourant perimetres,
    IUnitOfWork unite,
    IValidator<CreerEntiteDto> validateurCreer,
    IValidator<ModifierEntiteDto> validateurModifier,
    IValidator<DeplacerEntiteDto> validateurDeplacer,
    IValidator<NommerResponsableDto> validateurNommer)
{
    public async Task<IReadOnlyList<EntiteOrganisationnelleDto>> ListerAsync(CancellationToken ct = default) =>
        [.. (await entites.ListerResumesAsync(await perimetres.ObtenirAsync(ct), ct)).Select(Vers)];

    public async Task<EntiteOrganisationnelleDto> ObtenirAsync(Guid id, CancellationToken ct = default)
    {
        var resume = await entites.ObtenirResumeAsync(id, ct);
        var perimetre = await perimetres.ObtenirAsync(ct);
        if (resume is null || !perimetre.Contient(resume.Entite.Chemin))
        {
            throw Introuvable();
        }

        return Vers(resume);
    }

    public async Task<EntiteOrganisationnelleDto> CreerAsync(CreerEntiteDto dto, CancellationToken ct = default)
    {
        await validateurCreer.ValidateAndThrowAsync(dto, ct);
        var perimetre = await perimetres.ObtenirAsync(ct);
        // shortcut: pas de création de direction par l'API (aucun périmètre ne contient une racine neuve) ; à rouvrir si un rôle super-administrateur apparaît.
        var parent = dto.ParentId is { } p
            ? await ChargerModifiableAsync(p, perimetre, ct)
            : throw new AccesRefuseException("La création d'une direction n'est pas permise.");

        VerifierNiveauParent(dto.Niveau, parent);
        EntiteOrganisationnelle? cree = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            cree = await organigramme.CreerAsync(dto.Code, dto.Libelle, dto.Sigle, EntiteOrganisationnelleMapper.VersEntite(dto.Niveau), parent, c);
            await unite.CommitAsync(c);
        }, ct);
        return await RelireAsync(cree!.Id, ct);
    }

    public async Task<EntiteOrganisationnelleDto> ModifierAsync(Guid id, ModifierEntiteDto dto, CancellationToken ct = default)
    {
        await validateurModifier.ValidateAndThrowAsync(dto, ct);
        var entite = await ChargerModifiableAsync(id, await perimetres.ObtenirAsync(ct), ct);
        entites.AppliquerVersionAttendue(entite, dto.Version);

        await unite.ExecuterDansTransactionAsync(async c =>
        {
            organigramme.Modifier(entite, dto.Libelle, dto.Sigle);
            await unite.CommitAsync(c);
        }, ct);
        return await RelireAsync(entite.Id, ct);
    }

    public async Task<EntiteOrganisationnelleDto> DeplacerAsync(Guid id, DeplacerEntiteDto dto, CancellationToken ct = default)
    {
        await validateurDeplacer.ValidateAndThrowAsync(dto, ct);
        var perimetre = await perimetres.ObtenirAsync(ct);
        var entite = await ChargerModifiableAsync(id, perimetre, ct);
        var parent = await ChargerModifiableAsync(dto.NouveauParentId, perimetre, ct);
        VerifierNiveauParent(EntiteOrganisationnelleMapper.VersContrat(entite.Niveau), parent);
        entites.AppliquerVersionAttendue(entite, dto.Version);

        await unite.ExecuterDansTransactionAsync(async c =>
        {
            await organigramme.DeplacerAsync(entite, parent, c);
            await unite.CommitAsync(c);
        }, ct);
        return await RelireAsync(entite.Id, ct);
    }

    public async Task<EntiteOrganisationnelleDto> NommerResponsableAsync(Guid id, NommerResponsableDto dto, CancellationToken ct = default)
    {
        await validateurNommer.ValidateAndThrowAsync(dto, ct);
        var entite = await ChargerModifiableAsync(id, await perimetres.ObtenirAsync(ct), ct);
        entites.AppliquerVersionAttendue(entite, dto.Version);

        await unite.ExecuterDansTransactionAsync(async c =>
        {
            await organigramme.NommerResponsableAsync(entite, dto.ResponsableId, c);
            await unite.CommitAsync(c);
        }, ct);
        return await RelireAsync(entite.Id, ct);
    }

    public async Task<EntiteOrganisationnelleDto> DesactiverAsync(Guid id, VersionEntiteDto dto, CancellationToken ct = default)
    {
        var entite = await ChargerModifiableAsync(id, await perimetres.ObtenirAsync(ct), ct);
        entites.AppliquerVersionAttendue(entite, dto.Version);

        await unite.ExecuterDansTransactionAsync(async c =>
        {
            await organigramme.DesactiverAsync(entite, c);
            await unite.CommitAsync(c);
        }, ct);
        return await RelireAsync(entite.Id, ct);
    }

    private async Task<EntiteOrganisationnelle> ChargerModifiableAsync(Guid id, Perimetre perimetre, CancellationToken ct)
    {
        var entite = await entites.GetByIdAsync(id, ct) ?? throw Introuvable();
        return perimetre.Contient(entite.Chemin) ? entite : throw new AccesRefuseException("L'entité est hors de votre périmètre.");
    }

    // Règle partagée avec le front ; le service la contrôle aussi sur les entités (défense en profondeur).
    private static void VerifierNiveauParent(NiveauOrganigramme niveau, EntiteOrganisationnelle? parent)
    {
        if (RegleOrganigramme.Verifier(niveau, parent is null ? null : EntiteOrganisationnelleMapper.VersContrat(parent.Niveau)) is { } message)
        {
            throw new RequeteInvalideException(message);
        }
    }

    // Après écriture : nom du responsable, effectif et version (xmin) lus en base.
    private async Task<EntiteOrganisationnelleDto> RelireAsync(Guid id, CancellationToken ct) =>
        Vers(await entites.ObtenirResumeAsync(id, ct) ?? throw Introuvable());

    private static EntiteOrganisationnelleDto Vers(EntiteResume r) => EntiteOrganisationnelleMapper.VersDto(r.Entite, r.ResponsableNom, r.Effectif);

    private static IntrouvableException Introuvable() => new("Entité organisationnelle introuvable.");
}
