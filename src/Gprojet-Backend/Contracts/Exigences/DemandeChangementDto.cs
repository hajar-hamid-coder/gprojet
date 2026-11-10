namespace Gprojet.Backend.Contracts.Exigences;

public sealed record DemandeChangementDto(
    Guid Id,
    Guid ProjetId,
    int Numero,
    string Titre,
    string Description,
    Guid? ExigenceId,
    Guid DemandeurId,
    string? TitrePropose,
    string? DescriptionProposee,
    string? AnalyseImpact,
    decimal? ImpactChargeJh,
    StatutDeDemandeChangement Statut,
    Guid? DecideurId,
    DateTimeOffset? DecideLe,
    string? MotifDecision)
{
    /// <summary>Numéro lisible par projet : DC-001.</summary>
    public string Code => $"DC-{Numero:D3}";
}
