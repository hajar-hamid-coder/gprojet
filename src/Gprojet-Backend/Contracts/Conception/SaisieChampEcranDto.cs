namespace Gprojet.Backend.Contracts.Conception;

/// <summary>
/// Champ d'écran. <c>TypeChamp</c> absent : composant par défaut de l'attribut lié (sinon Texte). <c>EstObligatoire</c> absent : hérité de l'attribut ;
/// <c>false</c> explicite sur un attribut obligatoire : 422 (un champ ne peut pas être moins strict que son attribut).
/// </summary>
public sealed record SaisieChampEcranDto(
    string Libelle,
    string NomTechnique,
    Guid? AttributId = null,
    TypeDeChamp? TypeChamp = null,
    bool? EstObligatoire = null,
    string? RegleValidation = null,
    string? Source = null);
