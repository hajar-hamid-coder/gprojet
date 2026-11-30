namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Création ou modification d'une vue ; <paramref name="PartageEntiteId"/> null = vue personnelle.</summary>
public sealed record SaisieVueDto(string Nom, CibleDeVue Cible, string Requete, Guid? PartageEntiteId = null);
