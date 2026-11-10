using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Mapping.Exigences;
using Gprojet.Backend.Repositories.Exigences;
using Gprojet.Backend.Services.Exigences;

namespace Gprojet.Backend.Orchestration.Exigences;

/// <summary>Cas d'usage des user stories et de leurs critères d'acceptation. Projet hors périmètre, story ou critère absent : 404.</summary>
public sealed class UserStoryOrchestrator(
    AccesProjet acces,
    IUserStoryRepository stories,
    IUserStoryService service,
    IHorloge horloge,
    IValidator<SaisieUserStoryDto> validateur,
    IValidator<SaisieCritereAcceptationDto> validateurCritere)
{
    public async Task<IReadOnlyList<UserStoryDto>> ListerAsync(Guid projetId, Guid? exigenceId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var liste = await stories.ListerAsync(projetId, exigenceId, ct);
        var criteres = (await stories.ListerCriteresAsync([.. liste.Select(s => s.Id)], ct)).ToLookup(c => c.UserStoryId);
        return [.. liste.Select(s => Vue(s, criteres[s.Id]))];
    }

    public async Task<UserStoryDto> ObtenirAsync(Guid projetId, Guid storyId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return await VueAsync(await stories.ObtenirAsync(projetId, storyId, ct) ?? throw Introuvable(), ct);
    }

    public async Task<UserStoryDto> CreerAsync(Guid projetId, SaisieUserStoryDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var story = Saisir(dto);
        await acces.EcrireAsync(projetId, async (projet, p, c) => await service.AjouterAsync(projet, story, p.AgentId, horloge.Aujourdhui, c), ct);
        return Vue(story, []);
    }

    public async Task<UserStoryDto> ModifierAsync(Guid projetId, Guid storyId, SaisieUserStoryDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        UserStory? story = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            story = await stories.ObtenirAsync(projetId, storyId, c) ?? throw Introuvable();
            await service.ModifierAsync(projet, story, Saisir(dto), p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return await VueAsync(story!, ct);
    }

    public Task SupprimerAsync(Guid projetId, Guid storyId, CancellationToken ct = default) =>
        acces.EcrireAsync(projetId, async (projet, p, c) =>
            await service.SupprimerAsync(projet, await stories.ObtenirAsync(projetId, storyId, c) ?? throw Introuvable(), p.AgentId, horloge.Aujourdhui, c), ct);

    public async Task<UserStoryDto> AjouterCritereAsync(Guid projetId, Guid storyId, SaisieCritereAcceptationDto dto, CancellationToken ct = default)
    {
        await validateurCritere.ValidateAndThrowAsync(dto, ct);
        UserStory? story = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            story = await stories.ObtenirAsync(projetId, storyId, c) ?? throw Introuvable();
            await service.AjouterCritereAsync(projet, story, SaisirCritere(dto), p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return await VueAsync(story!, ct);
    }

    public async Task<UserStoryDto> ModifierCritereAsync(Guid projetId, Guid storyId, Guid critereId, SaisieCritereAcceptationDto dto, CancellationToken ct = default)
    {
        await validateurCritere.ValidateAndThrowAsync(dto, ct);
        UserStory? story = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            story = await stories.ObtenirAsync(projetId, storyId, c) ?? throw Introuvable();
            var critere = await stories.ObtenirCritereAsync(storyId, critereId, c) ?? throw new IntrouvableException("Critère introuvable.");
            await service.ModifierCritereAsync(projet, critere, SaisirCritere(dto), p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return await VueAsync(story!, ct);
    }

    public async Task<UserStoryDto> SupprimerCritereAsync(Guid projetId, Guid storyId, Guid critereId, CancellationToken ct = default)
    {
        UserStory? story = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            story = await stories.ObtenirAsync(projetId, storyId, c) ?? throw Introuvable();
            var critere = await stories.ObtenirCritereAsync(storyId, critereId, c) ?? throw new IntrouvableException("Critère introuvable.");
            await service.SupprimerCritereAsync(projet, critere, p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return await VueAsync(story!, ct);
    }

    private async Task<UserStoryDto> VueAsync(UserStory story, CancellationToken ct) =>
        Vue(story, await stories.ListerCriteresAsync([story.Id], ct));

    private static UserStoryDto Vue(UserStory s, IEnumerable<CritereAcceptation> criteres) =>
        new(s.Id, s.ProjetId, s.Numero, s.ExigenceId, s.EnTantQue, s.JeVeux, s.AfinDe, ExigenceMapper.VersDto(s.Priorite), ExigenceMapper.VersDto(s.Statut), [.. criteres.Select(ExigenceMapper.VersDto)]);

    private static UserStory Saisir(SaisieUserStoryDto d) => new()
    {
        EnTantQue = d.EnTantQue.Trim(),
        JeVeux = d.JeVeux.Trim(),
        AfinDe = string.IsNullOrWhiteSpace(d.AfinDe) ? null : d.AfinDe.Trim(),
        ExigenceId = d.ExigenceId,
        Priorite = ExigenceMapper.VersEntite(d.Priorite),
        Statut = ExigenceMapper.VersEntite(d.Statut),
    };

    private static CritereAcceptation SaisirCritere(SaisieCritereAcceptationDto d) => new()
    {
        EtantDonne = d.EtantDonne.Trim(),
        Quand = d.Quand.Trim(),
        Alors = d.Alors.Trim(),
    };

    private static IntrouvableException Introuvable() => new("User story introuvable.");
}
