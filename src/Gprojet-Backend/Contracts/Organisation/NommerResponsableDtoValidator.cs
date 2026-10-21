using FluentValidation;

namespace Gprojet.Backend.Contracts.Organisation;

public sealed class NommerResponsableDtoValidator : AbstractValidator<NommerResponsableDto>
{
    public NommerResponsableDtoValidator() => RuleFor(x => x.ResponsableId).NotEqual(Guid.Empty);
}
