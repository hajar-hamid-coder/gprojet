namespace Gprojet.Front.Models.Planification;

/// <summary>Tâche du réseau PERT (Cytoscape.js) : libellé déjà localisé, criticité et jalon pour le style.</summary>
public sealed record NoeudPert(string Id, string Libelle, bool Critique, bool Jalon);
