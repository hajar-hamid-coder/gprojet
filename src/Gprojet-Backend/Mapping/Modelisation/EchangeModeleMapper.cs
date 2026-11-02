using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Entities.Modelisation;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Modelisation;

/// <summary>
/// Format d'échange d'un modèle (P10-T05). Export : modèle chargé en entier vers <see cref="ModeleEchangeDto"/>, identifiants remplacés par des clés
/// logiques (code de module, noms techniques), chaque liste triée par une clé totale en ordinal (sortie déterministe). Import : chaque élément du fichier
/// vers le DTO de saisie de l'API, pour passer par les mêmes validateurs et les mêmes services que la saisie unitaire.
/// </summary>
[Mapper(EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class EchangeModeleMapper
{
    private static readonly StringComparer Ordinal = StringComparer.Ordinal;

    public static ModeleEchangeDto VersEchange(ModeleDomaine modele)
    {
        ArgumentNullException.ThrowIfNull(modele);
        var modules = modele.Modules.ToDictionary(m => m.Id);
        var entites = modele.Modules.SelectMany(m => m.Entites).ToDictionary(e => e.Id);
        var enumerations = modele.Modules.SelectMany(m => m.Enumerations).ToDictionary(e => e.Id);
        ReferenceElementDto Entite(Guid id) => new(modules[entites[id].ModuleId].Code, entites[id].NomTechnique);
        ReferenceElementDto? Enumeration(Guid? id) =>
            id is { } e ? new ReferenceElementDto(modules[enumerations[e].ModuleId].Code, enumerations[e].NomTechnique) : null;

        IReadOnlyList<AttributEchangeDto> Attributs(IEnumerable<Attribut> attributs) =>
        [
            .. attributs.OrderBy(a => a.Ordre).ThenBy(a => a.NomTechnique, Ordinal).Select(a => new AttributEchangeDto(
                a.Nom, a.NomTechnique, Vers(a.TypeLogique), a.EstIdentifiant, a.EstObligatoire, a.EstUnique, a.EstCalcule, Vers(a.Visibilite),
                a.AfficherDansListe, a.EstFiltrable, a.EstTriable, a.Ordre, a.LibelleUi, a.Longueur, a.PrecisionNum, a.Echelle, Enumeration(a.EnumerationId),
                a.ValeurDefaut, a.RegexValidation, a.ValeurMin, a.ValeurMax, Vers(a.ControleUi))),
        ];

        EntiteEchangeDto VersEchange(Entite e)
        {
            var noms = e.Attributs.ToDictionary(a => a.Id, a => a.NomTechnique);
            return new EntiteEchangeDto(
                e.Nom, e.NomTechnique, e.NomPluriel, Vers(e.Stereotype), e.EstAbstraite, e.EstRacineAgregat, e.AvecAudit, e.AvecSuppressionLogique,
                e.AvecConcurrence, e.GenererApi, e.GenererPages, Attributs(e.Attributs),
                [
                    .. e.IndexEntites.OrderBy(i => i.Nom, Ordinal).Select(i => new IndexEchangeDto(i.Nom, i.EstUnique,
                        [.. i.IndexAttributs.Select(l => new IndexAttributEchangeDto(noms[l.AttributId], l.Ordre)).OrderBy(l => l.Ordre).ThenBy(l => l.Attribut, Ordinal)])),
                ],
                [
                    .. e.Methodes.Select(m => new MethodeEchangeDto(m.Nom, m.TypeRetour, Vers(m.Visibilite), Vers(m.CoucheCible), m.EstAsync, m.EstStatique, m.Ordre,
                            [
                                .. m.ParametreMethodes.OrderBy(p => p.Ordre).ThenBy(p => p.Nom, Ordinal)
                                    .Select(p => new ParametreMethodeEchangeDto(p.Nom, p.Type, p.Ordre, p.EstOptionnel, p.ValeurDefaut)),
                            ], m.Description))
                        .OrderBy(m => m.Ordre).ThenBy(m => m.Nom, Ordinal).ThenBy(Signature, Ordinal),
                ],
                e.LibelleUi, e.Description, Vers(e.StrategieHeritage), e.EntiteParentId is { } parent ? Entite(parent) : null,
                e.AttributLibelleId is { } libelle ? noms.GetValueOrDefault(libelle) : null);
        }

        return new ModeleEchangeDto(
            FormatEchangeModele.VersionCourante, modele.Nom, modele.NamespaceRacine,
            [
                .. modele.Modules.OrderBy(m => m.Ordre).ThenBy(m => m.Code, Ordinal).Select(m => new ModuleEchangeDto(m.Code, m.Nom, m.SchemaBd, m.Namespace, m.Ordre,
                    [
                        .. m.Enumerations.OrderBy(e => e.NomTechnique, Ordinal).Select(e => new EnumerationEchangeDto(e.Nom, e.NomTechnique, Vers(e.Stockage),
                            [
                                .. e.ValeurEnumerations.OrderBy(v => v.Ordre).ThenBy(v => v.Code, Ordinal)
                                    .Select(v => new ValeurEnumerationEchangeDto(v.Code, v.Libelle, v.Ordre, v.Valeur)),
                            ], e.Description)),
                    ],
                    [.. m.Entites.OrderBy(e => e.NomTechnique, Ordinal).Select(VersEchange)])),
            ],
            [
                .. modele.Associations.OrderBy(a => a.NomTechnique, Ordinal).Select(a => new AssociationEchangeDto(a.Nom, a.NomTechnique, Vers(a.Nature),
                    Vers(a.RegleSuppression),
                    [
                        .. a.Pattes.Select(p => new PatteEchangeDto(Entite(p.EntiteId), p.CardMin, Vers(p.CardMax), p.EstNavigable, p.Ordre, p.Role, p.NomNavigation))
                            .OrderBy(p => p.Ordre).ThenBy(p => p.Entite.Module, Ordinal).ThenBy(p => p.Entite.NomTechnique, Ordinal).ThenBy(p => p.Role, Ordinal),
                    ],
                    Attributs(a.Attributs), a.Description)),
            ],
            modele.Description);
    }

    public static SaisieModeleDto VersSaisie(ModeleEchangeDto m) => new(m.Nom, m.NamespaceRacine, m.Description);

    public static SaisieModuleDto VersSaisie(ModuleEchangeDto m) => new(m.Code, m.Nom, m.SchemaBd, m.Namespace, m.Ordre);

    public static SaisieEnumerationDto VersSaisie(EnumerationEchangeDto e, Guid moduleId) => new(moduleId, e.Nom, e.NomTechnique, e.Stockage, e.Description);

    public static SaisieValeurEnumerationDto VersSaisie(ValeurEnumerationEchangeDto v) => new(v.Code, v.Libelle, v.Valeur, v.Ordre);

    public static SaisieEntiteDto VersSaisie(EntiteEchangeDto e, Guid moduleId, Guid? parentId) =>
        new(moduleId, e.Nom, e.NomTechnique, e.NomPluriel, e.LibelleUi, e.Description, e.Stereotype, e.EstAbstraite, e.StrategieHeritage, parentId,
            e.EstRacineAgregat, e.AvecAudit, e.AvecSuppressionLogique, e.AvecConcurrence, e.GenererApi, e.GenererPages);

    public static SaisieAttributDto VersSaisie(AttributEchangeDto a, Guid? enumerationId) =>
        new(a.Nom, a.NomTechnique, a.TypeLogique, a.LibelleUi, a.Longueur, a.PrecisionNum, a.Echelle, enumerationId, a.EstIdentifiant, a.EstObligatoire,
            a.EstUnique, a.EstCalcule, a.ValeurDefaut, a.Visibilite, a.RegexValidation, a.ValeurMin, a.ValeurMax, a.ControleUi, a.AfficherDansListe,
            a.EstFiltrable, a.EstTriable, a.Ordre);

    public static SaisieIndexDto VersSaisie(IndexEchangeDto i) => new(i.Nom, i.EstUnique);

    public static SaisieIndexAttributDto VersSaisie(IndexAttributEchangeDto l, Guid attributId) => new(attributId, l.Ordre);

    public static SaisieMethodeDto VersSaisie(MethodeEchangeDto m) =>
        new(m.Nom, m.TypeRetour, m.Visibilite, m.CoucheCible, m.EstAsync, m.EstStatique, m.Description, m.Ordre);

    public static SaisieParametreMethodeDto VersSaisie(ParametreMethodeEchangeDto p) => new(p.Nom, p.Type, p.Ordre, p.EstOptionnel, p.ValeurDefaut);

    public static SaisieAssociationDto VersSaisie(AssociationEchangeDto a) => new(a.Nom, a.NomTechnique, a.Nature, a.RegleSuppression, a.Description);

    public static SaisiePatteDto VersSaisie(PatteEchangeDto p, Guid entiteId) =>
        new(entiteId, p.CardMin, p.CardMax, p.Role, p.NomNavigation, p.EstNavigable, p.Ordre);

    /// <summary>Départage des surcharges de même nom et de même ordre.</summary>
    private static string Signature(MethodeEchangeDto m) => string.Join(",", m.Parametres.Select(p => p.Type));

    private static partial TypeLogiqueDto Vers(TypeLogique valeur);

    private static partial VisibiliteDto Vers(Visibilite valeur);

    private static partial ControleUiDto? Vers(ControleUi? valeur);

    private static partial StereotypeDto Vers(Stereotype valeur);

    private static partial StrategieHeritageDto? Vers(StrategieHeritage? valeur);

    private static partial StockageEnumerationDto Vers(StockageEnumeration valeur);

    private static partial NatureAssociationDto Vers(NatureAssociation valeur);

    private static partial RegleSuppressionDto Vers(RegleSuppression valeur);

    private static partial CardinaliteMaxDto Vers(CardinaliteMax valeur);

    private static partial CoucheCibleDto Vers(CoucheCible valeur);
}
