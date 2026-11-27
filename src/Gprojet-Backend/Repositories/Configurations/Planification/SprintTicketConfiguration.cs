using Gprojet.Backend.Entities.Planification;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Planification;

public sealed class SprintTicketConfiguration : ConfigurationEntiteAuditable<SprintTicket>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<SprintTicket> builder)
    {
        builder.ToTable("sprint_ticket", "planif", t => t.HasCheckConstraint("sprint_ticket_points_check", "points >= 0"));

        builder.Property(e => e.Points).HasPrecision(5, 1);
        builder.Property(e => e.PokerRevele).HasDefaultValueSql("false");

        builder.HasOne(e => e.Sprint).WithMany().HasForeignKey(e => e.SprintId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Ticket).WithMany().HasForeignKey(e => e.TicketId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.SprintId, e.TicketId }, "ux_sprint_ticket").IsUnique().HasFilter("NOT est_supprime");
        builder.HasIndex(e => e.TicketId, "ix_sprint_ticket_ticket");
    }
}
