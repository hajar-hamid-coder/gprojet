using Gprojet.Backend.Entities.Conception;

namespace Gprojet.Backend.Services.Conception;

/// <summary>Saisie d'un champ d'écran : <c>TypeChamp</c> absent = composant par défaut, <c>EstObligatoire</c> absent = hérité de l'attribut.</summary>
public sealed record SaisieChamp(string Libelle, string NomTechnique, Guid? AttributId, TypeChamp? TypeChamp, bool? EstObligatoire, string? RegleValidation, string? Source);
