namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Critère Gherkin : Étant donné (Given) / Quand (When) / Alors (Then).</summary>
public sealed record CritereAcceptationDto(Guid Id, Guid UserStoryId, short Ordre, string EtantDonne, string Quand, string Alors);
