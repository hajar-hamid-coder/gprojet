namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Filtres (cumulatifs, optionnels) de la liste des projets du périmètre. <c>EntiteId</c> couvre l'entité et ses descendantes.</summary>
public sealed record ProjetRechercheDto
{
    public StatutDeProjet? Statut { get; init; }

    public Guid? TypeProjetId { get; init; }

    public PrioriteProjet? Priorite { get; init; }

    public MeteoProjet? Meteo { get; init; }

    public Guid? EntiteId { get; init; }

    public int Page { get; init; } = 1;

    public int Taille { get; init; } = 25;
}
