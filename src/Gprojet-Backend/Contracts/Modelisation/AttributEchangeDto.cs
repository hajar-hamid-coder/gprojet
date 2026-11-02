namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Attribut d'une entité ou d'une association du format d'échange (clé logique : propriétaire + <see cref="NomTechnique"/>).</summary>
public sealed record AttributEchangeDto(
    string Nom,
    string NomTechnique,
    TypeLogiqueDto TypeLogique,
    bool EstIdentifiant,
    bool EstObligatoire,
    bool EstUnique,
    bool EstCalcule,
    VisibiliteDto Visibilite,
    bool AfficherDansListe,
    bool EstFiltrable,
    bool EstTriable,
    short Ordre,
    string? LibelleUi = null,
    int? Longueur = null,
    short? PrecisionNum = null,
    short? Echelle = null,
    ReferenceElementDto? Enumeration = null,
    string? ValeurDefaut = null,
    string? RegexValidation = null,
    string? ValeurMin = null,
    string? ValeurMax = null,
    ControleUiDto? ControleUi = null);
