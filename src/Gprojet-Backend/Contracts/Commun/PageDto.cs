namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Une page de résultats renvoyée par l'API (partagée avec le front).</summary>
public sealed record PageDto<T>(IReadOnlyList<T> Elements, int Total, int Page, int Taille)
{
    public int NombrePages => Total == 0 ? 0 : (int)Math.Ceiling(Total / (double)Taille);
}
