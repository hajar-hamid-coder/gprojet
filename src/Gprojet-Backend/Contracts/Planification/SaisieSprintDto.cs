namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Création ou modification d'un sprint (phase, dates et nom ; la phase et les dates ne changent plus une fois le sprint démarré).</summary>
public sealed record SaisieSprintDto(Guid PhaseId, string Nom, DateOnly DateDebut, DateOnly DateFin, string? Objectif = null);
