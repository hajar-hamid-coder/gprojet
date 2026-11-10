using Gprojet.Backend.Contracts.Cadrage;

namespace Gprojet.Backend.Orchestration.Cadrage;

/// <summary>Diffuse un événement en temps réel aux participants d'une session (implémentée par le hub SignalR de la couche Web).</summary>
public interface ICadrageDiffuseur
{
    Task DiffuserAsync(Guid sessionId, EvenementCadrageDto evenement, CancellationToken ct = default);
}
