namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Vue visible de l'agent : la sienne, ou partagée avec lui. Seul le propriétaire la modifie.</summary>
public sealed record VueDto(
    Guid Id, string Nom, CibleDeVue Cible, string Requete, Guid? PartageEntiteId, string? PartageEntiteLibelle,
    string ProprietaireNom, bool EstProprietaire);
