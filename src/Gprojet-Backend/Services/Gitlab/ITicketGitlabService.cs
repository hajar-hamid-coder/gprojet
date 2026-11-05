using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Gitlab;

/// <summary>
/// Vues GitLab d'un ticket, dans le dépôt lié au projet (Backend, à défaut Frontend puis Infra). Le projet doit avoir été chargé avec son équipe.
/// Les branches du ticket sont celles nommées <c>feature/&lt;numéro&gt;-…</c>.
/// </summary>
public interface ITicketGitlabService
{
    /// <summary>Lecture : GitLab non configuré ou aucun dépôt lié donnent un état, pas une erreur. Au plus 5 branches, 20 commits.</summary>
    Task<CodeTicket> ConsulterAsync(Projet projet, Ticket ticket, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Crée la branche à partir de <c>main</c>. Droit d'écriture sur le ticket (403, 422 si projet clos) ; GitLab non configuré, sans dépôt : 422 ; branche existante : 409.</summary>
    Task<BrancheTicket> CreerBrancheAsync(Projet projet, Ticket ticket, Guid acteurId, DateOnly jour, CancellationToken ct = default);
}
