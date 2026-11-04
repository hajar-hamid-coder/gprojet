using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Generation;
using Gprojet.Backend.Orchestration.Generation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Generation;

/// <summary>
/// Régénération du code d'un modèle dans son dossier cible côté serveur (aucun chemin disque en entrée) : prévisualisation (plan et diffs, rien
/// n'est écrit), archive ZIP et application (seuls les CONFLIT / SUPPRIME_DU_MODELE dont le chemin est confirmé sont écrasés / supprimés). Projet hors
/// périmètre ou modèle inconnu : 404 ; application sans droit d'écriture du projet : 403, projet clos : 422 ; demande invalide : 400.
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/modeles/{modeleId:guid}/generation")]
public sealed class RegenerationController(GenerationOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet("previsualisation")]
    public async Task<ActionResult<PrevisualisationRegenerationDto>> Previsualiser(Guid projetId, Guid modeleId, CancellationToken ct) =>
        Ok(await orchestrateur.PrevisualiserAsync(projetId, modeleId, ct));

    [HttpPost("application")]
    public async Task<ActionResult<RapportRegenerationDto>> Appliquer(Guid projetId, Guid modeleId, ApplicationRegenerationDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.AppliquerAsync(projetId, modeleId, dto, ct));

    /// <summary>
    /// Génération complète en archive ZIP (flux binaire, mêmes entrées pour mêmes octets) ; chaque appel enregistre une exécution. Modèle incohérent
    /// ou template en erreur : 422 et les erreurs (<see cref="ErreursGenerationDto"/>).
    /// </summary>
    [HttpPost("zip")]
    public async Task<IActionResult> Zip(Guid projetId, Guid modeleId, CancellationToken ct)
    {
        var archive = await orchestrateur.ProduireZipAsync(projetId, modeleId, ct);
        return archive.Contenu is null ? UnprocessableEntity(archive.Echec) : File(archive.Contenu, "application/zip", archive.NomFichier);
    }
}
