namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>
/// Entité du format d'échange (clé logique : module + <see cref="NomTechnique"/>) ; <see cref="Parent"/> : entité parente d'héritage ;
/// <see cref="AttributLibelle"/> : nom technique d'un de ses attributs.
/// </summary>
public sealed record EntiteEchangeDto(
    string Nom,
    string NomTechnique,
    string NomPluriel,
    StereotypeDto Stereotype,
    bool EstAbstraite,
    bool EstRacineAgregat,
    bool AvecAudit,
    bool AvecSuppressionLogique,
    bool AvecConcurrence,
    bool GenererApi,
    bool GenererPages,
    IReadOnlyList<AttributEchangeDto> Attributs,
    IReadOnlyList<IndexEchangeDto> Index,
    IReadOnlyList<MethodeEchangeDto> Methodes,
    string? LibelleUi = null,
    string? Description = null,
    StrategieHeritageDto? StrategieHeritage = null,
    ReferenceElementDto? Parent = null,
    string? AttributLibelle = null);
