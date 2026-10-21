using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Repositories.Organisation;

namespace Gprojet.Backend.Services.Organisation;

public sealed class AbsenceService(IAbsenceRepository absences) : IAbsenceService
{
    public async Task<Absence> DeclarerAsync(Agent agent, DateOnly debut, DateOnly fin, TypeAbsence type, bool demiJournee, string? commentaire, CancellationToken ct = default)
    {
        if (!agent.Actif)
        {
            throw new RequeteInvalideException("L'agent est inactif.");
        }

        // Pas de contrainte EXCLUDE en base : le chevauchement est refusé ici pour ne jamais compter deux fois un jour.
        if ((await absences.ListerAsync(agent.Id, debut, fin, ct)).Count > 0)
        {
            throw new ConflitException("Une absence existe déjà sur tout ou partie de cette période.");
        }

        var absence = new Absence { AgentId = agent.Id, DateDebut = debut, DateFin = fin, Type = type, DemiJournee = demiJournee, Commentaire = commentaire };
        absences.Ajouter(absence);
        return absence;
    }
}
