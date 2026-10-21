using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Mapping.Organisation;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Services.Organisation;

namespace Gprojet.Backend.Orchestration.Organisation;

/// <summary>
/// Cas d'usage des absences. Un agent gère les siennes ; un chef gère celles des agents de son périmètre
/// (lecture : agent hors périmètre = 404 ; écriture : 403).
/// </summary>
public sealed class AbsenceOrchestrator(
    IAbsenceRepository absences,
    IAgentRepository agents,
    IAbsenceService service,
    IPerimetreCourant perimetres,
    IHorloge horloge,
    IUnitOfWork unite,
    IValidator<DeclarerAbsenceDto> validateurDeclarer)
{
    /// <summary>Absences de l'agent (défaut : l'utilisateur) qui recoupent l'année civile <paramref name="annee"/> (défaut : l'année courante).</summary>
    public async Task<IReadOnlyList<AbsenceDto>> ListerAsync(Guid? agentId, int? annee, CancellationToken ct = default)
    {
        var an = annee ?? horloge.Aujourdhui.Year;
        if (an is < 2000 or > 2100)
        {
            throw new RequeteInvalideException("Année hors limites.");
        }

        var perimetre = await perimetres.ObtenirAsync(ct);
        var cible = agentId ?? perimetre.AgentId;
        if (cible != perimetre.AgentId)
        {
            var agent = await agents.ObtenirAsync(cible, ct);
            if (agent is null || !perimetre.Contient(agent.Entite.Chemin))
            {
                throw new IntrouvableException("Agent introuvable.");
            }
        }

        var liste = await absences.ListerAsync(cible, new DateOnly(an, 1, 1), new DateOnly(an, 12, 31), ct);
        return [.. liste.Select(AbsenceMapper.VersDto)];
    }

    public async Task<AbsenceDto> DeclarerAsync(DeclarerAbsenceDto dto, CancellationToken ct = default)
    {
        await validateurDeclarer.ValidateAndThrowAsync(dto, ct);
        var perimetre = await perimetres.ObtenirAsync(ct);
        var agent = await agents.ObtenirAsync(dto.AgentId ?? perimetre.AgentId, ct) ?? throw new RequeteInvalideException("Agent inconnu.");
        Verifier(agent, perimetre);

        Absence? creee = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            creee = await service.DeclarerAsync(agent, dto.DateDebut, dto.DateFin, AbsenceMapper.VersEntite(dto.Type), dto.DemiJournee, dto.Commentaire, c);
            await unite.CommitAsync(c);
        }, ct);
        return AbsenceMapper.VersDto(creee!);
    }

    public async Task SupprimerAsync(Guid id, CancellationToken ct = default)
    {
        var absence = await absences.ObtenirAsync(id, ct) ?? throw new IntrouvableException("Absence introuvable.");
        Verifier(absence.Agent, await perimetres.ObtenirAsync(ct));

        await unite.ExecuterDansTransactionAsync(async c =>
        {
            absences.Supprimer(absence);
            await unite.CommitAsync(c);
        }, ct);
    }

    private static void Verifier(Agent agent, Perimetre perimetre)
    {
        if (agent.Id != perimetre.AgentId && !perimetre.Contient(agent.Entite.Chemin))
        {
            throw new AccesRefuseException("L'agent est hors de votre périmètre.");
        }
    }
}
