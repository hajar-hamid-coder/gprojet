using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Template prêt à rendre : <see cref="Nom"/> est la clé de surcharge, <see cref="CheminSortie"/> et <see cref="Contenu"/> sont des templates Scriban
/// rendus avec le même modèle (une fois par entité, par module ou pour le modèle selon <see cref="Portee"/>). <see cref="ParEnumeration"/> (portée
/// MODULE seulement) : rendu une fois par énumération du module, variable <c>enumeration</c> renseignée — un fichier par type (une énumération C#
/// ne peut pas être <c>partial</c>) ; notion propre aux templates embarqués, conservée par leurs surcharges en base (le schéma n'a que 3 portées).
/// <para><see cref="GenereUneSeuleFois"/> : fichier de socle créé à la première génération puis confié à l'équipe (solution, .csproj, Program.cs,
/// Dockerfile, CI, README…) ; une régénération ne doit jamais l'écraser s'il existe déjà. Faux : fichier régénéré à chaque fois (<c>*.g.cs</c>,
/// script SQL), qu'on ne modifie jamais à la main. Comme <see cref="ParEnumeration"/>, notion des templates embarqués conservée par leurs surcharges.</para>
/// </summary>
public sealed record DefinitionTemplate(
    string Nom,
    CoucheTemplate Couche,
    PorteeTemplate Portee,
    string CheminSortie,
    string Contenu,
    OrigineTemplate Origine,
    bool ParEnumeration = false,
    bool GenereUneSeuleFois = false);
