using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Mapping.Exigences;
using Gprojet.Backend.Repositories.Exigences;
using Gprojet.Backend.Services.Exigences;

namespace Gprojet.Backend.Orchestration.Exigences;

/// <summary>Cas d'usage des exigences d'un projet (version courante par numéro, anciennes versions en lecture). Projet hors périmètre ou exigence absente : 404.</summary>
public sealed class ExigenceOrchestrator(
    AccesProjet acces,
    IExigenceRepository exigences,
    IExigenceService service,
    IHorloge horloge,
    IValidator<SaisieExigenceDto> validateur,
    IValidator<ChangerStatutExigenceDto> validateurStatut)
{
    public async Task<PageDto<ExigenceDto>> ListerAsync(Guid projetId, TypeDeExigence? type, StatutDeExigence? statut, PrioriteDeExigence? priorite, string? recherche, PageRequete page, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var r = await exigences.RechercherAsync(projetId, type is { } t ? ExigenceMapper.VersEntite(t) : null, statut is { } s ? ExigenceMapper.VersEntite(s) : null,
            priorite is { } p ? ExigenceMapper.VersEntite(p) : null, recherche, page, ct);
        return new PageDto<ExigenceDto>([.. r.Elements.Select(ExigenceMapper.VersDto)], r.Total, r.Page, r.Taille);
    }

    public async Task<ExigenceDto> ObtenirAsync(Guid projetId, Guid exigenceId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return ExigenceMapper.VersDto(await exigences.ObtenirAsync(projetId, exigenceId, ct) ?? throw Introuvable());
    }

    /// <summary>Toutes les versions du numéro de l'exigence, de la plus récente à la plus ancienne.</summary>
    public async Task<IReadOnlyList<ExigenceDto>> ListerVersionsAsync(Guid projetId, Guid exigenceId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var exigence = await exigences.ObtenirAsync(projetId, exigenceId, ct) ?? throw Introuvable();
        return [.. (await exigences.ListerVersionsAsync(projetId, exigence.Numero, ct)).Select(ExigenceMapper.VersDto)];
    }

    public async Task<ExigenceDto> CreerAsync(Guid projetId, SaisieExigenceDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        Exigence? exigence = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
            exigence = await service.AjouterAsync(projet, Saisir(dto), p.AgentId, horloge.Aujourdhui, c), ct);
        return ExigenceMapper.VersDto(exigence!);
    }

    public async Task<ExigenceDto> ModifierAsync(Guid projetId, Guid exigenceId, SaisieExigenceDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        Exigence? exigence = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            exigence = await exigences.ObtenirAsync(projetId, exigenceId, c) ?? throw Introuvable();
            await service.ModifierAsync(projet, exigence, Saisir(dto), p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return ExigenceMapper.VersDto(exigence!);
    }

    public async Task<ExigenceDto> ChangerStatutAsync(Guid projetId, Guid exigenceId, ChangerStatutExigenceDto dto, CancellationToken ct = default)
    {
        await validateurStatut.ValidateAndThrowAsync(dto, ct);
        Exigence? exigence = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            exigence = await exigences.ObtenirAsync(projetId, exigenceId, c) ?? throw Introuvable();
            await service.ChangerStatutAsync(projet, exigence, ExigenceMapper.VersEntite(dto.Statut), p, horloge.Aujourdhui, horloge.Maintenant, c);
        }, ct);
        return ExigenceMapper.VersDto(exigence!);
    }

    public Task SupprimerAsync(Guid projetId, Guid exigenceId, CancellationToken ct = default) =>
        acces.EcrireAsync(projetId, async (projet, p, c) =>
            await service.SupprimerAsync(projet, await exigences.ObtenirAsync(projetId, exigenceId, c) ?? throw Introuvable(), p.AgentId, horloge.Aujourdhui, c), ct);

    private static Exigence Saisir(SaisieExigenceDto d) => new()
    {
        TypeExigence = ExigenceMapper.VersEntite(d.TypeExigence),
        Titre = d.Titre.Trim(),
        Description = Nettoye(d.Description),
        Priorite = ExigenceMapper.VersEntite(d.Priorite),
        Source = Nettoye(d.Source),
    };

    private static string? Nettoye(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

    private static IntrouvableException Introuvable() => new("Exigence introuvable.");
}
