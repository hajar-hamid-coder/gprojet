using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Mapping.Commun;

public static class WebhookMapper
{
    /// <summary>Le secret n'est volontairement pas dans <see cref="WebhookDto"/>.</summary>
    public static WebhookDto VersDto(WebhookSortant w) =>
        new(w.Id, w.ProjetId, w.Nom, w.Url, [.. w.Evenements.Select(ValeurEnumSql.DepuisSql<EvenementWebhook>)], w.EstActif);

    /// <summary>Webhook porteur de la saisie (ni projet ni secret : posés par le service).</summary>
    public static WebhookSortant VersEntite(SaisieWebhookDto dto) => new()
    {
        Nom = dto.Nom.Trim(),
        Url = dto.Url.Trim(),
        Evenements = [.. dto.Evenements.Select(ValeurEnumSql.VersSql)],
        EstActif = dto.EstActif,
    };
}
