namespace Gprojet.Backend.Services.Commun.Vues;

/// <summary>Arbre d'une requête analysée. Les valeurs sont déjà typées et vérifiées : texte, décimal, date, booléen, énumération ou <see cref="ValeurSpeciale"/>.</summary>
public abstract record NoeudRequete
{
    public sealed record Et(NoeudRequete Gauche, NoeudRequete Droite) : NoeudRequete;

    public sealed record Ou(NoeudRequete Gauche, NoeudRequete Droite) : NoeudRequete;

    public sealed record Non(NoeudRequete Operande) : NoeudRequete;

    public sealed record Comparaison(ChampFiltrable Champ, OperateurRequete Operateur, IReadOnlyList<object> Valeurs) : NoeudRequete;
}
