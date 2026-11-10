using Gprojet.Backend.Entities.Exigences;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Exigences;

public sealed class UserStoryConfiguration : ConfigurationEntiteAuditable<UserStory>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<UserStory> builder)
    {
        builder.ToTable("user_story", "exigences", t =>
        {
            t.HasCheckConstraint("user_story_priorite_check", "priorite IN ('MUST','SHOULD','COULD','WONT')");
            t.HasCheckConstraint("user_story_statut_check", "statut IN ('BROUILLON','PRETE','REALISEE','ABANDONNEE')");
        });

        builder.Property(e => e.EnTantQue).HasMaxLength(200);
        builder.Property(e => e.Priorite).HasMaxLength(10).HasDefaultValueSql("'SHOULD'");
        builder.Property(e => e.Statut).HasMaxLength(15).HasDefaultValueSql("'BROUILLON'");

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Exigence).WithMany().HasForeignKey(e => e.ExigenceId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(e => e.Ticket).WithMany().HasForeignKey(e => e.TicketId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => new { e.ProjetId, e.Numero }, "ux_user_story_numero").IsUnique();
        builder.HasIndex(e => e.ExigenceId, "ix_user_story_exigence");
        builder.HasIndex(e => e.TicketId, "ix_user_story_ticket");
    }
}
