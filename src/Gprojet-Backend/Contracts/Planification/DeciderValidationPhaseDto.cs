namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Décision sur le niveau en attente du tour courant ; un rejet exige un commentaire (motif).</summary>
public sealed record DeciderValidationPhaseDto(bool Approuver, string? Commentaire = null);
