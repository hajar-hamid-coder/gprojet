using Gprojet.Backend.Contracts.Cadrage;
using Gprojet.Backend.Orchestration.Cadrage;
using Microsoft.AspNetCore.SignalR;

namespace Gprojet.Backend.Web.Hubs;

public sealed class CadrageDiffuseurSignalR(IHubContext<CadrageHub> hub) : ICadrageDiffuseur
{
    public Task DiffuserAsync(Guid sessionId, EvenementCadrageDto evenement, CancellationToken ct = default) =>
        hub.Clients.Group(CadrageHub.Groupe(sessionId)).SendAsync(CadrageHub.MethodeClient, evenement, ct);
}
