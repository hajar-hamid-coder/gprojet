using System.Text.Json;
using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Webhooks;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Mapping.Commun;
using Gprojet.Backend.Orchestration.Exigences;
using Gprojet.Backend.Repositories.Commun;
using Gprojet.Backend.Services.Commun;

namespace Gprojet.Backend.Orchestration.Commun;

/// <summary>
/// Webhooks sortants d'un projet (P16-T05). Gestion : projet hors périmètre ou webhook d'un autre projet = 404, droits : <see cref="IWebhookService"/>.
/// <see cref="DiffuserAsync"/> (appelé après validation du cas d'usage) ne dépose que dans la file : la charge utile ne porte que des identifiants
/// (le destinataire relit le détail par l'API, donc dans le périmètre de son propre jeton) et ne concerne que les webhooks du projet de l'événement.
/// </summary>
public sealed class WebhookOrchestrator(
    AccesProjet acces, IWebhookRepository webhooks, IWebhookService service, IFileWebhooks file, IHorloge horloge, IValidator<SaisieWebhookDto> validateur)
{
    public async Task<IReadOnlyList<WebhookDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return [.. (await webhooks.ListerAsync(projetId, ct)).Select(WebhookMapper.VersDto)];
    }

    public async Task<WebhookCreeDto> CreerAsync(Guid projetId, SaisieWebhookDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var webhook = WebhookMapper.VersEntite(dto);
        var secret = string.Empty;
        await acces.EcrireAsync(projetId, async (projet, p, c) => secret = await service.CreerAsync(projet, webhook, p.AgentId, horloge.Aujourdhui, c), ct);
        return new WebhookCreeDto(WebhookMapper.VersDto(webhook), secret);
    }

    public async Task<WebhookDto> ModifierAsync(Guid projetId, Guid webhookId, SaisieWebhookDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        WebhookSortant? webhook = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            webhook = await WebhookAsync(projetId, webhookId, c);
            await service.ModifierAsync(projet, webhook, WebhookMapper.VersEntite(dto), p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return WebhookMapper.VersDto(webhook!);
    }

    public Task SupprimerAsync(Guid projetId, Guid webhookId, CancellationToken ct = default) =>
        acces.EcrireAsync(projetId, async (projet, p, c) =>
            await service.SupprimerAsync(projet, await WebhookAsync(projetId, webhookId, c), p.AgentId, horloge.Aujourdhui, c), ct);

    /// <summary>Dépose une livraison par webhook actif du projet abonné à l'événement (lecture technique, hors requête utilisateur : le projet vient de l'événement).</summary>
    public async Task DiffuserAsync(EvenementWebhook evenement, Guid projetId, object donnees, CancellationToken ct = default)
    {
        var code = ValeurEnumSql.VersSql(evenement);
        foreach (var w in await webhooks.ListerActifsAsync(projetId, code, ct))
        {
            var id = Guid.CreateVersion7();
            var corps = JsonSerializer.Serialize(new { id, evenement = code, projetId, date = horloge.Maintenant, donnees });
            file.Enfiler(new LivraisonWebhook(id, w.Id, w.Url, w.Secret, code, corps));
        }
    }

    private async Task<WebhookSortant> WebhookAsync(Guid projetId, Guid webhookId, CancellationToken ct) =>
        await webhooks.ObtenirAsync(projetId, webhookId, ct) ?? throw new IntrouvableException("Webhook introuvable.");
}
