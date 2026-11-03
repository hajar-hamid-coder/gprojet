using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Template prêt à rendre : <see cref="Nom"/> est la clé de surcharge, <see cref="CheminSortie"/> et <see cref="Contenu"/> sont des templates Scriban
/// rendus avec le même modèle (une fois par entité, par module ou pour le modèle selon <see cref="Portee"/>).
/// </summary>
public sealed record DefinitionTemplate(
    string Nom,
    CoucheTemplate Couche,
    PorteeTemplate Portee,
    string CheminSortie,
    string Contenu,
    OrigineTemplate Origine);
