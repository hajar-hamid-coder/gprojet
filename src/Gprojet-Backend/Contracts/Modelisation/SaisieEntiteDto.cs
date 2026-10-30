namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>
/// Création ou modification (<see cref="Version"/> exigée) d'une entité. <see cref="AttributLibelleId"/> désigne un attribut de l'entité
/// (donc inutilisable à la création). Un parent d'héritage doit appartenir au même modèle.
/// </summary>
public sealed record SaisieEntiteDto(
    Guid ModuleId,
    string Nom,
    string NomTechnique,
    string NomPluriel,
    string? LibelleUi = null,
    string? Description = null,
    StereotypeDto Stereotype = StereotypeDto.Entite,
    bool EstAbstraite = false,
    StrategieHeritageDto? StrategieHeritage = null,
    Guid? EntiteParentId = null,
    bool EstRacineAgregat = true,
    bool AvecAudit = true,
    bool AvecSuppressionLogique = true,
    bool AvecConcurrence = true,
    bool GenererApi = true,
    bool GenererPages = true,
    Guid? AttributLibelleId = null,
    uint Version = 0);
