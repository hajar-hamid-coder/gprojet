namespace Gprojet.Backend.Repositories.Temps;

/// <summary>Feuille et entité de rattachement de son agent pendant la semaine (ligne de SqlQuery).</summary>
internal sealed class FeuilleEntite
{
    public Guid FeuilleId { get; init; }

    public Guid EntiteId { get; init; }
}
