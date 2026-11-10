namespace Gprojet.Front.Models.Cadrage;

/// <summary>Annonce vocale (région aria-live) d'un changement survenu sur le tableau : clé de texte et argument éventuel (texte brut, échappé au rendu).</summary>
public sealed record AnnonceTableau(string Cle, string? Argument = null);
