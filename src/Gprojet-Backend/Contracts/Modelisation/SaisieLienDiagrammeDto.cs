namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>
/// Lien tracé dans l'éditeur entre deux entités : crée en une transaction l'association, ses deux pattes (cardinalités choisies)
/// et son placement sur le diagramme en (<see cref="X"/>, <see cref="Y"/>).
/// </summary>
public sealed record SaisieLienDiagrammeDto(
    SaisieAssociationDto Association,
    SaisiePatteDto Source,
    SaisiePatteDto Cible,
    decimal X,
    decimal Y);
