using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Conception;
using Gprojet.Backend.Orchestration.Conception;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Conception;

/// <summary>
/// Conception des écrans d'un projet (numérotés ECR-nnn) : inventaire, fiche (champs ordonnés, actions), arborescence et parcours. Projet hors périmètre : 404
/// (PeutVoirProjet) ; droit d'écriture contrôlé par le cas d'usage (observateur : 403) ; règle métier violée (champ moins strict que son attribut, attribut d'un autre projet) : 422.
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/conception/ecrans")]
public sealed class EcransController(EcranOrchestrator orchestrateur) : ControllerBase
{
    private static string Base(Guid projetId) => $"/api/projets/{projetId}/conception/ecrans";

    /// <summary>Inventaire filtrable (type, statut, module, nom) et paginé.</summary>
    [HttpGet]
    public async Task<ActionResult<PageDto<EcranDto>>> Lister(
        Guid projetId, [FromQuery] TypeDeEcran? type, [FromQuery] StatutDeEcran? statut, [FromQuery(Name = "module")] string? moduleFonctionnel, [FromQuery] string? q,
        [FromQuery] int page = 1, [FromQuery] int taille = PageRequete.TailleParDefaut, CancellationToken ct = default) =>
        Ok(await orchestrateur.ListerAsync(projetId, type, statut, moduleFonctionnel, q, new PageRequete { Page = page, Taille = taille }, ct));

    /// <summary>Écrans regroupés par module fonctionnel, avec les liens de parcours (actions de navigation).</summary>
    [HttpGet("arborescence")]
    public async Task<ActionResult<ArborescenceEcransDto>> Arborescence(Guid projetId, CancellationToken ct) =>
        Ok(await orchestrateur.ArborescenceAsync(projetId, ct));

    [HttpGet("{ecranId:guid}")]
    public async Task<ActionResult<FicheEcranDto>> Obtenir(Guid projetId, Guid ecranId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(projetId, ecranId, ct));

    [HttpPost]
    public async Task<ActionResult<FicheEcranDto>> Creer(Guid projetId, SaisieEcranDto dto, CancellationToken ct)
    {
        var fiche = await orchestrateur.CreerAsync(projetId, dto, ct);
        return Created($"{Base(projetId)}/{fiche.Ecran.Id}", fiche);
    }

    [HttpPut("{ecranId:guid}")]
    public async Task<ActionResult<FicheEcranDto>> Modifier(Guid projetId, Guid ecranId, SaisieEcranDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierAsync(projetId, ecranId, dto, ct));

    [HttpDelete("{ecranId:guid}")]
    public async Task<IActionResult> Supprimer(Guid projetId, Guid ecranId, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(projetId, ecranId, ct);
        return NoContent();
    }

    [HttpPost("{ecranId:guid}/champs")]
    public async Task<ActionResult<FicheEcranDto>> AjouterChamp(Guid projetId, Guid ecranId, SaisieChampEcranDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.AjouterChampAsync(projetId, ecranId, dto, ct));

    [HttpPut("{ecranId:guid}/champs/{champId:guid}")]
    public async Task<ActionResult<FicheEcranDto>> ModifierChamp(Guid projetId, Guid ecranId, Guid champId, SaisieChampEcranDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierChampAsync(projetId, ecranId, champId, dto, ct));

    [HttpDelete("{ecranId:guid}/champs/{champId:guid}")]
    public async Task<ActionResult<FicheEcranDto>> SupprimerChamp(Guid projetId, Guid ecranId, Guid champId, CancellationToken ct) =>
        Ok(await orchestrateur.SupprimerChampAsync(projetId, ecranId, champId, ct));

    /// <summary>Réordonnancement atomique : tous les champs, une fois chacun (sinon 422) ; ordre dense 1..n.</summary>
    [HttpPut("{ecranId:guid}/champs/ordre")]
    public async Task<ActionResult<FicheEcranDto>> ReordonnerChamps(Guid projetId, Guid ecranId, ReordonnerChampsDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ReordonnerChampsAsync(projetId, ecranId, dto, ct));

    /// <summary>Un champ par attribut de l'entité du modèle (ordre du modèle, contraintes héritées) ; idempotent.</summary>
    [HttpPost("{ecranId:guid}/champs/depuis-entite/{entiteId:guid}")]
    public async Task<ActionResult<FicheEcranDto>> CreerChampsDepuisEntite(Guid projetId, Guid ecranId, Guid entiteId, CancellationToken ct) =>
        Ok(await orchestrateur.CreerChampsDepuisEntiteAsync(projetId, ecranId, entiteId, ct));

    [HttpPost("{ecranId:guid}/actions")]
    public async Task<ActionResult<FicheEcranDto>> AjouterAction(Guid projetId, Guid ecranId, SaisieActionEcranDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.AjouterActionAsync(projetId, ecranId, dto, ct));

    [HttpPut("{ecranId:guid}/actions/{actionId:guid}")]
    public async Task<ActionResult<FicheEcranDto>> ModifierAction(Guid projetId, Guid ecranId, Guid actionId, SaisieActionEcranDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.ModifierActionAsync(projetId, ecranId, actionId, dto, ct));

    [HttpDelete("{ecranId:guid}/actions/{actionId:guid}")]
    public async Task<ActionResult<FicheEcranDto>> SupprimerAction(Guid projetId, Guid ecranId, Guid actionId, CancellationToken ct) =>
        Ok(await orchestrateur.SupprimerActionAsync(projetId, ecranId, actionId, ct));
}
