namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Requête du langage de filtre à analyser ou à exécuter sans l'enregistrer.</summary>
public sealed record SaisieRequeteDto(CibleDeVue Cible, string Requete);
