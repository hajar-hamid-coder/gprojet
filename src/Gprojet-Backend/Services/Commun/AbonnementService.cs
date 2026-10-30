using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Repositories.Commun;

namespace Gprojet.Backend.Services.Commun;

public sealed class AbonnementService(IAbonnementRepository abonnements, ICommentaireRepository cibles) : IAbonnementService
{
    public async Task AbonnerAsync(TypeCibleCommentaire type, Guid cibleId, Perimetre perimetre, CancellationToken ct = default)
    {
        // Même contrôle de périmètre que les commentaires : absent et hors périmètre sont indiscernables.
        _ = await cibles.ProjetIdDeLaCibleAsync(type, cibleId, perimetre, ct) ?? throw new IntrouvableException("Élément introuvable.");
        if (await abonnements.ObtenirAsync(perimetre.AgentId, type, cibleId, ct) is null)
        {
            abonnements.Ajouter(new Abonnement { AgentId = perimetre.AgentId, TypeCible = type, CibleId = cibleId });
        }
    }

    public async Task DesabonnerAsync(Guid agentId, TypeCibleCommentaire type, Guid cibleId, CancellationToken ct = default)
    {
        if (await abonnements.ObtenirAsync(agentId, type, cibleId, ct) is { } existant)
        {
            abonnements.Supprimer(existant);
        }
    }

    public Task<IReadOnlyList<Abonnement>> ListerAsync(Guid agentId, CancellationToken ct = default) => abonnements.ListerDeAgentAsync(agentId, ct);
}
