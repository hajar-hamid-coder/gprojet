using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Repositories.Organisation;

/// <summary>Repository de l'agrégat Absence.</summary>
public interface IAbsenceRepository
{
    /// <summary>Absence avec l'agent et son entité (pour le contrôle de périmètre), sinon null.</summary>
    Task<Absence?> ObtenirAsync(Guid id, CancellationToken ct = default);

    /// <summary>Absences de l'agent qui recoupent [debut, fin] (bornes incluses), par date de début.</summary>
    Task<IReadOnlyList<Absence>> ListerAsync(Guid agentId, DateOnly debut, DateOnly fin, CancellationToken ct = default);

    void Ajouter(Absence absence);

    void Supprimer(Absence absence);
}
