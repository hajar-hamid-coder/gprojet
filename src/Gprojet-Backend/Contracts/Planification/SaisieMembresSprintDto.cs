namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Équipe du sprint : remplace la liste existante.</summary>
public sealed record SaisieMembresSprintDto(IReadOnlyList<SaisieSprintMembreDto> Membres);
