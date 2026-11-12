using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Entities.Securite;

/// <summary>Table securite.point_controle : point d'une checklist de sécurité (code du référentiel, verdict, vérificateur).</summary>
public class PointControle : EntiteAuditable
{
    public Guid ChecklistId { get; set; }

    public short Ordre { get; set; }

    public string Code { get; set; } = null!;

    public string Libelle { get; set; } = null!;

    public StatutPointControle Statut { get; set; } = StatutPointControle.AVerifier;

    public string? Commentaire { get; set; }

    public Guid? VerifieParId { get; set; }

    public DateTimeOffset? VerifieLe { get; set; }

    public ChecklistSecurite Checklist { get; set; } = null!;

    public Agent? VerifiePar { get; set; }
}
