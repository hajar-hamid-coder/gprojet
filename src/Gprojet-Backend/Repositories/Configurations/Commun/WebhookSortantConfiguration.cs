using Gprojet.Backend.Entities.Commun;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Commun;

public sealed class WebhookSortantConfiguration : ConfigurationEntiteAuditable<WebhookSortant>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<WebhookSortant> builder)
    {
        builder.ToTable("webhook_sortant", "commun", t => t.HasCheckConstraint("ck_webhook_sortant_evenements",
            "cardinality(evenements) >= 1 AND evenements <@ ARRAY['TICKET_CREE','TICKET_STATUT_MODIFIE','PHASE_VALIDEE','PHASE_REJETEE']::text[]"));

        builder.Property(e => e.Nom).HasMaxLength(100);
        builder.Property(e => e.Url).HasMaxLength(500);
        builder.Property(e => e.Secret).HasMaxLength(80);
        builder.Property(e => e.EstActif).HasDefaultValueSql("true");

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => e.ProjetId, "ix_webhook_sortant_projet").HasFilter("NOT est_supprime");
    }
}
