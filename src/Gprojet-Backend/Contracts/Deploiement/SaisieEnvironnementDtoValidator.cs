using FluentValidation;

namespace Gprojet.Backend.Contracts.Deploiement;

public sealed class SaisieEnvironnementDtoValidator : AbstractValidator<SaisieEnvironnementDto>
{
    public SaisieEnvironnementDtoValidator()
    {
        RuleFor(x => x.TypeEnvironnement).IsInEnum();
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Serveurs).MaximumLength(1000);
        RuleFor(x => x.ResponsableId).NotEqual(Guid.Empty);
        RuleFor(x => x.Url).MaximumLength(500)
            .Must(u => Uri.TryCreate(u, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https")
            .WithMessage("L'URL doit être absolue en http ou https.")
            .Must(u => Uri.TryCreate(u, UriKind.Absolute, out var uri) && uri.UserInfo.Length == 0)
            .WithMessage("L'URL ne doit contenir ni identifiant ni mot de passe.")
            .When(x => !string.IsNullOrWhiteSpace(x.Url));
    }
}
