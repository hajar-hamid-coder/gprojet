using System.Net;
using System.Net.Mail;
using Gprojet.Backend.Common;

namespace Gprojet.Backend.Infrastructure.Courriel;

/// <summary>
/// Envoi par <see cref="SmtpClient"/> (BCL, aucune dépendance). Configuration (variables d'environnement <c>Courriel__*</c>, jamais dans le dépôt) :
/// <c>Courriel:DossierEml</c> = dépôt de fichiers .eml (développement, prioritaire) ; sinon <c>Courriel:Hote</c>, <c>Courriel:Port</c> (25),
/// <c>Courriel:Ssl</c> (true), <c>Courriel:Utilisateur</c> / <c>Courriel:MotDePasse</c> (facultatifs) ; <c>Courriel:Expediteur</c> (défaut noreply@gprojet.local).
/// Rien de configuré : l'envoi échoue explicitement.
/// </summary>
public sealed class EnvoiCourriel(IConfiguration configuration) : IEnvoiCourriel
{
    public async Task EnvoyerAsync(CourrielSortant courriel, CancellationToken ct = default)
    {
        var dossier = configuration["Courriel:DossierEml"];
        var hote = configuration["Courriel:Hote"];
        if (string.IsNullOrWhiteSpace(dossier) && string.IsNullOrWhiteSpace(hote))
        {
            throw new InvalidOperationException("Aucun envoi de courriel configuré (Courriel:DossierEml ou Courriel:Hote).");
        }

        using var message = new MailMessage(configuration["Courriel:Expediteur"] ?? "noreply@gprojet.local", courriel.Destinataire, courriel.Sujet, courriel.CorpsHtml) { IsBodyHtml = true };
        foreach (var f in courriel.PiecesJointes)
        {
            message.Attachments.Add(new Attachment(new MemoryStream(f.Contenu), f.Nom, f.TypeMime));
        }

        using var client = new SmtpClient();
        if (!string.IsNullOrWhiteSpace(dossier))
        {
            Directory.CreateDirectory(dossier);
            client.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
            client.PickupDirectoryLocation = dossier;
        }
        else
        {
            client.Host = hote!;
            client.Port = configuration.GetValue("Courriel:Port", 25);
            client.EnableSsl = configuration.GetValue("Courriel:Ssl", true);
            if (configuration["Courriel:Utilisateur"] is { Length: > 0 } utilisateur)
            {
                client.Credentials = new NetworkCredential(utilisateur, configuration["Courriel:MotDePasse"]);
            }
        }

        await client.SendMailAsync(message, ct);
    }
}
