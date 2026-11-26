using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Backend.Contracts.Qualite;

public sealed record CasTestDto(
    Guid Id,
    Guid PlanTestId,
    Guid ProjetId,
    int Numero,
    string Titre,
    string? Preconditions,
    string? Etapes,
    string? ResultatAttendu,
    PrioriteProjet Priorite,
    TypeDeCasTest TypeCas,
    string? NomAutomatise,
    StatutDeCasTest Statut,
    Guid? ExigenceId,
    Guid? CritereAcceptationId)
{
    /// <summary>Numéro lisible par projet : CT-001.</summary>
    public string Code => $"CT-{Numero:D3}";
}
