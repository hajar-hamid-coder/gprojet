using FluentValidation;

namespace Gprojet.Backend.Contracts.Commun;

public sealed class SaisieWebhookDtoValidator : AbstractValidator<SaisieWebhookDto>
{
    public SaisieWebhookDtoValidator()
    {
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(LimitesApiPublique.NomMax);
        // Forme seulement ; l'adresse (réseau interne, loopback, métadonnées) est contrôlée côté serveur, à la saisie puis à l'envoi.
        RuleFor(x => x.Url).NotEmpty().MaximumLength(LimitesApiPublique.UrlMax)
            .Must(u => Uri.TryCreate(u, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0)
            .WithMessage("L'URL doit être absolue, en https et sans identifiants.");
        RuleFor(x => x.Evenements).NotEmpty().Must(e => e.Distinct().Count() == e.Count).WithMessage("Choisissez au moins un événement, sans doublon.");
        RuleForEach(x => x.Evenements).IsInEnum();
    }
}
