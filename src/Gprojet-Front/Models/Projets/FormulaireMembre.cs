using FluentValidation.Results;
using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Front.Models.Projets;

/// <summary>Saisie du dialogue d'équipe (ajout ou modification) ; les noms de propriétés sont ceux des DTO pour que les règles partagées se posent sur les champs.</summary>
public sealed class FormulaireMembre
{
    private static readonly AjouterMembreDtoValidator ValidateurAjout = new();
    private static readonly ModifierMembreDtoValidator ValidateurModification = new();

    public Guid? AgentId { get; set; }

    public RoleDeProjet RoleProjet { get; set; } = RoleDeProjet.Membre;

    public decimal QuotaPct { get; set; } = 100m;

    public DateOnly? DateDebut { get; set; }

    public DateOnly? DateFin { get; set; }

    public bool Modification { get; init; }

    public static FormulaireMembre De(MembreProjetDto m) => new()
    {
        Modification = true,
        AgentId = m.AgentId,
        RoleProjet = m.RoleProjet,
        QuotaPct = m.QuotaPct,
        DateDebut = m.DateDebut,
        DateFin = m.DateFin,
    };

    public AjouterMembreDto VersAjout() => new(AgentId ?? Guid.Empty, RoleProjet, QuotaPct, DateDebut, DateFin);

    // Le rôle du chef de projet ne se change pas ici (null = inchangé).
    public ModifierMembreDto VersModification() =>
        new(QuotaPct, DateDebut, DateFin, RoleProjet == RoleDeProjet.ChefProjet ? null : RoleProjet);

    public ValidationResult Valider() => Modification ? ValidateurModification.Validate(VersModification()) : ValidateurAjout.Validate(VersAjout());
}
