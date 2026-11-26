using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Qualite;
using Gprojet.Backend.Contracts.Qualite;
using Gprojet.Backend.Entities.Qualite;
using Gprojet.Backend.Mapping.Qualite;
using Gprojet.Backend.Orchestration.Exigences;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Projets;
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
    IValidator<CreerAnomalieDto> validateurAnomalie,
    IValidator<ImporterRapportJunitDto> validateurJunit,
    IValidator<ReservesPvDto> validateurReserves,
    IClientSonarQube sonar,
    IProjetRepository projets,
    IPerimetreCourant perimetre)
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

    /// <summary>Import d'un rapport JUnit de pipeline dans la campagne : exécutions automatiques, tests sans cas automatisé listés à part.</summary>
    public async Task<ResultatImportJunitDto> ImporterJunitAsync(Guid projetId, Guid campagneId, ImporterRapportJunitDto dto, CancellationToken ct = default)
    {
        await validateurJunit.ValidateAndThrowAsync(dto, ct);
        (int Importes, IReadOnlyList<string> NonRapproches) resultat = (0, []);
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            var campagne = await recette.ObtenirCampagneAsync(projetId, campagneId, c) ?? throw CampagneIntrouvable();
            resultat = await service.ImporterJunitAsync(projet, campagne, dto.Rapport, Nettoye(dto.PipelineId), p.AgentId, horloge.Aujourdhui, horloge.Maintenant, c);
        }, ct, verrou: true);
        return new ResultatImportJunitDto(resultat.Importes, resultat.NonRapproches);
    }

    /// <summary>
    /// Dette, couverture et problèmes SonarQube (H-012). Clé Sonar = <paramref name="cle"/> ou, à défaut, le code du projet. Intégration non configurée ou composant
    /// inconnu : indicateurs absents (<c>Disponible</c> faux), jamais une erreur.
    /// </summary>
    public async Task<QualiteCodeDto> QualiteCodeAsync(Guid projetId, string? cle, CancellationToken ct = default)
    {
        var projet = await projets.ObtenirAsync(projetId, await perimetre.ObtenirAsync(ct), ct) ?? throw new IntrouvableException("Projet introuvable.");
        var cleSonar = Nettoye(cle) ?? projet.Code;
        var mesures = sonar.EstConfigure ? await sonar.LireMesuresAsync(cleSonar, ct) : null;
        return mesures is null
            ? new QualiteCodeDto(false, cleSonar, null, null, null, null, null, null)
            : new QualiteCodeDto(true, cleSonar, mesures.Couverture, mesures.DetteMinutes, mesures.Bugs, mesures.Vulnerabilites, mesures.CodeSmells, mesures.PorteQualite);
    }

    public async Task<CouvertureExigencesDto> CouvertureAsync(Guid projetId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return RecetteMapper.VersDto(await service.CalculerCouvertureAsync(projetId, ct));
    }

    /// <summary>PV généré à la demande depuis la campagne : dernier résultat de chaque cas (une fois validé, il ne change plus : la campagne est close).</summary>
    public async Task<PvRecetteDto> ObtenirPvAsync(Guid projetId, Guid campagneId, CancellationToken ct = default)
    {
        var projet = await projets.ObtenirAsync(projetId, await perimetre.ObtenirAsync(ct), ct) ?? throw new IntrouvableException("Projet introuvable.");
        var campagne = await recette.ObtenirCampagneAsync(projetId, campagneId, ct) ?? throw CampagneIntrouvable();
        var plan = await recette.ObtenirPlanAsync(projetId, campagne.PlanTestId, ct) ?? throw PlanIntrouvable();
        var cas = (await recette.ListerCasAsync(projetId, campagne.PlanTestId, ct)).ToDictionary(c => c.Id);
        var lignes = CalculPv.DernieresExecutions(await recette.ListerExecutionsAsync(campagneId, ct))
            .Where(e => cas.ContainsKey(e.CasTestId))
            .OrderBy(e => cas[e.CasTestId].Numero)
            .Select(e => new LignePvDto(e.CasTestId, $"CT-{cas[e.CasTestId].Numero:D3}", cas[e.CasTestId].Titre, RecetteMapper.VersDto(e).Statut, e.ExecuteLe, e.EtapeEnEchec, e.Commentaire, e.TicketId))
            .ToList();
        List<LignePvDto> De(params StatutDExecutionTest[] statuts) => [.. lignes.Where(l => statuts.Contains(l.Resultat))];
        return new PvRecetteDto(
            campagne.Id, $"CAM-{campagne.Numero:D3}", campagne.Titre, RecetteMapper.VersDto(campagne).TypeCampagne, campagne.Version,
            projet.Id, projet.Code, projet.Intitule, $"PT-{plan.Numero:D3}", plan.Titre, campagne.Environnement?.Nom,
            campagne.DebutLe, campagne.FinLe, horloge.Maintenant,
            campagne.Statut == StatutCampagne.Validee ? StatutDePv.Valide : StatutDePv.Brouillon, campagne.ValideParId, campagne.ValideLe, campagne.Reserves,
            De(StatutDExecutionTest.Passe), De(StatutDExecutionTest.Echec, StatutDExecutionTest.Bloque), De(StatutDExecutionTest.NonExecute), De(StatutDExecutionTest.NonApplicable),
            RecetteMapper.VersDto(await service.CalculerCouvertureAsync(projetId, ct)));
    }

    public async Task<PvRecetteDto> ModifierReservesPvAsync(Guid projetId, Guid campagneId, ReservesPvDto dto, CancellationToken ct = default)
    {
        await validateurReserves.ValidateAndThrowAsync(dto, ct);
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            var campagne = await recette.ObtenirCampagneAsync(projetId, campagneId, c) ?? throw CampagneIntrouvable();
            await service.ModifierReservesAsync(projet, campagne, Nettoye(dto.Reserves), p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return await ObtenirPvAsync(projetId, campagneId, ct);
    }

    public async Task<PvRecetteDto> ValiderPvAsync(Guid projetId, Guid campagneId, ReservesPvDto dto, CancellationToken ct = default)
    {
        await validateurReserves.ValidateAndThrowAsync(dto, ct);
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            var campagne = await recette.ObtenirCampagneAsync(projetId, campagneId, c) ?? throw CampagneIntrouvable();
            await service.ValiderPvAsync(projet, campagne, Nettoye(dto.Reserves), p.AgentId, horloge.Aujourdhui, horloge.Maintenant, c);
        }, ct);
        return await ObtenirPvAsync(projetId, campagneId, ct);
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
