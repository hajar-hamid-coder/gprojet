using Gprojet.Backend.Entities.Cadrage;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Cadrage;

public sealed class PostItConfiguration : ConfigurationEntiteAuditable<PostIt>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<PostIt> builder)
    {
        builder.ToTable("post_it", "cadrage");

        builder.Property(e => e.Libelle).HasMaxLength(500);
        builder.Property(e => e.Groupe).HasMaxLength(100);
        builder.Property(e => e.PositionX).HasPrecision(10, 2).HasDefaultValueSql("0");
        builder.Property(e => e.PositionY).HasPrecision(10, 2).HasDefaultValueSql("0");

        builder.HasOne(e => e.Session).WithMany().HasForeignKey(e => e.SessionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Auteur).WithMany().HasForeignKey(e => e.AuteurId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => e.SessionId, "ix_post_it_session");
        builder.HasIndex(e => e.AuteurId, "ix_post_it_auteur");
    }
}
