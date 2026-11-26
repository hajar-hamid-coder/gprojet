using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Qualite;
using Gprojet.Backend.Repositories.Exigences;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Qualite;
using Gprojet.Backend.Services.Organisation;
using Gprojet.Backend.Services.Planification;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Qualite;

public sealed class RecetteService(
    IRecetteRepository recette,
    IExigenceRepository exigences,
    IUserStoryRepository stories,
    ITicketRepository tickets,
    ITicketService ticketService,
    ISuiviProjetService suivi,
    IDroitsService droits) : IRecetteService
{
    private const string CodeTypeAnomalie = "ANOMALIE_RECETTE";
    private const int TitreCasMax = 250;
    private const int TitreTicketMax = 200;
    private const int TexteMax = 4000;

    public async Task<PlanTest> CreerPlanAsync(Projet projet, PlanTest saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        var plan = new PlanTest
        {
            ProjetId = projet.Id,
            Numero = await recette.ProchainNumeroPlanAsync(projet.Id, ct),
            Titre = saisie.Titre,
            Description = saisie.Description,
            VersionCible = saisie.VersionCible,
        };
        recette.AjouterPlan(plan);
        return plan;
    }

    public async Task ModifierPlanAsync(Projet projet, PlanTest plan, PlanTest saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerNonArchive(plan);
        plan.Titre = saisie.Titre;
        plan.Description = saisie.Description;
        plan.VersionCible = saisie.VersionCible;
    }

    public async Task ChangerStatutPlanAsync(Projet projet, PlanTest plan, StatutPlanTest statut, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        var permis = (plan.Statut, statut) is (StatutPlanTest.Brouillon, StatutPlanTest.Valide) or (StatutPlanTest.Brouillon, StatutPlanTest.Archive) or (StatutPlanTest.Valide, StatutPlanTest.Archive);
        if (!permis)
        {
            throw new ConflitException($"Transition de statut impossible : {plan.Statut} vers {statut}.");
        }

        if (statut == StatutPlanTest.Valide && !(await recette.ListerCasAsync(projet.Id, plan.Id, ct)).Any(c => c.Statut == StatutCasTest.Actif))
        {
            throw new ConflitException("Un plan ne se valide qu'avec au moins un cas de test actif.");
        }

        plan.Statut = statut;
    }

    public async Task<(int Crees, int DejaPresents)> GenererCahierAsync(Projet projet, PlanTest plan, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerNonArchive(plan);
        var deja = await recette.CriteresDejaCouvertsAsync(plan.Id, ct);
        var criteres = await stories.ListerCriteresDuProjetAsync(projet.Id, ct);
        var aCreer = criteres.Where(c => !deja.Contains(c.Id)).ToList();
        if (aCreer.Count > 0)
        {
            var numero = await recette.ProchainNumeroCasAsync(projet.Id, ct);
            foreach (var critere in aCreer)
            {
                var titre = $"US-{critere.UserStory.Numero:D3} : {critere.Quand}";
                recette.AjouterCas(new CasTest
                {
                    PlanTestId = plan.Id,
                    ProjetId = projet.Id,
                    Numero = numero++,
                    Titre = titre.Length <= TitreCasMax ? titre : titre[..TitreCasMax],
                    Preconditions = critere.EtantDonne,
                    Etapes = critere.Quand,
                    ResultatAttendu = critere.Alors,
                    ExigenceId = critere.UserStory.ExigenceId,
                    CritereAcceptationId = critere.Id,
                });
            }
        }

        return (aCreer.Count, criteres.Count - aCreer.Count);
    }

    public async Task<CasTest> AjouterCasAsync(Projet projet, PlanTest plan, CasTest saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerNonArchive(plan);
        await ExigerExigenceAsync(projet.Id, saisie.ExigenceId, ct);
        var cas = new CasTest { PlanTestId = plan.Id, ProjetId = projet.Id, Numero = await recette.ProchainNumeroCasAsync(projet.Id, ct) };
        Appliquer(cas, saisie);
        recette.AjouterCas(cas);
        return cas;
    }

    public async Task ModifierCasAsync(Projet projet, CasTest cas, CasTest saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerNonArchive(await recette.ObtenirPlanAsync(projet.Id, cas.PlanTestId, ct) ?? throw new IntrouvableException("Plan de test introuvable."));
        if (saisie.ExigenceId != cas.ExigenceId)
        {
            await ExigerExigenceAsync(projet.Id, saisie.ExigenceId, ct);
        }

        Appliquer(cas, saisie);
    }

    public async Task<CampagneTest> CreerCampagneAsync(Projet projet, PlanTest plan, CampagneTest saisie, Guid acteurId, DateOnly jour, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerNonArchive(plan);
        if (saisie.EnvironnementId is { } env && !await recette.EnvironnementDuProjetAsync(projet.Id, env, ct))
        {
            throw new RequeteInvalideException("Environnement inconnu pour ce projet.");
        }

        var actifs = (await recette.ListerCasAsync(projet.Id, plan.Id, ct)).Where(c => c.Statut == StatutCasTest.Actif).ToList();
        if (actifs.Count == 0)
        {
            throw new ConflitException("Le plan n'a aucun cas de test actif.");
        }

        var campagne = new CampagneTest
        {
            ProjetId = projet.Id,
            PlanTestId = plan.Id,
            Numero = await recette.ProchainNumeroCampagneAsync(projet.Id, ct),
            Titre = saisie.Titre,
            TypeCampagne = saisie.TypeCampagne,
            Version = saisie.Version,
            EnvironnementId = saisie.EnvironnementId,
        };
        recette.AjouterCampagne(campagne);
        foreach (var cas in actifs)
        {
            recette.AjouterExecution(new ExecutionTest { Campagne = campagne, CasTestId = cas.Id });
        }

        return campagne;
    }

    public async Task DemarrerCampagneAsync(Projet projet, CampagneTest campagne, Guid acteurId, DateOnly jour, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (campagne.Statut != StatutCampagne.Planifiee)
        {
            throw new ConflitException("Seule une campagne planifiée peut démarrer.");
        }

        Demarrer(campagne, maintenant);
    }

    public async Task TerminerCampagneAsync(Projet projet, CampagneTest campagne, Guid acteurId, DateOnly jour, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (campagne.Statut != StatutCampagne.EnCours)
        {
            throw new ConflitException("Seule une campagne en cours peut être terminée.");
        }

        campagne.Statut = StatutCampagne.Terminee;
        campagne.FinLe = maintenant;
    }

    public async Task ExecuterAsync(Projet projet, CampagneTest campagne, ExecutionTest execution, ExecutionTest resultat, Guid acteurId, DateOnly jour, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerOuverte(campagne);
        if (execution.Statut != StatutExecutionTest.NonExecute)
        {
            throw new ConflitException("Cette exécution a déjà un résultat : lancez un re-test.");
        }

        if (resultat.EtapeEnEchec is { } rang)
        {
            var nombre = (execution.CasTest.Etapes ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length;
            if (rang > nombre)
            {
                throw new RequeteInvalideException($"Le cas n'a que {nombre} étape(s).");
            }
        }

        if (campagne.Statut == StatutCampagne.Planifiee)
        {
            Demarrer(campagne, maintenant);
        }

        execution.Statut = resultat.Statut;
        execution.Commentaire = resultat.Commentaire;
        execution.EtapeEnEchec = resultat.EtapeEnEchec;
        execution.DureeMs = resultat.DureeMs;
        execution.ExecuteurId = acteurId;
        execution.ExecuteLe = maintenant;
        execution.Source = SourceExecutionTest.Manuelle;
    }

    public async Task<(int Importes, IReadOnlyList<string> NonRapproches)> ImporterJunitAsync(Projet projet, CampagneTest campagne, string rapport, string? pipelineId, Guid acteurId, DateOnly jour, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerOuverte(campagne);
        var resultats = RapportJunit.Lire(rapport);
        var cas = (await recette.ListerCasAsync(projet.Id, campagne.PlanTestId, ct))
            .Where(c => c.TypeCas == TypeCasTest.Automatise && c.Statut == StatutCasTest.Actif && c.NomAutomatise is not null)
            .ToDictionary(c => c.NomAutomatise!, c => c.Id);
        var enAttente = (await recette.ListerExecutionsEnAttenteAsync(campagne.Id, ct)).ToDictionary(e => e.CasTestId, e => e);

        var importes = 0;
        var nonRapproches = new List<string>();
        foreach (var r in resultats)
        {
            if (!cas.TryGetValue(r.Nom, out var casId))
            {
                nonRapproches.Add(r.Nom);
                continue;
            }

            if (campagne.Statut == StatutCampagne.Planifiee)
            {
                Demarrer(campagne, maintenant);
            }

            if (!enAttente.Remove(casId, out var execution))
            {
                execution = new ExecutionTest { CampagneId = campagne.Id, CasTestId = casId };
                recette.AjouterExecution(execution);
            }

            execution.Statut = r.Statut;
            execution.Source = SourceExecutionTest.Automatique;
            execution.ExecuteLe = maintenant;
            execution.DureeMs = r.DureeMs;
            execution.Commentaire = r.Message is { Length: > TexteMax } m ? m[..TexteMax] : r.Message;
            execution.PipelineId = pipelineId;
            importes++;
        }

        return (importes, nonRapproches);
    }

    public async Task<ExecutionTest> RetesterAsync(Projet projet, CampagneTest campagne, ExecutionTest execution, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerOuverte(campagne);
        if (execution.Statut == StatutExecutionTest.NonExecute)
        {
            throw new ConflitException("Cette exécution n'a pas encore de résultat.");
        }

        if ((await recette.ListerExecutionsAsync(campagne.Id, ct)).Any(e => e.CasTestId == execution.CasTestId && e.Statut == StatutExecutionTest.NonExecute))
        {
            throw new ConflitException("Un re-test est déjà en attente pour ce cas.");
        }

        var retest = new ExecutionTest { CampagneId = campagne.Id, CasTestId = execution.CasTestId };
        recette.AjouterExecution(retest);
        return retest;
    }

    public async Task<Ticket> CreerAnomalieAsync(Projet projet, CampagneTest campagne, ExecutionTest execution, Tache tache, string? titre, string? description, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (execution.Statut != StatutExecutionTest.Echec)
        {
            throw new ConflitException("Une anomalie ne s'ouvre que depuis une exécution en échec.");
        }

        if (execution.TicketId is not null)
        {
            throw new ConflitException("Une anomalie est déjà ouverte pour cette exécution.");
        }

        var type = await tickets.ObtenirTypeParCodeAsync(CodeTypeAnomalie, ct) ?? throw new RegleMetierException("Le type de ticket ANOMALIE_RECETTE est absent du référentiel.");
        var cas = execution.CasTest;
        var par = $"CAM-{campagne.Numero:D3} (version {campagne.Version}), cas CT-{cas.Numero:D3}";
        var intitule = string.IsNullOrWhiteSpace(titre) ? $"[CAM-{campagne.Numero:D3}] CT-{cas.Numero:D3} : {cas.Titre}" : titre.Trim();
        var ticket = new Ticket
        {
            TypeTicketId = type.Id,
            Titre = intitule.Length <= TitreTicketMax ? intitule : intitule[..TitreTicketMax],
            Description = string.IsNullOrWhiteSpace(description)
                ? $"Anomalie constatée à la recette : {par}.{(execution.EtapeEnEchec is { } e ? $" Étape en échec : {e}." : string.Empty)}{(string.IsNullOrWhiteSpace(execution.Commentaire) ? string.Empty : $"\n{execution.Commentaire}")}"
                : description.Trim(),
            Priorite = cas.Priorite,
            Environnement = campagne.Environnement?.Nom,
            EtapesReproduction = cas.Etapes,
            CriteresAcceptation = cas.ResultatAttendu,
        };
        await ticketService.CreerAsync(projet, tache, ticket, null, acteurId, jour, ct);
        execution.Ticket = ticket;

        var exigence = cas.ExigenceId is { } id ? await exigences.ObtenirAsync(projet.Id, id, ct) : null;
        if (exigence is { EstCourante: false })
        {
            exigence = await exigences.ObtenirCouranteAsync(projet.Id, exigence.Numero, ct);
        }

        if (exigence is not null)
        {
            exigences.AjouterLien(new LienTracabilite { ExigenceId = exigence.Id, Ticket = ticket });
        }

        return ticket;
    }

    public async Task<ResultatCouverture> CalculerCouvertureAsync(Guid projetId, CancellationToken ct = default) =>
        CalculCouverture.Calculer(await exigences.ListerAsync(projetId, ct), await recette.ListerCasActifsAvecExigenceAsync(projetId, ct), await recette.DerniersResultatsAsync(projetId, ct));

    private async Task ExigerExigenceAsync(Guid projetId, Guid? exigenceId, CancellationToken ct)
    {
        if (exigenceId is { } id && await exigences.ObtenirAsync(projetId, id, ct) is null)
        {
            throw new RequeteInvalideException("Exigence inconnue pour ce projet.");
        }
    }

    private static void Appliquer(CasTest cas, CasTest saisie)
    {
        cas.Titre = saisie.Titre;
        cas.Preconditions = saisie.Preconditions;
        cas.Etapes = saisie.Etapes;
        cas.ResultatAttendu = saisie.ResultatAttendu;
        cas.Priorite = saisie.Priorite;
        cas.TypeCas = saisie.TypeCas;
        cas.NomAutomatise = saisie.NomAutomatise;
        cas.Statut = saisie.Statut;
        cas.ExigenceId = saisie.ExigenceId;
    }

    public async Task ModifierReservesAsync(Projet projet, CampagneTest campagne, string? reserves, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerPvNonValide(campagne);
        campagne.Reserves = reserves;
    }

    public async Task ValiderPvAsync(Projet projet, CampagneTest campagne, string? reserves, Guid acteurId, DateOnly jour, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        var detentrice = projet.EntitePorteuseId ?? projet.EntiteCreatriceId;
        var habilite = projet.MembreProjets.Any(m => m.AgentId == acteurId && m.RoleProjet == RoleProjet.ChefProjet && m.EstActifLe(jour))
                       || (await droits.EntitesAutoriseesAsync(acteurId, DroitDelegable.Affecter, jour, ct)).Any(e => e.Id == detentrice);
        if (!habilite)
        {
            throw new AccesRefuseException("Seuls le chef de projet et le chef de l'entité détentrice (ou ses délégataires) valident un PV de recette.");
        }

        ExigerPvNonValide(campagne);
        if (campagne.Statut != StatutCampagne.Terminee)
        {
            throw new ConflitException("Seule une campagne terminée peut être validée.");
        }

        if (reserves is not null)
        {
            campagne.Reserves = reserves;
        }

        campagne.Statut = StatutCampagne.Validee;
        campagne.ValideParId = acteurId;
        campagne.ValideLe = maintenant;
    }

    private static void ExigerPvNonValide(CampagneTest campagne)
    {
        if (campagne.Statut == StatutCampagne.Validee)
        {
            throw new ConflitException("Le PV de recette est validé : il est immuable.");
        }
    }

    private static void Demarrer(CampagneTest campagne, DateTimeOffset maintenant)
    {
        campagne.Statut = StatutCampagne.EnCours;
        campagne.DebutLe = maintenant;
    }

    private static void ExigerNonArchive(PlanTest plan)
    {
        if (plan.Statut == StatutPlanTest.Archive)
        {
            throw new ConflitException("Un plan archivé est en lecture seule.");
        }
    }

    private static void ExigerOuverte(CampagneTest campagne)
    {
        if (campagne.Statut is StatutCampagne.Terminee or StatutCampagne.Validee)
        {
            throw new ConflitException("La campagne est terminée : plus d'exécution possible.");
        }
    }
}
