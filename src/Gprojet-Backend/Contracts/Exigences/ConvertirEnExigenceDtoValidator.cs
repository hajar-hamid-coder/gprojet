using FluentValidation;

namespace Gprojet.Backend.Contracts.Exigences;

public sealed class ConvertirEnExigenceDtoValidator : AbstractValidator<ConvertirEnExigenceDto>
{
    public ConvertirEnExigenceDtoValidator()
    {
        RuleFor(x => x.TypeExigence).IsInEnum();
        RuleFor(x => x.Priorite).IsInEnum();
    }
}
