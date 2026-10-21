using Gprojet.Backend.Common;

namespace Gprojet.Backend.Services.Organisation;

/// <summary>Calcul du rôle hiérarchique et du périmètre d'un agent à une date.</summary>
public interface IPerimetreService
{
    Task<Perimetre> CalculerAsync(Guid agentId, DateOnly jour, CancellationToken ct = default);
}
