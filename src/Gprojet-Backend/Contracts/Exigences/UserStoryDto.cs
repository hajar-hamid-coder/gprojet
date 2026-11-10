namespace Gprojet.Backend.Contracts.Exigences;

public sealed record UserStoryDto(
    Guid Id,
    Guid ProjetId,
    int Numero,
    Guid? ExigenceId,
    string EnTantQue,
    string JeVeux,
    string? AfinDe,
    PrioriteDeExigence Priorite,
    StatutDeUserStory Statut,
    IReadOnlyList<CritereAcceptationDto> Criteres)
{
    /// <summary>Numéro lisible par projet : US-001.</summary>
    public string Code => $"US-{Numero:D3}";
}
