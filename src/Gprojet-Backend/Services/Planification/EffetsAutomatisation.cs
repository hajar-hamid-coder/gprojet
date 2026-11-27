namespace Gprojet.Backend.Services.Planification;

/// <summary>Effets d'une règle appliquée : changement de statut (à re-publier, profondeur + 1), notifications et escalades (destinataires).</summary>
public sealed record EffetsAutomatisation(bool StatutModifie, IReadOnlyList<Guid> Notifies, IReadOnlyList<Guid> Escalades);
