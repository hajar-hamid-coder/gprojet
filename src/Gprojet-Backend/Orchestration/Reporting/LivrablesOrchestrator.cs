using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Reporting;
using Gprojet.Backend.Contracts.Reporting;
using Gprojet.Backend.Entities.Qualite;
using Gprojet.Backend.Orchestration.Exigences;
using Gprojet.Backend.Repositories.Conception;
using Gprojet.Backend.Repositories.Deploiement;
using Gprojet.Backend.Repositories.Exigences;
using Gprojet.Backend.Repositories.Generation;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Repositories.Qualite;
using Gprojet.Backend.Services.Reporting;

namespace Gprojet.Backend.Orchestration.Reporting;

/// <summary>
/// Génération d'un livrable documentaire (P16-T02) en lecture seule : projet hors périmètre : 404 (<see cref="AccesProjet"/>) ; seules les données du projet
/// sont chargées. Le modèle documenté est la dernière version du modèle de domaine du projet.
/// </summary>
public sealed class LivrablesOrchestrator(
    AccesProjet acces,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    IEntiteOrganisationnelleRepository entites,
    IHorloge horloge,
    IExigenceRepository exigences,
    ITermeGlossaireRepository glossaire,
    IUserStoryRepository stories,
    IRegleGestionRepository regles,
    IEcranRepository ecrans,
    IModeleRepository modeles,
    IDiagrammeRepository diagrammes,
    IGenerationRepository generation,
    IEnvironnementRepository environnements,
    IDepotGitlabRepository depots,
    IRecetteRepository recette,
    ILivrableService service)
{
    public async Task<FichierExport> GenererAsync(Guid projetId, TypeLivrableDto type, FormatLivrableDto format, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var projet = await projets.ObtenirAsync(projetId, await perimetre.ObtenirAsync(ct), ct) ?? throw new IntrouvableException("Projet introuvable.");
        var entite = await entites.GetByIdAsync(projet.EntitePorteuseId ?? projet.EntiteCreatriceId, ct);
        var entete = new EnTeteLivrable($"{projet.Code} - {projet.Intitule}", entite?.Libelle ?? projet.CheminEntite, horloge.Aujourdhui);

        // Requêtes en série : un DbContext n'est pas thread-safe.
        var livrable = type switch
        {
            TypeLivrableDto.Sfg => service.Sfg(entete, projet, await exigences.ListerAsync(projetId, ct), await glossaire.ListerAsync(projetId, ct)),
            TypeLivrableDto.Sfd => service.Sfd(entete, await stories.ListerAsync(projetId, null, ct), await stories.ListerCriteresDuProjetAsync(projetId, ct),
                await regles.ListerAsync(projetId, ct), await ecrans.ListerAvecActionsAsync(projetId, ct)),
            TypeLivrableDto.DossierConception => await ConceptionAsync(entete, projetId, ct),
            TypeLivrableDto.Dat => service.Dat(entete, await generation.ObtenirConfigAsync(projetId, ct), await ModeleAsync(projetId, ct),
                await environnements.ListerAsync(projetId, ct), await depots.ListerAsync(projetId, ct)),
            TypeLivrableDto.DictionnaireDonnees => service.DictionnaireDonnees(entete, await ModeleAsync(projetId, ct)),
            TypeLivrableDto.CahierRecette => await RecetteAsync(entete, projetId, ct),
            _ => throw new RequeteInvalideException("Livrable inconnu."),
        };
        return format == FormatLivrableDto.Pdf ? service.Pdf(livrable) : service.Word(livrable);
    }

    private async Task<LivrableDocumentaire> ConceptionAsync(EnTeteLivrable entete, Guid projetId, CancellationToken ct)
    {
        var modele = await ModeleAsync(projetId, ct);
        return service.DossierConception(entete, modele, modele is null ? [] : await diagrammes.ListerAsync(modele.Id, ct));
    }

    private async Task<LivrableDocumentaire> RecetteAsync(EnTeteLivrable entete, Guid projetId, CancellationToken ct)
    {
        var plans = await recette.ListerPlansAsync(projetId, ct);
        var cas = new List<CasTest>();
        foreach (var plan in plans)
        {
            cas.AddRange(await recette.ListerCasAsync(projetId, plan.Id, ct));
        }

        return service.CahierRecette(entete, plans, cas, await recette.ListerCampagnesAsync(projetId, null, ct));
    }

    private async Task<Entities.Modelisation.ModeleDomaine?> ModeleAsync(Guid projetId, CancellationToken ct)
    {
        var liste = await modeles.ListerModelesAsync(projetId, ct); // triée par version
        return liste.Count == 0 ? null : await modeles.ChargerModeleCompletAsync(projetId, liste[^1].Id, ct);
    }
}
