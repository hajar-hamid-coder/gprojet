namespace Gprojet.Backend.Services.Commun.Vues;

/// <summary>Unité lexicale : Mot (identifiant, nombre, date), Chaine (entre guillemets), Symbole (= != &lt; &lt;= &gt; &gt;= ( ) ,) ou Fin.</summary>
internal readonly record struct Jeton(GenreJeton Genre, string Texte, int Position);
