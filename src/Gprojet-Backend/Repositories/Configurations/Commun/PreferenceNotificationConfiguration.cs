using Gprojet.Backend.Entities.Commun;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Commun;

public sealed class PreferenceNotificationConfiguration : ConfigurationEntiteAuditable<PreferenceNotification>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<PreferenceNotification> builder)
    {
        builder.ToTable("preference_notification", "commun");

        builder.Property(e => e.Type).HasMaxLength(50);
        builder.Property(e => e.EstActive).HasDefaultValueSql("true");

        builder.HasOne(e => e.Agent).WithMany().HasForeignKey(e => e.AgentId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.AgentId, e.Type }, "ux_preference_notification").IsUnique().HasFilter("NOT est_supprime");
    }
}
