using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Services.Organisation;

public interface IAbsenceService
{
    /// <exception cref="Common.RequeteInvalideException">Agent inactif.</exception>
    /// <exception cref="Common.ConflitException">L'absence recoupe une absence existante de l'agent.</exception>
    Task<Absence> DeclarerAsync(Agent agent, DateOnly debut, DateOnly fin, TypeAbsence type, bool demiJournee, string? commentaire, CancellationToken ct = default);
}
