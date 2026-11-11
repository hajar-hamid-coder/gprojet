namespace Gprojet.Backend.Contracts.Conception;

/// <summary>Arborescence des écrans : regroupés par module fonctionnel (le schéma n'a pas de parent d'écran) ; les liens portent le parcours (actions de navigation).</summary>
public sealed record ArborescenceEcransDto(IReadOnlyList<ModuleEcransDto> Modules);
