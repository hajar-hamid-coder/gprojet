using FluentValidation.Results;
using Gprojet.Backend.Contracts.Organisation;

namespace Gprojet.Front.Models.Organisation;

/// <summary>Saisie d'une absence ; <see cref="AgentId"/> null = l'utilisateur courant.</summary>
public sealed class FormulaireAbsence(Guid? agentId)
{
    public Guid? AgentId { get; } = agentId;

    public TypeAbsenceDto Type { get; set; } = TypeAbsenceDto.Conge;

    public DateOnly DateDebut { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public DateOnly DateFin { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public bool DemiJournee { get; set; }

    public string? Commentaire { get; set; }

    public DeclarerAbsenceDto VersDto() =>
        new(AgentId, DateDebut, DateFin, Type, DemiJournee, string.IsNullOrWhiteSpace(Commentaire) ? null : Commentaire.Trim());

    public ValidationResult Valider() => new DeclarerAbsenceDtoValidator().Validate(VersDto());
}
