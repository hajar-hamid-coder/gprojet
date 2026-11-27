using Gprojet.Backend.Entities.Commun;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Commun;

public sealed class JetonAccesConfiguration : ConfigurationEntiteAuditable<JetonAcces>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<JetonAcces> builder)
    {
        builder.ToTable("jeton_acces", "commun", t => t.HasCheckConstraint("jeton_acces_portee_check", "portee IN ('LECTURE','ECRITURE')"));

        builder.Property(e => e.Nom).HasMaxLength(100);
        builder.Property(e => e.Prefixe).HasMaxLength(12);
        builder.Property(e => e.Empreinte).HasMaxLength(64);
        builder.Property(e => e.Portee).HasMaxLength(10);

        builder.HasOne(e => e.Agent).WithMany().HasForeignKey(e => e.AgentId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => e.Empreinte, "ux_jeton_acces_empreinte").IsUnique();
        builder.HasIndex(e => e.AgentId, "ix_jeton_acces_agent").HasFilter("NOT est_supprime");
    }
}
