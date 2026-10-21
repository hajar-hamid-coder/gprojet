using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Orchestration.Organisation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Organisation;

/// <summary>Organigramme. Lecture : tout utilisateur authentifié (limitée à son périmètre) ; écriture : politique Administration.</summary>
[ApiController]
[Route("api/organisation/entites")]
public sealed class EntitesController(OrganigrammeOrchestrator orchestrateur) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EntiteOrganisationnelleDto>>> Lister(CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EntiteOrganisationnelleDto>> Obtenir(Guid id, CancellationToken ct) =>
        await orchestrateur.ObtenirAsync(id, ct);

    [HttpPost]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<EntiteOrganisationnelleDto>> Creer(CreerEntiteDto dto, CancellationToken ct)
    {
        var cree = await orchestrateur.CreerAsync(dto, ct);
        return CreatedAtAction(nameof(Obtenir), new { id = cree.Id }, cree);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<EntiteOrganisationnelleDto>> Modifier(Guid id, ModifierEntiteDto dto, CancellationToken ct) =>
        await orchestrateur.ModifierAsync(id, dto, ct);

    [HttpPost("{id:guid}/deplacer")]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<EntiteOrganisationnelleDto>> Deplacer(Guid id, DeplacerEntiteDto dto, CancellationToken ct) =>
        await orchestrateur.DeplacerAsync(id, dto, ct);

    [HttpPut("{id:guid}/responsable")]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<EntiteOrganisationnelleDto>> NommerResponsable(Guid id, NommerResponsableDto dto, CancellationToken ct) =>
        await orchestrateur.NommerResponsableAsync(id, dto, ct);

    [HttpPost("{id:guid}/desactiver")]
    [Authorize(Policy = RolesApplication.PolitiqueAdministration)]
    public async Task<ActionResult<EntiteOrganisationnelleDto>> Desactiver(Guid id, VersionEntiteDto dto, CancellationToken ct) =>
        await orchestrateur.DesactiverAsync(id, dto, ct);
}
