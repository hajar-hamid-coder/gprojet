using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Wiki;
using Gprojet.Backend.Entities.Wiki;
using Gprojet.Backend.Mapping.Wiki;
using Gprojet.Backend.Orchestration.Exigences;
using Gprojet.Backend.Repositories.Wiki;
using Gprojet.Backend.Services.Wiki;

namespace Gprojet.Backend.Orchestration.Wiki;

/// <summary>Cas d'usage du wiki de projet. Projet hors périmètre, page ou version d'un autre projet : 404 ; règles : <see cref="IWikiService"/>.</summary>
public sealed class WikiOrchestrator(
    AccesProjet acces,
    IWikiRepository wiki,
    IWikiService service,
    IPerimetreCourant perimetre,
    IHorloge horloge,
    IValidator<SaisiePageWikiDto> validateur)
{
    public IReadOnlyList<ModeleWikiDto> ListerModeles() => [.. CatalogueModelesWiki.Tous.Select(WikiMapper.VersDto)];

    public async Task<IReadOnlyList<PageWikiResumeDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return [.. (await wiki.ListerPagesAsync(projetId, ct)).Select(WikiMapper.VersResume)];
    }

    public async Task<PageWikiDto> ObtenirAsync(Guid projetId, Guid pageId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return await VersDtoAsync(await PageAsync(projetId, pageId, ct), ct);
    }

    public async Task<PageWikiDto> CreerAsync(Guid projetId, SaisiePageWikiDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var page = WikiMapper.VersEntite(dto);
        await acces.EcrireAsync(projetId, (projet, p, c) => service.CreerAsync(projet, page, dto.Commentaire, dto.ModeleCode, p.AgentId, horloge.Aujourdhui, c), ct);
        return await VersDtoAsync(page, ct);
    }

    public async Task<PageWikiDto> ModifierAsync(Guid projetId, Guid pageId, SaisiePageWikiDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        PageWiki? page = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            page = await wiki.ObtenirPageAsync(projetId, pageId, c) ?? throw new IntrouvableException("Page introuvable.");
            await service.ModifierAsync(projet, page, WikiMapper.VersEntite(dto), dto.Commentaire, p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return await VersDtoAsync(page!, ct);
    }

    public async Task SupprimerAsync(Guid projetId, Guid pageId, CancellationToken ct = default) =>
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            var page = await wiki.ObtenirPageAsync(projetId, pageId, c) ?? throw new IntrouvableException("Page introuvable.");
            await service.SupprimerAsync(projet, page, p.AgentId, horloge.Aujourdhui, c);
        }, ct);

    public async Task<IReadOnlyList<VersionPageWikiDto>> ListerVersionsAsync(Guid projetId, Guid pageId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var page = await PageAsync(projetId, pageId, ct);
        return [.. (await wiki.ListerVersionsAsync(page.Id, ct)).Select(WikiMapper.VersDto)];
    }

    public async Task<VersionPageWikiDto> ObtenirVersionAsync(Guid projetId, Guid pageId, int numero, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return WikiMapper.VersDto(await VersionAsync(await PageAsync(projetId, pageId, ct), numero, ct));
    }

    public async Task<ComparaisonWikiDto> ComparerAsync(Guid projetId, Guid pageId, int de, int vers, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var page = await PageAsync(projetId, pageId, ct);
        var avant = await VersionAsync(page, de, ct);
        var apres = await VersionAsync(page, vers, ct);
        return new ComparaisonWikiDto(de, vers, [.. DiffLignes.Comparer(avant.Contenu, apres.Contenu).Select(WikiMapper.VersDto)]);
    }

    public async Task<PageWikiDto> RestaurerAsync(Guid projetId, Guid pageId, int numero, CancellationToken ct = default)
    {
        PageWiki? page = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            page = await wiki.ObtenirPageAsync(projetId, pageId, c) ?? throw new IntrouvableException("Page introuvable.");
            await service.RestaurerAsync(projet, page, numero, p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return await VersDtoAsync(page!, ct);
    }

    private async Task<PageWiki> PageAsync(Guid projetId, Guid pageId, CancellationToken ct) =>
        await wiki.ObtenirPageAsync(projetId, pageId, ct) ?? throw new IntrouvableException("Page introuvable.");

    private async Task<VersionPageWiki> VersionAsync(PageWiki page, int numero, CancellationToken ct) =>
        await wiki.ObtenirVersionAsync(page.Id, numero, ct) ?? throw new IntrouvableException("Version introuvable.");

    private async Task<PageWikiDto> VersDtoAsync(PageWiki page, CancellationToken ct) =>
        WikiMapper.VersDto(page, await service.ResoudreLiensAsync(page.Contenu, await perimetre.ObtenirAsync(ct), ct));
}
