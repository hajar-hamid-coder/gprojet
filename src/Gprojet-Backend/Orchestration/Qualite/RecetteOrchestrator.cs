using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Qualite;
using Gprojet.Backend.Entities.Qualite;
using Gprojet.Backend.Mapping.Qualite;
using Gprojet.Backend.Orchestration.Exigences;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Qualite;
using Gprojet.Backend.Services.Planification;
using Gprojet.Backend.Services.Qualite;

namespace Gprojet.Backend.Orchestration.Qualite;

/// <summary>Cas d'usage du cahier de recette. Projet hors périmètre, plan, cas, campagne, exécution ou tâche absents (y compris d'un autre projet) : 404 ; règles : <see cref="IRecetteService"/>.</summary>
public sealed class RecetteOrchestrator(
    AccesProjet acces,
    IRecetteRepository recette,
    ITacheRepository taches,
    IRecetteService service,
    IAvancementService avancement,
    IUnitOfWork unite,
    IHorloge horloge,
    IValidator<SaisiePlanTestDto> validateurPlan,
    IValidator<ChangerStatutPlanTestDto> validateurStatutPlan,
    IValidator<SaisieCasTestDto> validateurCas,
    IValidator<SaisieCampagneTestDto> validateurCampagne,
    IValidator<ExecuterTestDto> validateurExecution,
    IValidator<CreerAnomalieDto> validateurAnomalie)
{
    public async Task<IReadOnlyList<PlanTestDto>> ListerPlansAsync(Guid projetId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var nombres = await recette.CompterCasParPlanAsync(projetId, ct);
        return [.. (await recette.ListerPlansAsync(projetId, ct)).Select(p => RecetteMapper.VersDto(p, nombres.GetValueOrDefault(p.Id)))];
    }

    public async Task<PlanTestDto> ObtenirPlanAsync(Guid projetId, Guid planId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var plan = await recette.ObtenirPlanAsync(projetId, planId, ct) ?? throw PlanIntrouvable();
        return RecetteMapper.VersDto(plan, (await recette.ListerCasAsync(projetId, planId, ct)).Count);
    }

    public async Task<PlanTestDto> CreerPlanAsync(Guid projetId, SaisiePlanTestDto dto, CancellationToken ct = default)
    {
        await validateurPlan.ValidateAndThrowAsync(dto, ct);
        PlanTest? plan = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
            plan = await service.CreerPlanAsync(projet, SaisirPlan(dto), p.AgentId, horloge.Aujourdhui, c), ct);
        return RecetteMapper.VersDto(plan!);
    }

    public async Task<PlanTestDto> ModifierPlanAsync(Guid projetId, Guid planId, SaisiePlanTestDto dto, CancellationToken ct = default)
    {
        await validateurPlan.ValidateAndThrowAsync(dto, ct);
        PlanTest? plan = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            plan = await recette.ObtenirPlanAsync(projetId, planId, c) ?? throw PlanIntrouvable();
            await service.ModifierPlanAsync(projet, plan, SaisirPlan(dto), p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return RecetteMapper.VersDto(plan!);
    }

    public async Task<PlanTestDto> ChangerStatutPlanAsync(Guid projetId, Guid planId, ChangerStatutPlanTestDto dto, CancellationToken ct = default)
    {
        await validateurStatutPlan.ValidateAndThrowAsync(dto, ct);
        PlanTest? plan = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            plan = await recette.ObtenirPlanAsync(projetId, planId, c) ?? throw PlanIntrouvable();
            await service.ChangerStatutPlanAsync(projet, plan, RecetteMapper.VersEntite(dto.Statut), p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return RecetteMapper.VersDto(plan!);
    }

    public async Task<GenerationCahierDto> GenererCahierAsync(Guid projetId, Guid planId, CancellationToken ct = default)
    {
        (int Crees, int DejaPresents) resultat = default;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            var plan = await recette.ObtenirPlanAsync(projetId, planId, c) ?? throw PlanIntrouvable();
            resultat = await service.GenererCahierAsync(projet, plan, p.AgentId, horloge.Aujourdhui, c);
        }, ct, verrou: true);
        return new GenerationCahierDto(resultat.Crees, resultat.DejaPresents);
    }

    public async Task<IReadOnlyList<CasTestDto>> ListerCasAsync(Guid projetId, Guid planId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        _ = await recette.ObtenirPlanAsync(projetId, planId, ct) ?? throw PlanIntrouvable();
        return [.. (await recette.ListerCasAsync(projetId, planId, ct)).Select(RecetteMapper.VersDto)];
    }

    public async Task<CasTestDto> CreerCasAsync(Guid projetId, Guid planId, SaisieCasTestDto dto, CancellationToken ct = default)
    {
        await validateurCas.ValidateAndThrowAsync(dto, ct);
        CasTest? cas = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            var plan = await recette.ObtenirPlanAsync(projetId, planId, c) ?? throw PlanIntrouvable();
            cas = await service.AjouterCasAsync(projet, plan, SaisirCas(dto), p.AgentId, horloge.Aujourdhui, c);
        }, ct, verrou: true);
        return RecetteMapper.VersDto(cas!);
    }

    public async Task<CasTestDto> ModifierCasAsync(Guid projetId, Guid casId, SaisieCasTestDto dto, CancellationToken ct = default)
    {
        await validateurCas.ValidateAndThrowAsync(dto, ct);
        CasTest? cas = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            cas = await recette.ObtenirCasAsync(projetId, casId, c) ?? throw new IntrouvableException("Cas de test introuvable.");
            await service.ModifierCasAsync(projet, cas, SaisirCas(dto), p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return RecetteMapper.VersDto(cas!);
    }

    public async Task<IReadOnlyList<CampagneTestDto>> ListerCampagnesAsync(Guid projetId, Guid? planId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return [.. (await recette.ListerCampagnesAsync(projetId, planId, ct)).Select(RecetteMapper.VersDto)];
    }

    public async Task<DetailCampagneTestDto> ObtenirCampagneAsync(Guid projetId, Guid campagneId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var campagne = await recette.ObtenirCampagneAsync(projetId, campagneId, ct) ?? throw CampagneIntrouvable();
        return new DetailCampagneTestDto(
            RecetteMapper.VersDto(campagne),
            [.. (await recette.ListerCasAsync(projetId, campagne.PlanTestId, ct)).Select(RecetteMapper.VersDto)],
            [.. (await recette.ListerExecutionsAsync(campagneId, ct)).Select(RecetteMapper.VersDto)]);
    }

    public async Task<CampagneTestDto> CreerCampagneAsync(Guid projetId, SaisieCampagneTestDto dto, CancellationToken ct = default)
    {
        await validateurCampagne.ValidateAndThrowAsync(dto, ct);
        CampagneTest? campagne = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            var plan = await recette.ObtenirPlanAsync(projetId, dto.PlanTestId, c) ?? throw PlanIntrouvable();
            campagne = await service.CreerCampagneAsync(projet, plan, new CampagneTest
            {
                Titre = dto.Titre.Trim(),
                Version = dto.Version.Trim(),
                TypeCampagne = RecetteMapper.VersEntite(dto.TypeCampagne),
                EnvironnementId = dto.EnvironnementId,
            }, p.AgentId, horloge.Aujourdhui, horloge.Maintenant, c);
        }, ct, verrou: true);
        return RecetteMapper.VersDto(campagne!);
    }

    public Task<CampagneTestDto> DemarrerCampagneAsync(Guid projetId, Guid campagneId, CancellationToken ct = default) =>
        TransiterCampagneAsync(projetId, campagneId, (projet, campagne, p, c) => service.DemarrerCampagneAsync(projet, campagne, p.AgentId, horloge.Aujourdhui, horloge.Maintenant, c), ct);

    public Task<CampagneTestDto> TerminerCampagneAsync(Guid projetId, Guid campagneId, CancellationToken ct = default) =>
        TransiterCampagneAsync(projetId, campagneId, (projet, campagne, p, c) => service.TerminerCampagneAsync(projet, campagne, p.AgentId, horloge.Aujourdhui, horloge.Maintenant, c), ct);

    public async Task<ExecutionTestDto> ExecuterAsync(Guid projetId, Guid campagneId, Guid executionId, ExecuterTestDto dto, CancellationToken ct = default)
    {
        await validateurExecution.ValidateAndThrowAsync(dto, ct);
        ExecutionTest? execution = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            var campagne = await recette.ObtenirCampagneAsync(projetId, campagneId, c) ?? throw CampagneIntrouvable();
            execution = await recette.ObtenirExecutionAsync(campagneId, executionId, c) ?? throw ExecutionIntrouvable();
            await service.ExecuterAsync(projet, campagne, execution, new ExecutionTest
            {
                Statut = RecetteMapper.VersEntite(dto.Statut),
                Commentaire = string.IsNullOrWhiteSpace(dto.Commentaire) ? null : dto.Commentaire.Trim(),
                EtapeEnEchec = dto.EtapeEnEchec,
                DureeMs = dto.DureeMs,
            }, p.AgentId, horloge.Aujourdhui, horloge.Maintenant, c);
        }, ct);
        return RecetteMapper.VersDto(execution!);
    }

    public async Task<ExecutionTestDto> RetesterAsync(Guid projetId, Guid campagneId, Guid executionId, CancellationToken ct = default)
    {
        ExecutionTest? retest = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            var campagne = await recette.ObtenirCampagneAsync(projetId, campagneId, c) ?? throw CampagneIntrouvable();
            var execution = await recette.ObtenirExecutionAsync(campagneId, executionId, c) ?? throw ExecutionIntrouvable();
            retest = await service.RetesterAsync(projet, campagne, execution, p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return RecetteMapper.VersDto(retest!);
    }

    /// <summary>Anomalie de recette depuis un échec : ticket ANOMALIE_RECETTE, lien exigence, avancement de la tâche recalculé.</summary>
    public async Task<AnomalieRecetteDto> CreerAnomalieAsync(Guid projetId, Guid campagneId, Guid executionId, CreerAnomalieDto dto, CancellationToken ct = default)
    {
        await validateurAnomalie.ValidateAndThrowAsync(dto, ct);
        ExecutionTest? execution = null;
        Entities.Planification.Ticket? ticket = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            var campagne = await recette.ObtenirCampagneAsync(projetId, campagneId, c) ?? throw CampagneIntrouvable();
            execution = await recette.ObtenirExecutionAsync(campagneId, executionId, c) ?? throw ExecutionIntrouvable();
            var tache = await taches.ObtenirAsync(projetId, dto.TacheId, c) ?? throw new IntrouvableException("Tâche introuvable.");
            ticket = await service.CreerAnomalieAsync(projet, campagne, execution, tache, dto.Titre, dto.Description, p.AgentId, horloge.Aujourdhui, c);
            await unite.CommitAsync(c);
            await avancement.RecalculerAsync(projet, c); // le nouveau ticket entre dans l'avancement de sa tâche
        }, ct, verrou: true);
        return new AnomalieRecetteDto(RecetteMapper.VersDto(execution!), ticket!.Id, ticket.Numero);
    }

    public async Task<CouvertureExigencesDto> CouvertureAsync(Guid projetId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return RecetteMapper.VersDto(await service.CalculerCouvertureAsync(projetId, ct));
    }

    private async Task<CampagneTestDto> TransiterCampagneAsync(Guid projetId, Guid campagneId, Func<Entities.Projets.Projet, CampagneTest, Perimetre, CancellationToken, Task> operation, CancellationToken ct)
    {
        CampagneTest? campagne = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            campagne = await recette.ObtenirCampagneAsync(projetId, campagneId, c) ?? throw CampagneIntrouvable();
            await operation(projet, campagne, p, c);
        }, ct);
        return RecetteMapper.VersDto(campagne!);
    }

    private static PlanTest SaisirPlan(SaisiePlanTestDto d) => new() { Titre = d.Titre.Trim(), Description = Nettoye(d.Description), VersionCible = Nettoye(d.VersionCible) };

    private static CasTest SaisirCas(SaisieCasTestDto d) => new()
    {
        Titre = d.Titre.Trim(),
        Preconditions = Nettoye(d.Preconditions),
        Etapes = Nettoye(d.Etapes),
        ResultatAttendu = Nettoye(d.ResultatAttendu),
        Priorite = RecetteMapper.VersEntite(d.Priorite),
        TypeCas = RecetteMapper.VersEntite(d.TypeCas),
        NomAutomatise = Nettoye(d.NomAutomatise),
        Statut = RecetteMapper.VersEntite(d.Statut),
        ExigenceId = d.ExigenceId,
    };

    private static string? Nettoye(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

    private static IntrouvableException PlanIntrouvable() => new("Plan de test introuvable.");

    private static IntrouvableException CampagneIntrouvable() => new("Campagne introuvable.");

    private static IntrouvableException ExecutionIntrouvable() => new("Exécution introuvable.");
}
