namespace Gprojet.Backend.Contracts.Qualite;

public sealed record PlanTestDto(
    Guid Id,
    Guid ProjetId,
    int Numero,
    string Titre,
    string? Description,
    string? VersionCible,
    StatutDePlanTest Statut,
    int NombreCas = 0)
{
    /// <summary>Numéro lisible par projet : PT-001.</summary>
    public string Code => $"PT-{Numero:D3}";
}
