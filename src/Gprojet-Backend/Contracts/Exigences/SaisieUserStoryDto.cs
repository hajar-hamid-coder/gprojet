namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>User story « En tant que… je veux… afin de… » ; l'exigence liée (facultative) doit être une exigence courante du même projet.</summary>
public sealed record SaisieUserStoryDto(
    string EnTantQue,
    string JeVeux,
    string? AfinDe = null,
    Guid? ExigenceId = null,
    PrioriteDeExigence Priorite = PrioriteDeExigence.Should,
    StatutDeUserStory Statut = StatutDeUserStory.Brouillon);
