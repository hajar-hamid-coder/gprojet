using Gprojet.Backend.Entities.Wiki;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Wiki;

public sealed class PageWikiConfiguration : ConfigurationEntiteAuditable<PageWiki>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<PageWiki> builder)
    {
        builder.ToTable("page_wiki", "wiki", t => t.HasCheckConstraint("page_wiki_numero_version_check", "numero_version >= 1"));

        builder.Property(e => e.Titre).HasMaxLength(200);
        builder.Property(e => e.Contenu).HasDefaultValueSql("''");
        builder.Property(e => e.Ordre).HasDefaultValueSql("0");
        builder.Property(e => e.NumeroVersion).HasDefaultValueSql("1");

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Parent).WithMany().HasForeignKey(e => e.ParentId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.ProjetId, e.ParentId, e.Ordre }, "ix_page_wiki_projet");
        builder.HasIndex(e => e.ParentId, "ix_page_wiki_parent");
    }
}
