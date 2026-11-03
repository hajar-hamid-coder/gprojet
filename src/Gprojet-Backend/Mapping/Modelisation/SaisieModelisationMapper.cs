using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Common.Modelisation;
using Gprojet.Backend.Entities.Modelisation;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Modelisation;

/// <summary>
/// DTO de saisie vers entités du métamodèle : copie les champs saisis sur une entité neuve ou déjà suivie. Les identifiants, les clés
/// de parent et le jeton de concurrence (<c>Version</c>, appliqué par le repository) ne sont jamais copiés ici.
/// </summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Source, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class SaisieModelisationMapper
{
    [MapperIgnoreSource(nameof(SaisieModeleDto.Version))]
    public static partial void Appliquer(SaisieModeleDto source, ModeleDomaine cible);

    [MapperIgnoreSource(nameof(SaisieModuleDto.Version))]
    public static partial void Appliquer(SaisieModuleDto source, Module cible);

    [MapperIgnoreSource(nameof(SaisieEnumerationDto.Version))]
    public static partial void Appliquer(SaisieEnumerationDto source, Enumeration cible);

    [MapperIgnoreSource(nameof(SaisieValeurEnumerationDto.Version))]
    public static partial void Appliquer(SaisieValeurEnumerationDto source, ValeurEnumeration cible);

    [MapperIgnoreSource(nameof(SaisieEntiteDto.Version))]
    public static partial void Appliquer(SaisieEntiteDto source, Entite cible);

    [MapperIgnoreSource(nameof(SaisieAttributDto.Version))]
    public static partial void Appliquer(SaisieAttributDto source, Attribut cible);

    [MapperIgnoreSource(nameof(SaisieAssociationDto.Version))]
    public static partial void Appliquer(SaisieAssociationDto source, Association cible);

    [MapperIgnoreSource(nameof(SaisiePatteDto.Version))]
    public static partial void Appliquer(SaisiePatteDto source, Patte cible);

    [MapperIgnoreSource(nameof(SaisieIndexDto.Version))]
    public static partial void Appliquer(SaisieIndexDto source, IndexEntite cible);

    [MapperIgnoreSource(nameof(SaisieIndexAttributDto.Version))]
    public static partial void Appliquer(SaisieIndexAttributDto source, IndexAttribut cible);

    [MapperIgnoreSource(nameof(SaisieMethodeDto.Version))]
    public static partial void Appliquer(SaisieMethodeDto source, Methode cible);

    [MapperIgnoreSource(nameof(SaisieParametreMethodeDto.Version))]
    public static partial void Appliquer(SaisieParametreMethodeDto source, ParametreMethode cible);

    [MapperIgnoreSource(nameof(SaisieDiagrammeDto.Version))]
    [MapperIgnoreSource(nameof(SaisieDiagrammeDto.Langage))]
    [MapperIgnoreSource(nameof(SaisieDiagrammeDto.Liens))]
    [MapPropertyFromSource(nameof(Diagramme.Contenu), Use = nameof(ContenuDe))]
    public static partial void Appliquer(SaisieDiagrammeDto source, Diagramme cible);

    /// <summary>Diagramme documentaire : langage (Mermaid par défaut) et liens en jsonb ; MCD / classes : rien.</summary>
    private static string? ContenuDe(SaisieDiagrammeDto s) =>
        s.Type is TypeDiagrammeDto.Mcd or TypeDiagrammeDto.Classes
            ? null
            : new ContenuDiagramme(
                s.Langage is { } l ? Enum.Parse<LangageDiagramme>(l.ToString()) : LangageDiagramme.Mermaid,
                [.. (s.Liens ?? []).Select(c => new CibleLienDiagramme(Enum.Parse<TypeCibleLienDiagramme>(c.Type.ToString()), c.Id))]).Ecrire();

    public static partial void Appliquer(SaisieElementDiagrammeDto source, ElementDiagramme cible);

    [MapperIgnoreSource(nameof(PositionElementDto.Version))]
    public static partial void Appliquer(PositionElementDto source, ElementDiagramme cible);
}
