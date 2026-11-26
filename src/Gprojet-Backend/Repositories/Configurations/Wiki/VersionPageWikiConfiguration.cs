using Gprojet.Backend.Entities.Wiki;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Wiki;

public sealed class VersionPageWikiConfiguration : ConfigurationEntiteAuditable<VersionPageWiki>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<VersionPageWiki> builder)
    {
        builder.ToTable("version_page_wiki", "wiki", t => t.HasCheckConstraint("version_page_wiki_numero_check", "numero >= 1"));

        builder.Property(e => e.Titre).HasMaxLength(200);
        builder.Property(e => e.Commentaire).HasMaxLength(300);

        builder.HasOne(e => e.Page).WithMany().HasForeignKey(e => e.PageId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Auteur).WithMany().HasForeignKey(e => e.AuteurId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => new { e.PageId, e.Numero }, "ux_version_page_wiki_numero").IsUnique();
        builder.HasIndex(e => e.AuteurId, "ix_version_page_wiki_auteur");
    }
}
