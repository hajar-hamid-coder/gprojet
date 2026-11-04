namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Template effectif d'un projet : la définition retenue (<see cref="DefinitionTemplate.Origine"/>), s'il existe un template embarqué de même nom
/// (<see cref="Embarque"/>), et la version métier et le jeton de concurrence de la ligne en base qui l'emporte (0 si embarqué).
/// </summary>
public sealed record TemplateEffectif(DefinitionTemplate Definition, bool Embarque, int Version, uint Jeton);
