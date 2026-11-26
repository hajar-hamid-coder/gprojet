namespace Gprojet.Backend.Contracts.Qualite;

public sealed record CampagneTestDto(
    Guid Id,
    Guid ProjetId,
    Guid PlanTestId,
    int Numero,
    string Titre,
    TypeDeCampagne TypeCampagne,
    string Version,
    Guid? EnvironnementId,
    StatutDeCampagne Statut,
    DateTimeOffset? DebutLe,
    DateTimeOffset? FinLe,
    string? Reserves)
{
    /// <summary>Numéro lisible par projet : CAM-001.</summary>
    public string Code => $"CAM-{Numero:D3}";
}
