using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Mapping.Commun;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Services.Commun;

namespace Gprojet.Backend.Orchestration.Commun;

/// <summary>Abonnements de l'agent courant. S'abonner à un élément hors périmètre ou inexistant = 404 ; les deux opérations sont idempotentes.</summary>
public sealed class AbonnementOrchestrator(IAbonnementService service, IPerimetreCourant perimetre, ICurrentUser utilisateur, IUnitOfWork unite)
{
    public async Task<IReadOnlyList<AbonnementDto>> ListerAsync(CancellationToken ct = default) =>
        [.. (await service.ListerAsync(utilisateur.Id, ct)).Select(AbonnementMapper.VersDto)];

    public async Task AbonnerAsync(TypeDeCibleCommentaire type, Guid cibleId, CancellationToken ct = default)
    {
        var visibles = await perimetre.ObtenirAsync(ct);
        await EcrireAsync(c => service.AbonnerAsync(CommentaireMapper.VersEntite(type), cibleId, visibles, c), ct);
    }

    public Task DesabonnerAsync(TypeDeCibleCommentaire type, Guid cibleId, CancellationToken ct = default) =>
        EcrireAsync(c => service.DesabonnerAsync(utilisateur.Id, CommentaireMapper.VersEntite(type), cibleId, c), ct);

    private Task EcrireAsync(Func<CancellationToken, Task> operation, CancellationToken ct) =>
        unite.ExecuterDansTransactionAsync(async c =>
        {
            await operation(c);
            await unite.CommitAsync(c);
        }, ct);
}
