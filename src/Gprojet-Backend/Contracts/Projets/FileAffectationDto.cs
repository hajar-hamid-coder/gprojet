namespace Gprojet.Backend.Contracts.Projets;

/// <summary>File d'affectation de l'utilisateur courant : projets à accepter ou renvoyer, et projets qu'il doit affecter.</summary>
public sealed record FileAffectationDto(IReadOnlyList<ProjetAAffecterDto> AAccepter, IReadOnlyList<ProjetAAffecterDto> AAffecter);
