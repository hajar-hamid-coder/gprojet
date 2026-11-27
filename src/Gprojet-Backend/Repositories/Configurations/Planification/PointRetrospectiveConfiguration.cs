using Gprojet.Backend.Entities.Planification;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Planification;

public sealed class PointRetrospectiveConfiguration : ConfigurationEntiteAuditable<PointRetrospective>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<PointRetrospective> builder)
    {
        builder.ToTable("point_retrospective", "planif", t => t.HasCheckConstraint("point_retrospective_type_point_check", "type_point IN ('BIEN','A_AMELIORER','ACTION')"));

        builder.Property(e => e.TypePoint).HasMaxLength(15);
        builder.Property(e => e.Texte).HasMaxLength(500);

        builder.HasOne(e => e.Sprint).WithMany().HasForeignKey(e => e.SprintId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Auteur).WithMany().HasForeignKey(e => e.AuteurId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(e => e.Ticket).WithMany().HasForeignKey(e => e.TicketId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => e.SprintId, "ix_point_retrospective_sprint");
        builder.HasIndex(e => e.AuteurId, "ix_point_retrospective_auteur");
        builder.HasIndex(e => e.TicketId, "ix_point_retrospective_ticket");
    }
}
