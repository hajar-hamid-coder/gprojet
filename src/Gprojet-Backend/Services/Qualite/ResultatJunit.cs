using Gprojet.Backend.Entities.Qualite;

namespace Gprojet.Backend.Services.Qualite;

/// <summary>Un cas de test d'un rapport JUnit : <c>Nom</c> = classname.name, durée en millisecondes.</summary>
public sealed record ResultatJunit(string Nom, StatutExecutionTest Statut, int? DureeMs, string? Message);
