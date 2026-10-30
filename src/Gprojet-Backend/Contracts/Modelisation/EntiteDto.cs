namespace Gprojet.Backend.Contracts.Modelisation;

public sealed record EntiteDto(
    Guid Id,
    Guid ModuleId,
    Guid? EntiteParentId,
    string Nom,
    string NomTechnique,
    string NomPluriel,
    string? LibelleUi,
    string? Description,
    StereotypeDto Stereotype,
    bool EstAbstraite,
    StrategieHeritageDto? StrategieHeritage,
    bool EstRacineAgregat,
    bool AvecAudit,
    bool AvecSuppressionLogique,
    bool AvecConcurrence,
    bool GenererApi,
    bool GenererPages,
    Guid? AttributLibelleId,
    uint Version);
