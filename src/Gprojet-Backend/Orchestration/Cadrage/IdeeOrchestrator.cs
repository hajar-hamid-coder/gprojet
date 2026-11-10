using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Cadrage;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Entities.Cadrage;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Mapping.Cadrage;
using Gprojet.Backend.Mapping.Exigences;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Cadrage;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Cadrage;
using Gprojet.Backend.Services.Exigences;

namespace Gprojet.Backend.Orchestration.Cadrage;

/// <summary>Cas d'usage des idées de cadrage d'un projet. Projet hors périmètre ou idée absente : 404.</summary>
public sealed class IdeeOrchestrator(
    IProjetRepository projets,
    IIdeeRepository idees,
    IIdeeService service,
    IExigenceService conversion,
    IPerimetreCourant perimetre,
    IHorloge horloge,
    IUnitOfWork unite,
    IValidator<SaisieIdeeDto> validateur,
    IValidator<SaisieScoringIdeeDto> validateurScoring,
    IValidator<ConvertirEnExigenceDto> validateurConversion)
{
    public async Task<IReadOnlyList<IdeeDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw Introuvable();
        }

        return [.. (await idees.ListerAsync(projetId, ct)).Select(Vue)];
    }

    public async Task<IdeeDto> CreerAsync(Guid projetId, SaisieIdeeDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var idee = Saisir(dto);
        Idee? vue = null;
        await EcrireAsync(projetId, async (projet, p, c) =>
        {
            await service.CreerAsync(projet, idee, p.AgentId, horloge.Aujourdhui, c);
            await unite.CommitAsync(c);
            vue = await idees.ObtenirAsync(projetId, idee.Id, c);
        }, ct);
        return Vue(vue!);
    }

    public async Task<IdeeDto> ModifierAsync(Guid projetId, Guid ideeId, SaisieIdeeDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        Idee? existante = null;
        await EcrireAsync(projetId, async (projet, p, c) =>
        {
            existante = await idees.ObtenirAsync(projetId, ideeId, c) ?? throw IdeeIntrouvable();
            await service.ModifierAsync(projet, existante, Saisir(dto), p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return Vue(existante!);
    }

    public Task SupprimerAsync(Guid projetId, Guid ideeId, CancellationToken ct = default) =>
        EcrireAsync(projetId, async (projet, p, c) =>
            await service.SupprimerAsync(projet, await idees.ObtenirAsync(projetId, ideeId, c) ?? throw IdeeIntrouvable(), p.AgentId, horloge.Aujourdhui, c), ct);

    public async Task<IdeeDto> NoterAsync(Guid projetId, Guid ideeId, SaisieScoringIdeeDto dto, CancellationToken ct = default)
    {
        await validateurScoring.ValidateAndThrowAsync(dto, ct);
        Idee? existante = null;
        await EcrireAsync(projetId, async (projet, p, c) =>
        {
            existante = await idees.ObtenirAsync(projetId, ideeId, c) ?? throw IdeeIntrouvable();
            await service.NoterAsync(projet, existante,
                new Idee { Reach = dto.Reach, Impact = dto.Impact, Confiance = dto.Confiance, Valeur = dto.Valeur, Effort = dto.Effort }, p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return Vue(existante!);
    }

    /// <summary>Classement des idées visibles du projet par la méthode (<see cref="MethodesClassement"/>) ; méthode inconnue : 400.</summary>
    public async Task<IReadOnlyList<ClassementIdeeDto>> ClasserAsync(Guid projetId, string? methode, CancellationToken ct = default)
    {
        var m = (methode ?? MethodesClassement.Rice).Trim().ToLowerInvariant() switch
        {
            MethodesClassement.Rice => MethodeClassement.Rice,
            MethodesClassement.ValeurEffort => MethodeClassement.ValeurEffort,
            _ => throw new RequeteInvalideException($"Méthode de classement inconnue (attendu : {MethodesClassement.Rice} ou {MethodesClassement.ValeurEffort})."),
        };
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw Introuvable();
        }

        var classement = Priorisation.Classer(await idees.ListerAsync(projetId, ct), m);
        return [.. classement.Select(c => new ClassementIdeeDto(c.Rang, c.Score, Vue(c.Idee)))];
    }

    public async Task<ExigenceDto> ConvertirEnExigenceAsync(Guid projetId, Guid ideeId, ConvertirEnExigenceDto dto, CancellationToken ct = default)
    {
        await validateurConversion.ValidateAndThrowAsync(dto, ct);
        Entities.Exigences.Exigence? exigence = null;
        await EcrireAsync(projetId, async (projet, p, c) =>
            exigence = await conversion.ConvertirIdeeAsync(projet, await idees.ObtenirAsync(projetId, ideeId, c) ?? throw IdeeIntrouvable(),
                ExigenceMapper.VersEntite(dto.TypeExigence), ExigenceMapper.VersEntite(dto.Priorite), p.AgentId, horloge.Aujourdhui, c), ct);
        return ExigenceMapper.VersDto(exigence!);
    }

    private async Task EcrireAsync(Guid projetId, Func<Projet, Perimetre, CancellationToken, Task> operation, CancellationToken ct)
    {
        var p = await perimetre.ObtenirAsync(ct);
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            var projet = await projets.ObtenirPourSuiviAsync(projetId, p, c) ?? throw Introuvable();
            await operation(projet, p, c);
            await unite.CommitAsync(c);
        }, ct);
    }

    private static IdeeDto Vue(Idee i) => CadrageMapper.VersDto(i) with { Auteur = i.Auteur is { } a ? $"{a.Prenom} {a.Nom}" : null };

    private static Idee Saisir(SaisieIdeeDto d) => new()
    {
        Titre = d.Titre.Trim(),
        Contexte = Nettoye(d.Contexte),
        Problematique = Nettoye(d.Problematique),
        Objectifs = Nettoye(d.Objectifs),
        Beneficiaires = Nettoye(d.Beneficiaires),
        ContraintesReglementaires = Nettoye(d.ContraintesReglementaires),
        Statut = CadrageMapper.VersEntite(d.Statut),
        Valeur = d.Valeur,
        Effort = d.Effort,
    };

    private static string? Nettoye(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

    private static IntrouvableException Introuvable() => new("Projet introuvable.");

    private static IntrouvableException IdeeIntrouvable() => new("Idée introuvable.");
}
