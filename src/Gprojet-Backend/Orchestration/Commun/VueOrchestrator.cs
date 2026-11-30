using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Mapping.Commun;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Commun;
using Gprojet.Backend.Services.Commun;
using Gprojet.Backend.Services.Commun.Vues;

namespace Gprojet.Backend.Orchestration.Commun;

/// <summary>
/// Vues enregistrées (P17-T02). Une vue invisible de l'agent est inconnue (404) ; visible mais d'autrui, elle se lit et s'exécute mais ne se modifie pas (403).
/// L'exécution a toujours lieu dans le périmètre de l'agent qui lit : partager une vue ne partage aucun résultat.
/// </summary>
public sealed class VueOrchestrator(
    IVueService service, IVueRepository vues, IPerimetreCourant perimetre, IUnitOfWork unite,
    IValidator<SaisieVueDto> validateurVue, IValidator<SaisieRequeteDto> validateurRequete)
{
    public async Task<IReadOnlyList<VueDto>> ListerAsync(CibleDeVue? cible, CancellationToken ct = default)
    {
        var p = await perimetre.ObtenirAsync(ct);
        var liste = await vues.ListerVisiblesAsync(p.AgentId, cible is null ? null : VueMapper.VersEntite(cible.Value), ct);
        return [.. liste.Select(v => VueMapper.VersDto(v, v.AgentId == p.AgentId))];
    }

    public async Task<VueDto> CreerAsync(SaisieVueDto dto, CancellationToken ct = default)
    {
        await validateurVue.ValidateAndThrowAsync(dto, ct);
        var p = await perimetre.ObtenirAsync(ct);
        Guid id = default;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            id = (await Traduire(() => service.CreerAsync(p, dto.Nom.Trim(), VueMapper.VersEntite(dto.Cible), dto.Requete.Trim(), dto.PartageEntiteId, c))).Id;
            await unite.CommitAsync(c);
        }, ct);
        return VueMapper.VersDto(await VisibleAsync(p, id, ct), true);
    }

    public async Task<VueDto> ModifierAsync(Guid vueId, SaisieVueDto dto, CancellationToken ct = default)
    {
        await validateurVue.ValidateAndThrowAsync(dto, ct);
        var p = await perimetre.ObtenirAsync(ct);
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            var vue = await VisibleAsync(p, vueId, c);
            await Traduire(async () =>
            {
                await service.ModifierAsync(p, vue, dto.Nom.Trim(), VueMapper.VersEntite(dto.Cible), dto.Requete.Trim(), dto.PartageEntiteId, c);
                return vue;
            });
            await unite.CommitAsync(c);
        }, ct);
        return VueMapper.VersDto(await VisibleAsync(p, vueId, ct), true);
    }

    public async Task SupprimerAsync(Guid vueId, CancellationToken ct = default)
    {
        var p = await perimetre.ObtenirAsync(ct);
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            service.Supprimer(p.AgentId, await VisibleAsync(p, vueId, c));
            await unite.CommitAsync(c);
        }, ct);
    }

    /// <summary>Résultats de la vue pour l'agent qui lit, dans son périmètre.</summary>
    public async Task<IReadOnlyList<LigneVueDto>> ExecuterVueAsync(Guid vueId, CancellationToken ct = default)
    {
        var p = await perimetre.ObtenirAsync(ct);
        var vue = await VisibleAsync(p, vueId, ct);
        return await ExecuterAsync(p, vue.Cible, vue.Requete, ct);
    }

    /// <summary>Filtre ad hoc, sans enregistrement.</summary>
    public async Task<IReadOnlyList<LigneVueDto>> ExecuterRequeteAsync(SaisieRequeteDto dto, CancellationToken ct = default)
    {
        await validateurRequete.ValidateAndThrowAsync(dto, ct);
        return await ExecuterAsync(await perimetre.ObtenirAsync(ct), VueMapper.VersEntite(dto.Cible), dto.Requete, ct);
    }

    /// <summary>Verdict de l'analyseur : une requête invalide n'est pas une erreur HTTP ici, c'est le résultat demandé.</summary>
    public AnalyseRequeteDto Analyser(SaisieRequeteDto dto)
    {
        validateurRequete.ValidateAndThrow(dto);
        try
        {
            service.Analyser(VueMapper.VersEntite(dto.Cible), dto.Requete);
            return new AnalyseRequeteDto(true, null, null);
        }
        catch (ErreurRequeteException e)
        {
            return new AnalyseRequeteDto(false, e.MessageSansPosition, e.Position);
        }
    }

    public static IReadOnlyList<ChampVueDto> Champs(CibleDeVue cible) =>
        [.. CatalogueChamps.Pour(VueMapper.VersEntite(cible)).Select(c => new ChampVueDto(
            c.Nom, c.Type.ToString().ToUpperInvariant(), c.TypeEnum is null ? [] : [.. AnalyseurRequete.ValeursEnum(c.TypeEnum).Select(ValeurEnumSql.VersSql)]))];

    private async Task<IReadOnlyList<LigneVueDto>> ExecuterAsync(Perimetre p, CibleVue cible, string requete, CancellationToken ct) =>
        [.. (await Traduire(() => service.ExecuterAsync(p, cible, requete, ct))).Select(VueMapper.VersDto)];

    private async Task<VueEnregistree> VisibleAsync(Perimetre p, Guid vueId, CancellationToken ct) =>
        await vues.ObtenirVisibleAsync(p.AgentId, vueId, ct) ?? throw new IntrouvableException("Vue introuvable.");

    /// <summary>Une requête refusée par l'analyseur devient une erreur 400 qui porte le message et la position.</summary>
    private static async Task<T> Traduire<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (ErreurRequeteException e)
        {
            throw new RequeteInvalideException(e.Message);
        }
    }
}
