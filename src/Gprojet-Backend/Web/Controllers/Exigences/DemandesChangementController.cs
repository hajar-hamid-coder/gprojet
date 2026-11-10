using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Orchestration.Exigences;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Exigences;

/// <summary>
/// Demandes de changement d'un projet (DC-nnn) : soumission, analyse d'impact (jours-homme), décision. Projet hors périmètre : 404 ; observateur : 403.
/// Décision réservée aux chefs, jamais le demandeur (403) ; déjà décidée : 409 ; non analysée : 422 ; rejet sans motif : 400.
/// L'acceptation crée la nouvelle version de l'exigence ciblée (l'ancienne reste consultable).
/// </summary>
[ApiController]
[Authorize(Policy = RolesApplication.PolitiquePeutVoirProjet)]
[Route("api/projets/{projetId:guid}/demandes-changement")]
public sealed class DemandesChangementController(DemandeChangementOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageDto<DemandeChangementDto>>> Lister(
        Guid projetId, [FromQuery] StatutDeDemandeChangement? statut, [FromQuery] int page = 1, [FromQuery] int taille = PageRequete.TailleParDefaut, CancellationToken ct = default) =>
        Ok(await orchestrateur.ListerAsync(projetId, statut, new PageRequete { Page = page, Taille = taille }, ct));

    [HttpGet("{demandeId:guid}")]
    public async Task<ActionResult<DemandeChangementDto>> Obtenir(Guid projetId, Guid demandeId, CancellationToken ct) =>
        Ok(await orchestrateur.ObtenirAsync(projetId, demandeId, ct));

    [HttpPost]
    public async Task<ActionResult<DemandeChangementDto>> Creer(Guid projetId, SaisieDemandeChangementDto dto, CancellationToken ct)
    {
        var demande = await orchestrateur.CreerAsync(projetId, dto, ct);
        return Created($"/api/projets/{projetId}/demandes-changement/{demande.Id}", demande);
    }

    [HttpPut("{demandeId:guid}/analyse")]
    public async Task<ActionResult<DemandeChangementDto>> Analyser(Guid projetId, Guid demandeId, AnalyseDemandeChangementDto dto, CancellationToken ct) =>
        Ok(await orchestrateur.AnalyserAsync(projetId, demandeId, dto, ct));

    [HttpPost("{demandeId:guid}/acceptation")]
    public async Task<ActionResult<DemandeChangementDto>> Accepter(Guid projetId, Guid demandeId, DecisionDemandeChangementDto? dto, CancellationToken ct) =>
        Ok(await orchestrateur.AccepterAsync(projetId, demandeId, dto, ct));

    [HttpPost("{demandeId:guid}/rejet")]
    public async Task<ActionResult<DemandeChangementDto>> Rejeter(Guid projetId, Guid demandeId, DecisionDemandeChangementDto? dto, CancellationToken ct) =>
        Ok(await orchestrateur.RejeterAsync(projetId, demandeId, dto, ct));
}
