using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Common.Modelisation;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Modelisation;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Modelisation;

/// <summary>Entités du métamodèle vers DTO de lecture (le jeton de concurrence <c>VersionLigne</c> devient <c>Version</c>).</summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class ModelisationMapper
{
    [MapProperty(nameof(ModeleDomaine.Version), nameof(ModeleDto.NumeroVersion))]
    [MapProperty(nameof(ModeleDomaine.VersionLigne), nameof(ModeleDto.Version))]
    public static partial ModeleDto VersDto(ModeleDomaine modele);

    [MapProperty(nameof(Module.VersionLigne), nameof(ModuleDto.Version))]
    public static partial ModuleDto VersDto(Module module);

    [MapProperty(nameof(Enumeration.VersionLigne), nameof(EnumerationDto.Version))]
    [MapProperty(nameof(Enumeration.ValeurEnumerations), nameof(EnumerationDto.Valeurs))]
    public static partial EnumerationDto VersDto(Enumeration enumeration);

    [MapProperty(nameof(ValeurEnumeration.VersionLigne), nameof(ValeurEnumerationDto.Version))]
    public static partial ValeurEnumerationDto VersDto(ValeurEnumeration valeur);

    [MapProperty(nameof(Entite.VersionLigne), nameof(EntiteDto.Version))]
    public static partial EntiteDto VersDto(Entite entite);

    [MapProperty(nameof(Attribut.VersionLigne), nameof(AttributDto.Version))]
    public static partial AttributDto VersDto(Attribut attribut);

    [MapProperty(nameof(Association.VersionLigne), nameof(AssociationDto.Version))]
    public static partial AssociationDto VersDto(Association association);

    [MapProperty(nameof(Patte.VersionLigne), nameof(PatteDto.Version))]
    public static partial PatteDto VersDto(Patte patte);

    [MapProperty(nameof(IndexEntite.VersionLigne), nameof(IndexDto.Version))]
    [MapProperty(nameof(IndexEntite.IndexAttributs), nameof(IndexDto.Attributs))]
    public static partial IndexDto VersDto(IndexEntite index);

    [MapProperty(nameof(IndexAttribut.VersionLigne), nameof(IndexAttributDto.Version))]
    public static partial IndexAttributDto VersDto(IndexAttribut ligne);

    [MapProperty(nameof(Methode.VersionLigne), nameof(MethodeDto.Version))]
    [MapProperty(nameof(Methode.ParametreMethodes), nameof(MethodeDto.Parametres))]
    public static partial MethodeDto VersDto(Methode methode);

    [MapProperty(nameof(ParametreMethode.VersionLigne), nameof(ParametreMethodeDto.Version))]
    public static partial ParametreMethodeDto VersDto(ParametreMethode parametre);

    [MapProperty(nameof(Diagramme.VersionLigne), nameof(DiagrammeDto.Version))]
    [MapProperty(nameof(Diagramme.ElementDiagrammes), nameof(DiagrammeDto.Elements))]
    [MapPropertyFromSource(nameof(DiagrammeDto.Langage), Use = nameof(LangageDe))]
    [MapPropertyFromSource(nameof(DiagrammeDto.Liens), Use = nameof(LiensDe))]
    public static partial DiagrammeDto VersDto(Diagramme diagramme);

    private static LangageDiagrammeDto? LangageDe(Diagramme d) =>
        d.Contenu is null ? null : VersDto(ContenuDiagramme.Lire(d.Contenu).Langage);

    private static IReadOnlyList<CibleLienDiagrammeDto> LiensDe(Diagramme d) =>
        [.. ContenuDiagramme.Lire(d.Contenu).Liens.Select(VersDto)];

    private static partial LangageDiagrammeDto VersDto(LangageDiagramme langage);

    private static partial CibleLienDiagrammeDto VersDto(CibleLienDiagramme lien);

    [MapProperty(nameof(ElementDiagramme.VersionLigne), nameof(ElementDiagrammeDto.Version))]
    public static partial ElementDiagrammeDto VersDto(ElementDiagramme element);

    public static partial DefautCoherenceDto VersDto(DefautCoherence defaut);

    public static partial ConflitMldDto VersDto(ConflitSurcharge conflit);

    public static partial ColonneDto VersDto(Colonne colonne);

    public static partial CleEtrangereDto VersDto(CleEtrangere cle);

    private static partial TypeContrainteDto VersDto(TypeContrainte type);

    /// <summary>MLD persisté (tables par schéma puis nom, colonnes par ordre), contraintes recalculées depuis le MCD courant et conflits.</summary>
    public static MldDto VersDto(IEnumerable<TableBd> tables, IEnumerable<CleEtrangere> cles, IEnumerable<TableCalculee> calcule, IEnumerable<ConflitSurcharge> conflits)
    {
        var parTable = cles.ToLookup(c => c.TableId);
        return new MldDto(
            [.. tables.OrderBy(t => t.SchemaBd, StringComparer.Ordinal).ThenBy(t => t.Nom, StringComparer.Ordinal).Select(t => new TableBdDto(
                t.Id, t.SchemaBd, t.Nom, t.EntiteSourceId, t.AssociationSourceId, t.EstTableAssociation, t.EstSurchargee,
                [.. t.Colonnes.OrderBy(c => c.Ordre).ThenBy(c => c.Nom, StringComparer.Ordinal).Select(VersDto)],
                [.. parTable[t.Id].OrderBy(c => c.Nom, StringComparer.Ordinal).Select(VersDto)]))],
            [.. calcule.SelectMany(t => t.Contraintes.Select(c => new ContrainteDto(t.Schema, t.Nom, c.Nom, VersDto(c.Type), c.Colonnes, c.Expression)))],
            [.. conflits.Select(VersDto)]);
    }
}
