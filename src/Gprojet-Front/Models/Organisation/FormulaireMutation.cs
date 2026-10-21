using FluentValidation.Results;
using Gprojet.Backend.Contracts.Organisation;

namespace Gprojet.Front.Models.Organisation;

/// <summary>Saisie de mutation d'un agent (effet le jour même).</summary>
public sealed class FormulaireMutation
{
    public Guid NouvelleEntiteId { get; set; }

    public string? Motif { get; set; }

    public MuterAgentDto VersDto(uint version) => new(NouvelleEntiteId, string.IsNullOrWhiteSpace(Motif) ? null : Motif.Trim(), version);

    public ValidationResult Valider() => new MuterAgentDtoValidator().Validate(VersDto(0));
}
