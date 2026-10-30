namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>
/// Attribut d'une entité ou d'une association (le propriétaire est celui de la route : un seul à la fois). Cohérence des types :
/// <see cref="Longueur"/> pour TEXTE seulement, <see cref="PrecisionNum"/> (obligatoire) et <see cref="Echelle"/> pour DECIMAL seulement,
/// <see cref="EnumerationId"/> si et seulement si le type est ENUM.
/// </summary>
public sealed record SaisieAttributDto(
    string Nom,
    string NomTechnique,
    TypeLogiqueDto TypeLogique,
    string? LibelleUi = null,
    int? Longueur = null,
    short? PrecisionNum = null,
    short? Echelle = null,
    Guid? EnumerationId = null,
    bool EstIdentifiant = false,
    bool EstObligatoire = false,
    bool EstUnique = false,
    bool EstCalcule = false,
    string? ValeurDefaut = null,
    VisibiliteDto Visibilite = VisibiliteDto.Public,
    string? RegexValidation = null,
    string? ValeurMin = null,
    string? ValeurMax = null,
    ControleUiDto? ControleUi = null,
    bool AfficherDansListe = true,
    bool EstFiltrable = false,
    bool EstTriable = true,
    short Ordre = 1,
    uint Version = 0);
