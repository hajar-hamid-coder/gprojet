using FluentValidation.Results;
using Gprojet.Backend.Contracts.Commun;

namespace Gprojet.Front.Models.Commun;

/// <summary>Filtre en cours d'édition : la requête à exécuter et, pour l'enregistrer, le nom et le partage. <see cref="VueId"/> : vue en modification.</summary>
public sealed class FormulaireVue
{
    public Guid? VueId { get; set; }

    public string Nom { get; set; } = "";

    public CibleDeVue Cible { get; set; } = CibleDeVue.Ticket;

    public string Requete { get; set; } = "";

    public Guid? PartageEntiteId { get; set; }

    public SaisieVueDto VersSaisie() => new(Nom.Trim(), Cible, Requete.Trim(), PartageEntiteId);

    public SaisieRequeteDto VersRequete() => new(Cible, Requete.Trim());

    public ValidationResult ValiderVue() => new SaisieVueDtoValidator().Validate(VersSaisie());

    public ValidationResult ValiderRequete() => new SaisieRequeteDtoValidator().Validate(VersRequete());

    public static FormulaireVue Depuis(VueDto v) =>
        new() { VueId = v.Id, Nom = v.Nom, Cible = v.Cible, Requete = v.Requete, PartageEntiteId = v.PartageEntiteId };
}
