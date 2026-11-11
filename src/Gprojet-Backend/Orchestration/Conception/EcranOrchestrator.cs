using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Conception;
using Gprojet.Backend.Entities.Conception;
using Gprojet.Backend.Mapping.Conception;
using Gprojet.Backend.Orchestration.Exigences;
using Gprojet.Backend.Repositories.Conception;
using Gprojet.Backend.Services.Conception;

namespace Gprojet.Backend.Orchestration.Conception;

/// <summary>Cas d'usage de la conception des écrans d'un projet. Projet hors périmètre ou écran absent : 404 ; observateur : 403 (service).</summary>
public sealed class EcranOrchestrator(
    AccesProjet acces,
    IEcranRepository ecrans,
    IEcranService service,
    IHorloge horloge,
    IValidator<SaisieEcranDto> validateurEcran,
    IValidator<SaisieChampEcranDto> validateurChamp,
    IValidator<SaisieActionEcranDto> validateurAction,
    IValidator<ReordonnerChampsDto> validateurOrdre)
{
    public async Task<PageDto<EcranDto>> ListerAsync(Guid projetId, TypeDeEcran? type, StatutDeEcran? statut, string? moduleFonctionnel, string? recherche, PageRequete page, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var r = await ecrans.RechercherAsync(projetId, type is { } t ? EcranMapper.VersEntite(t) : null, statut is { } s ? EcranMapper.VersEntite(s) : null, moduleFonctionnel, recherche, page, ct);
        return new PageDto<EcranDto>([.. r.Elements.Select(EcranMapper.VersDto)], r.Total, r.Page, r.Taille);
    }

    public async Task<ArborescenceEcransDto> ArborescenceAsync(Guid projetId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var modules = (await ecrans.ListerAvecActionsAsync(projetId, ct))
            .GroupBy(e => e.ModuleFonctionnel)
            .OrderBy(g => g.Key is null).ThenBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase)
            .Select(g => new ModuleEcransDto(g.Key, [.. g.Select(e => new NoeudEcranDto(e.Id, e.Numero, e.Nom, EcranMapper.VersDto(e.TypeEcran), EcranMapper.VersDto(e.Statut),
                [.. e.Actions.Where(a => a.EcranCibleId is not null).OrderBy(a => a.Ordre).Select(a => new LienParcoursDto(a.Id, a.Libelle, a.EcranCibleId!.Value))]))]));
        return new ArborescenceEcransDto([.. modules]);
    }

    public async Task<FicheEcranDto> ObtenirAsync(Guid projetId, Guid ecranId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return Fiche(await ecrans.ObtenirFicheAsync(projetId, ecranId, ct) ?? throw Introuvable());
    }

    public async Task<FicheEcranDto> CreerAsync(Guid projetId, SaisieEcranDto dto, CancellationToken ct = default)
    {
        await validateurEcran.ValidateAndThrowAsync(dto, ct);
        Ecran? ecran = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) => ecran = await service.CreerAsync(projet, Saisir(dto), p.AgentId, horloge.Aujourdhui, c), ct);
        return Fiche(ecran!);
    }

    public async Task<FicheEcranDto> ModifierAsync(Guid projetId, Guid ecranId, SaisieEcranDto dto, CancellationToken ct = default)
    {
        await validateurEcran.ValidateAndThrowAsync(dto, ct);
        return await EcrireAsync(projetId, (projet, p, c) => service.ModifierAsync(projet, ecranId, Saisir(dto), p.AgentId, horloge.Aujourdhui, c), ct);
    }

    public Task SupprimerAsync(Guid projetId, Guid ecranId, CancellationToken ct = default) =>
        acces.EcrireAsync(projetId, (projet, p, c) => service.SupprimerAsync(projet, ecranId, p.AgentId, horloge.Aujourdhui, c), ct);

    public async Task<FicheEcranDto> AjouterChampAsync(Guid projetId, Guid ecranId, SaisieChampEcranDto dto, CancellationToken ct = default)
    {
        await validateurChamp.ValidateAndThrowAsync(dto, ct);
        return await EcrireAsync(projetId, (projet, p, c) => service.AjouterChampAsync(projet, ecranId, SaisirChamp(dto), p.AgentId, horloge.Aujourdhui, c), ct);
    }

    public async Task<FicheEcranDto> ModifierChampAsync(Guid projetId, Guid ecranId, Guid champId, SaisieChampEcranDto dto, CancellationToken ct = default)
    {
        await validateurChamp.ValidateAndThrowAsync(dto, ct);
        return await EcrireAsync(projetId, (projet, p, c) => service.ModifierChampAsync(projet, ecranId, champId, SaisirChamp(dto), p.AgentId, horloge.Aujourdhui, c), ct);
    }

    public Task<FicheEcranDto> SupprimerChampAsync(Guid projetId, Guid ecranId, Guid champId, CancellationToken ct = default) =>
        EcrireAsync(projetId, (projet, p, c) => service.SupprimerChampAsync(projet, ecranId, champId, p.AgentId, horloge.Aujourdhui, c), ct);

    public async Task<FicheEcranDto> ReordonnerChampsAsync(Guid projetId, Guid ecranId, ReordonnerChampsDto dto, CancellationToken ct = default)
    {
        await validateurOrdre.ValidateAndThrowAsync(dto, ct);
        return await EcrireAsync(projetId, (projet, p, c) => service.ReordonnerChampsAsync(projet, ecranId, dto.ChampIds, p.AgentId, horloge.Aujourdhui, c), ct);
    }

    public Task<FicheEcranDto> CreerChampsDepuisEntiteAsync(Guid projetId, Guid ecranId, Guid entiteId, CancellationToken ct = default) =>
        EcrireAsync(projetId, (projet, p, c) => service.CreerChampsDepuisEntiteAsync(projet, ecranId, entiteId, p.AgentId, horloge.Aujourdhui, c), ct);

    public async Task<FicheEcranDto> AjouterActionAsync(Guid projetId, Guid ecranId, SaisieActionEcranDto dto, CancellationToken ct = default)
    {
        await validateurAction.ValidateAndThrowAsync(dto, ct);
        return await EcrireAsync(projetId, (projet, p, c) => service.AjouterActionAsync(projet, ecranId, SaisirAction(dto), p.AgentId, horloge.Aujourdhui, c), ct);
    }

    public async Task<FicheEcranDto> ModifierActionAsync(Guid projetId, Guid ecranId, Guid actionId, SaisieActionEcranDto dto, CancellationToken ct = default)
    {
        await validateurAction.ValidateAndThrowAsync(dto, ct);
        return await EcrireAsync(projetId, (projet, p, c) => service.ModifierActionAsync(projet, ecranId, actionId, SaisirAction(dto), p.AgentId, horloge.Aujourdhui, c), ct);
    }

    public Task<FicheEcranDto> SupprimerActionAsync(Guid projetId, Guid ecranId, Guid actionId, CancellationToken ct = default) =>
        EcrireAsync(projetId, (projet, p, c) => service.SupprimerActionAsync(projet, ecranId, actionId, p.AgentId, horloge.Aujourdhui, c), ct);

    private async Task<FicheEcranDto> EcrireAsync(Guid projetId, Func<Entities.Projets.Projet, Perimetre, CancellationToken, Task<Ecran>> operation, CancellationToken ct)
    {
        Ecran? ecran = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) => ecran = await operation(projet, p, c), ct);
        return Fiche(ecran!);
    }

    private static FicheEcranDto Fiche(Ecran e) => new(
        EcranMapper.VersDto(e),
        [.. e.Champs.OrderBy(c => c.Ordre).Select(c => EcranMapper.VersDto(c, Contraintes(c)))],
        [.. e.Actions.OrderBy(a => a.Ordre).Select(EcranMapper.VersDto)]);

    private static ContraintesChampDto Contraintes(ChampEcran c)
    {
        var k = ContraintesChamp.Calculer(c.Attribut, c.EstObligatoire);
        return new ContraintesChampDto(k.Obligatoire, k.ObligatoireHerite, k.LongueurMax, k.EstUnique, k.ValeurMin, k.ValeurMax, k.Regex, k.EnumerationId, EcranMapper.VersDto(k.ComposantParDefaut));
    }

    private static Ecran Saisir(SaisieEcranDto d) => new()
    {
        Nom = d.Nom,
        TypeEcran = EcranMapper.VersEntite(d.TypeEcran),
        Statut = EcranMapper.VersEntite(d.Statut),
        ModuleFonctionnel = d.ModuleFonctionnel,
        Description = d.Description,
        ProfilsAutorises = d.ProfilsAutorises,
        EntiteId = d.EntiteId,
    };

    private static SaisieChamp SaisirChamp(SaisieChampEcranDto d) =>
        new(d.Libelle, d.NomTechnique, d.AttributId, d.TypeChamp is { } t ? EcranMapper.VersEntite(t) : null, d.EstObligatoire, d.RegleValidation, d.Source);

    private static ActionEcran SaisirAction(SaisieActionEcranDto d) => new()
    {
        Libelle = d.Libelle,
        TypeAction = EcranMapper.VersEntite(d.TypeAction),
        EndpointApi = d.EndpointApi,
        Message = d.Message,
        EcranCibleId = d.EcranCibleId,
    };

    private static IntrouvableException Introuvable() => new("Écran introuvable.");
}
