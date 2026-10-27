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
/// Cas d'usage des jalons et du registre RAID (H-078). Projet hors périmètre de lecture ou élément absent = 404 ;
/// droit d'écriture et règles métier contrôlés par <see cref="ISuiviProjetService"/> (403 / 422).
/// </summary>
public sealed class SuiviProjetOrchestrator(
    IProjetRepository projets,
    ISuiviProjetService service,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IValidator<SaisieJalonDto> validateurJalon,
    IValidator<SaisieRaidDto> validateurRaid)
{
    public async Task<IReadOnlyList<JalonDto>> ListerJalonsAsync(Guid projetId, CancellationToken ct = default)
    {
        await ExigerVisibleAsync(projetId, ct);
        var jour = horloge.Aujourdhui;
        return [.. (await projets.ListerJalonsAsync(projetId, ct)).Select(j => VersDto(j, jour))];
    }

    public async Task<JalonDto> CreerJalonAsync(Guid projetId, SaisieJalonDto dto, CancellationToken ct = default)
    {
        await validateurJalon.ValidateAndThrowAsync(dto, ct);
        var jalon = Saisir(dto);
        await EcrireAsync(projetId, (projet, c) => service.CreerJalonAsync(projet, jalon, utilisateur.Id, horloge.Aujourdhui, c), ct);
        return ProjetMapper.VersDto(jalon);
    }

    public async Task<JalonDto> ModifierJalonAsync(Guid projetId, Guid jalonId, SaisieJalonDto dto, CancellationToken ct = default)
    {
        await validateurJalon.ValidateAndThrowAsync(dto, ct);
        Jalon? existant = null;
        await EcrireAsync(projetId, async (projet, c) =>
        {
            existant = await projets.ObtenirJalonAsync(projetId, jalonId, c) ?? throw new IntrouvableException("Jalon introuvable.");
            await service.ModifierJalonAsync(projet, existant, Saisir(dto), utilisateur.Id, horloge.Aujourdhui, c);
        }, ct);
        return ProjetMapper.VersDto(existant!);
    }

    public Task SupprimerJalonAsync(Guid projetId, Guid jalonId, CancellationToken ct = default) =>
        EcrireAsync(projetId, async (projet, c) =>
            await service.SupprimerJalonAsync(projet,
                await projets.ObtenirJalonAsync(projetId, jalonId, c) ?? throw new IntrouvableException("Jalon introuvable."),
                utilisateur.Id, horloge.Aujourdhui, c), ct);

    public async Task<IReadOnlyList<ElementRaidDto>> ListerRaidAsync(Guid projetId, TypeDeRaid? type, StatutDeRaid? statut, CancellationToken ct = default)
    {
        await ExigerVisibleAsync(projetId, ct);
        var elements = await projets.ListerRaidAsync(projetId,
            type is { } t ? ProjetMapper.VersEntite(t) : null, statut is { } s ? ProjetMapper.VersEntite(s) : null, ct);
        return [.. elements.Select(e => ProjetMapper.VersDto(e) with { ResponsableLibelle = e.Responsable is { } r ? $"{r.Prenom} {r.Nom}" : null })];
    }

    public async Task<ElementRaidDto> CreerRaidAsync(Guid projetId, SaisieRaidDto dto, CancellationToken ct = default)
    {
        await validateurRaid.ValidateAndThrowAsync(dto, ct);
        var element = Saisir(dto);
        await EcrireAsync(projetId, (projet, c) => service.CreerRaidAsync(projet, element, utilisateur.Id, horloge.Aujourdhui, c), ct);
        return ProjetMapper.VersDto(element);
    }

    public async Task<ElementRaidDto> ModifierRaidAsync(Guid projetId, Guid elementId, SaisieRaidDto dto, CancellationToken ct = default)
    {
        await validateurRaid.ValidateAndThrowAsync(dto, ct);
        ElementRaid? existant = null;
        await EcrireAsync(projetId, async (projet, c) =>
        {
            existant = await projets.ObtenirRaidAsync(projetId, elementId, c) ?? throw new IntrouvableException("Élément RAID introuvable.");
            await service.ModifierRaidAsync(projet, existant, Saisir(dto), utilisateur.Id, horloge.Aujourdhui, c);
        }, ct);
        return ProjetMapper.VersDto(existant!);
    }

    public Task SupprimerRaidAsync(Guid projetId, Guid elementId, CancellationToken ct = default) =>
        EcrireAsync(projetId, async (projet, c) =>
            await service.SupprimerRaidAsync(projet,
                await projets.ObtenirRaidAsync(projetId, elementId, c) ?? throw new IntrouvableException("Élément RAID introuvable."),
                utilisateur.Id, horloge.Aujourdhui, c), ct);

    private async Task EcrireAsync(Guid projetId, Func<Projet, CancellationToken, Task> operation, CancellationToken ct)
    {
        var visibles = await perimetre.ObtenirAsync(ct);
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            var projet = await projets.ObtenirPourSuiviAsync(projetId, visibles, c) ?? throw Introuvable();
            await operation(projet, c);
            await unite.CommitAsync(c);
        }, ct);
    }

    private async Task ExigerVisibleAsync(Guid projetId, CancellationToken ct)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw Introuvable();
        }
    }

    /// <summary>Jalon lu : le statut renvoyé est celui calculé à aujourd'hui, même sans réécriture.</summary>
    private JalonDto VersDto(Jalon jalon, DateOnly jour)
    {
        jalon.Statut = service.StatutCalcule(jalon, jour); // entité lue sans suivi : sans effet en base
        return ProjetMapper.VersDto(jalon);
    }

    private static Jalon Saisir(SaisieJalonDto dto) => new()
    {
        Libelle = dto.Libelle.Trim(),
        DatePrevue = dto.DatePrevue,
        DateReelle = dto.DateReelle,
        PhaseId = dto.PhaseId,
        Statut = dto.Annule ? StatutJalon.Annule : StatutJalon.AVenir,
    };

    private static ElementRaid Saisir(SaisieRaidDto dto) => new()
    {
        Type = ProjetMapper.VersEntite(dto.Type),
        Titre = dto.Titre.Trim(),
        Description = dto.Description,
        Probabilite = dto.Probabilite,
        Impact = dto.Impact,
        Statut = ProjetMapper.VersEntite(dto.Statut),
        PlanAction = dto.PlanAction,
        Echeance = dto.Echeance,
        ResponsableId = dto.ResponsableId,
    };

    private static IntrouvableException Introuvable() => new("Projet introuvable.");
}
