using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Création ou modification d'un cas de test. Étapes : une par ligne. Un cas automatisé exige <see cref="NomAutomatise"/> (classname.name du rapport JUnit).</summary>
public sealed record SaisieCasTestDto(
    string Titre,
    string? Preconditions = null,
    string? Etapes = null,
    string? ResultatAttendu = null,
    PrioriteProjet Priorite = PrioriteProjet.Normale,
    TypeDeCasTest TypeCas = TypeDeCasTest.Manuel,
    string? NomAutomatise = null,
    StatutDeCasTest Statut = StatutDeCasTest.Actif,
    Guid? ExigenceId = null);
