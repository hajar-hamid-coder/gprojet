using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Mapping.Exigences;
using Gprojet.Backend.Repositories.Exigences;
using Gprojet.Backend.Services.Exigences;

namespace Gprojet.Backend.Orchestration.Exigences;

/// <summary>
/// Cas d'usage des demandes de changement d'un projet. Projet hors périmètre ou demande absente : 404. La décision (acceptation ou rejet) est prise
/// sous verrou du projet : deux décisions simultanées se sérialisent, la seconde reçoit 409 ; l'acceptation crée la nouvelle version de l'exigence.
/// </summary>
public sealed class DemandeChangementOrchestrator(
    AccesProjet acces,
    IDemandeChangementRepository demandes,
    IDemandeChangementService service,
    IHorloge horloge,
    IValidator<SaisieDemandeChangementDto> validateur,
    IValidator<AnalyseDemandeChangementDto> validateurAnalyse,
    IValidator<DecisionDemandeChangementDto> validateurDecision)
{
    public async Task<PageDto<DemandeChangementDto>> ListerAsync(Guid projetId, StatutDeDemandeChangement? statut, PageRequete page, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var r = await demandes.ListerAsync(projetId, statut is { } s ? ExigenceMapper.VersEntite(s) : null, page, ct);
        return new PageDto<DemandeChangementDto>([.. r.Elements.Select(ExigenceMapper.VersDto)], r.Total, r.Page, r.Taille);
    }

    public async Task<DemandeChangementDto> ObtenirAsync(Guid projetId, Guid demandeId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return ExigenceMapper.VersDto(await demandes.ObtenirAsync(projetId, demandeId, ct) ?? throw Introuvable());
    }

    public async Task<DemandeChangementDto> CreerAsync(Guid projetId, SaisieDemandeChangementDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var demande = new DemandeChangement
        {
            Titre = dto.Titre.Trim(),
            Description = dto.Description.Trim(),
            ExigenceId = dto.ExigenceId,
            TitrePropose = string.IsNullOrWhiteSpace(dto.TitrePropose) ? null : dto.TitrePropose.Trim(),
            DescriptionProposee = string.IsNullOrWhiteSpace(dto.DescriptionProposee) ? null : dto.DescriptionProposee.Trim(),
        };
        await acces.EcrireAsync(projetId, async (projet, p, c) => await service.AjouterAsync(projet, demande, p.AgentId, horloge.Aujourdhui, c), ct);
        return ExigenceMapper.VersDto(demande);
    }

    public async Task<DemandeChangementDto> AnalyserAsync(Guid projetId, Guid demandeId, AnalyseDemandeChangementDto dto, CancellationToken ct = default)
    {
        await validateurAnalyse.ValidateAndThrowAsync(dto, ct);
        DemandeChangement? demande = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            demande = await demandes.ObtenirAsync(projetId, demandeId, c) ?? throw Introuvable();
            await service.AnalyserAsync(projet, demande, dto.AnalyseImpact.Trim(), dto.ImpactChargeJh, p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return ExigenceMapper.VersDto(demande!);
    }

    public async Task<DemandeChangementDto> AccepterAsync(Guid projetId, Guid demandeId, DecisionDemandeChangementDto? dto, CancellationToken ct = default)
    {
        dto ??= new DecisionDemandeChangementDto();
        await validateurDecision.ValidateAndThrowAsync(dto, ct);
        DemandeChangement? demande = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            demande = await demandes.ObtenirAsync(projetId, demandeId, c) ?? throw Introuvable();
            await service.AccepterAsync(projet, demande, dto.Motif, p, horloge.Maintenant, c);
        }, ct, verrou: true);
        return ExigenceMapper.VersDto(demande!);
    }

    public async Task<DemandeChangementDto> RejeterAsync(Guid projetId, Guid demandeId, DecisionDemandeChangementDto? dto, CancellationToken ct = default)
    {
        dto ??= new DecisionDemandeChangementDto();
        await validateurDecision.ValidateAndThrowAsync(dto, ct);
        DemandeChangement? demande = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            demande = await demandes.ObtenirAsync(projetId, demandeId, c) ?? throw Introuvable();
            service.Rejeter(demande, dto.Motif, p, horloge.Maintenant);
        }, ct, verrou: true);
        return ExigenceMapper.VersDto(demande!);
    }

    private static IntrouvableException Introuvable() => new("Demande de changement introuvable.");
}
