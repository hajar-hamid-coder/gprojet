namespace Gprojet.Backend.Contracts.Conception;

/// <summary>Fiche d'un écran : champs ordonnés (contraintes effectives) et actions. Elle alimente les templates de pages du générateur.</summary>
public sealed record FicheEcranDto(EcranDto Ecran, IReadOnlyList<ChampEcranDto> Champs, IReadOnlyList<ActionEcranDto> Actions);
