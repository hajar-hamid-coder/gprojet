namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Vélocité du projet : un point par sprint clôturé (par numéro) ; <see cref="Moyenne"/> porte sur les trois derniers (0 s'il n'y en a aucun).</summary>
public sealed record VelociteDto(IReadOnlyList<VelociteSprintDto> Sprints, decimal Moyenne);
