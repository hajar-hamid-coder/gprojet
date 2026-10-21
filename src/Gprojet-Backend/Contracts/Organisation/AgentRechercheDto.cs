namespace Gprojet.Backend.Contracts.Organisation;

/// <summary>Filtres de recherche d'agents (cumulatifs). <c>EntiteId</c> couvre l'entité et ses descendantes ; <c>NiveauMin</c> exige <c>CompetenceId</c>.</summary>
public sealed record AgentRechercheDto
{
    public string? Nom { get; init; }

    public string? Matricule { get; init; }

    public Guid? EntiteId { get; init; }

    public Guid? CompetenceId { get; init; }

    public short? NiveauMin { get; init; }

    public int Page { get; init; } = 1;

    public int Taille { get; init; } = 25;
}
