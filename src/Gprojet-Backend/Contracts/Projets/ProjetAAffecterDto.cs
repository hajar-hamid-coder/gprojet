namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Projet de la file d'affectation ; <see cref="Affectation"/> est l'affectation en attente (null dans « à affecter »).</summary>
public sealed record ProjetAAffecterDto(ProjetResumeDto Projet, AffectationDto? Affectation);
