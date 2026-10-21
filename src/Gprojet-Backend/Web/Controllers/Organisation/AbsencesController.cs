using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Orchestration.Organisation;
using Microsoft.AspNetCore.Mvc;

namespace Gprojet.Backend.Web.Controllers.Organisation;

/// <summary>Absences : chacun gère les siennes, un chef celles des agents de son périmètre.</summary>
[ApiController]
[Route("api/organisation/absences")]
public sealed class AbsencesController(AbsenceOrchestrator orchestrateur) : ControllerBase
{
    /// <summary>Types d'absence (CHECK de org.absence.type : pas de table de référence).</summary>
    [HttpGet("types")]
    public ActionResult<TypeAbsenceDto[]> Types() => Enum.GetValues<TypeAbsenceDto>();

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AbsenceDto>>> Lister([FromQuery] Guid? agentId, [FromQuery] int? annee, CancellationToken ct) =>
        Ok(await orchestrateur.ListerAsync(agentId, annee, ct));

    [HttpPost]
    public async Task<ActionResult<AbsenceDto>> Declarer(DeclarerAbsenceDto dto, CancellationToken ct)
    {
        var creee = await orchestrateur.DeclarerAsync(dto, ct);
        return Created($"/api/organisation/absences/{creee.Id}", creee);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Supprimer(Guid id, CancellationToken ct)
    {
        await orchestrateur.SupprimerAsync(id, ct);
        return NoContent();
    }
}
