using FluentValidation;

namespace Gprojet.Backend.Contracts.Gitlab;

public sealed class CreerReleaseDtoValidator : AbstractValidator<CreerReleaseDto>
{
    private const string MotifTag = @"^[A-Za-z0-9][A-Za-z0-9._-]{0,99}$";

    public CreerReleaseDtoValidator()
    {
        RuleFor(x => x.Tag).NotEmpty().Matches(MotifTag).Must(t => !t.Contains("..")).WithMessage("Nom de tag invalide.");
        RuleFor(x => x.TagPrecedent).NotEmpty().Matches(MotifTag).Must(t => !t.Contains("..")).WithMessage("Nom de tag invalide.")
            .NotEqual(x => x.Tag).WithMessage("Le tag précédent doit différer du tag.");
        RuleFor(x => x.Reference).Matches(@"^[A-Za-z0-9][A-Za-z0-9._/-]{0,99}$").When(x => x.Reference is not null);
        RuleFor(x => x.Titre).MaximumLength(200);
    }
}
