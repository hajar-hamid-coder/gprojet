using Gprojet.Backend.Common;

namespace Gprojet.Backend.Services.Temps;

/// <summary>Plan de charge et taux d'occupation (H-122), en lecture seule, limité au périmètre hiérarchique de l'appelant.</summary>
public interface IPlanChargeService
{
    /// <summary>
    /// Lignes par agent ou par entité du niveau demandé, sous <paramref name="entiteId"/> si fournie. 403 si le périmètre est vide ;
    /// 404 si l'entité est hors périmètre ou inconnue. Le contrôle des dates est fait en amont.
    /// </summary>
    Task<IReadOnlyList<LignePlanCharge>> CalculerAsync(Perimetre perimetre, DateOnly debut, DateOnly fin, NiveauPlanCharge niveau, Guid? entiteId, CancellationToken ct = default);
}
