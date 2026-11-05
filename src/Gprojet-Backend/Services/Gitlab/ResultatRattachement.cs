namespace Gprojet.Backend.Services.Gitlab;

/// <summary>Effet d'un élément GitLab sur un ticket (<paramref name="Transite"/> : le statut a changé, à notifier après le commit).</summary>
public sealed record ResultatRattachement(Guid ProjetId, Guid TicketId, bool LienCree, bool Transite);
