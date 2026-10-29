namespace Gprojet.Backend.Common;

/// <summary>
/// Phase ou tâche vue par la synthèse de charge (heures). Tâche : estimation, reste à faire et avancement tels que stockés ;
/// phase : seuls l'id et le libellé sont renseignés (le service agrège ses tâches).
/// </summary>
public sealed record ChargeElement(Guid Id, Guid? ParentId, string Libelle, decimal? EstimeH, decimal? ResteH, decimal AvancementPct, decimal ConsommeH);
