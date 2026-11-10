using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Mapping.Exigences;
using Gprojet.Backend.Repositories.Exigences;
using Gprojet.Backend.Services.Exigences;

namespace Gprojet.Backend.Orchestration.Exigences;

/// <summary>Cas d'usage des règles de gestion (RG-nnn) et du glossaire d'un projet. Projet hors périmètre, règle ou terme absent : 404.</summary>
public sealed class ReferentielExigencesOrchestrator(
    AccesProjet acces,
    IRegleGestionRepository regles,
    ITermeGlossaireRepository glossaire,
    IReferentielExigencesService service,
    IHorloge horloge,
    IValidator<SaisieRegleGestionDto> validateurRegle,
    IValidator<SaisieTermeGlossaireDto> validateurTerme)
{
    public async Task<IReadOnlyList<RegleGestionDto>> ListerReglesAsync(Guid projetId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return [.. (await regles.ListerAsync(projetId, ct)).Select(ExigenceMapper.VersDto)];
    }

    public async Task<RegleGestionDto> CreerRegleAsync(Guid projetId, SaisieRegleGestionDto dto, CancellationToken ct = default)
    {
        await validateurRegle.ValidateAndThrowAsync(dto, ct);
        var regle = new RegleGestion { Titre = dto.Titre.Trim(), Description = dto.Description.Trim() };
        await acces.EcrireAsync(projetId, async (projet, p, c) => await service.AjouterRegleAsync(projet, regle, p.AgentId, horloge.Aujourdhui, c), ct);
        return ExigenceMapper.VersDto(regle);
    }

    public async Task<RegleGestionDto> ModifierRegleAsync(Guid projetId, Guid regleId, SaisieRegleGestionDto dto, CancellationToken ct = default)
    {
        await validateurRegle.ValidateAndThrowAsync(dto, ct);
        RegleGestion? regle = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            regle = await regles.ObtenirAsync(projetId, regleId, c) ?? throw new IntrouvableException("Règle de gestion introuvable.");
            await service.ModifierRegleAsync(projet, regle, new RegleGestion { Titre = dto.Titre.Trim(), Description = dto.Description.Trim() }, p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return ExigenceMapper.VersDto(regle!);
    }

    public Task SupprimerRegleAsync(Guid projetId, Guid regleId, CancellationToken ct = default) =>
        acces.EcrireAsync(projetId, async (projet, p, c) =>
            await service.SupprimerRegleAsync(projet, await regles.ObtenirAsync(projetId, regleId, c) ?? throw new IntrouvableException("Règle de gestion introuvable."), p.AgentId, horloge.Aujourdhui, c), ct);

    public async Task<IReadOnlyList<TermeGlossaireDto>> ListerTermesAsync(Guid projetId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return [.. (await glossaire.ListerAsync(projetId, ct)).Select(ExigenceMapper.VersDto)];
    }

    public async Task<TermeGlossaireDto> CreerTermeAsync(Guid projetId, SaisieTermeGlossaireDto dto, CancellationToken ct = default)
    {
        await validateurTerme.ValidateAndThrowAsync(dto, ct);
        var terme = SaisirTerme(dto);
        await acces.EcrireAsync(projetId, async (projet, p, c) => await service.AjouterTermeAsync(projet, terme, p.AgentId, horloge.Aujourdhui, c), ct);
        return ExigenceMapper.VersDto(terme);
    }

    public async Task<TermeGlossaireDto> ModifierTermeAsync(Guid projetId, Guid termeId, SaisieTermeGlossaireDto dto, CancellationToken ct = default)
    {
        await validateurTerme.ValidateAndThrowAsync(dto, ct);
        TermeGlossaire? terme = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            terme = await glossaire.ObtenirAsync(projetId, termeId, c) ?? throw new IntrouvableException("Terme introuvable.");
            await service.ModifierTermeAsync(projet, terme, SaisirTerme(dto), p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return ExigenceMapper.VersDto(terme!);
    }

    public Task SupprimerTermeAsync(Guid projetId, Guid termeId, CancellationToken ct = default) =>
        acces.EcrireAsync(projetId, async (projet, p, c) =>
            await service.SupprimerTermeAsync(projet, await glossaire.ObtenirAsync(projetId, termeId, c) ?? throw new IntrouvableException("Terme introuvable."), p.AgentId, horloge.Aujourdhui, c), ct);

    private static TermeGlossaire SaisirTerme(SaisieTermeGlossaireDto d) => new()
    {
        Terme = d.Terme.Trim(),
        Definition = d.Definition.Trim(),
        Synonymes = string.IsNullOrWhiteSpace(d.Synonymes) ? null : d.Synonymes.Trim(),
    };
}
