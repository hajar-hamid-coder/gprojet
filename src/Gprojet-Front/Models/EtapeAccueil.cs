namespace Gprojet.Front.Models;

/// <summary>Étape du parcours d'accueil : titre et texte (clés i18n), page ouverte, rôles exigés (null : tout utilisateur voit la page).</summary>
public sealed record EtapeAccueil(string CleTitre, string CleTexte, string Href, IReadOnlyList<string>? RolesRequis = null);
