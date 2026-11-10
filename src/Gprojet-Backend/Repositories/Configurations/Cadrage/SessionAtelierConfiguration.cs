using Gprojet.Backend.Entities.Cadrage;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Cadrage;

public sealed class SessionAtelierConfiguration : ConfigurationEntiteAuditable<SessionAtelier>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<SessionAtelier> builder)
    {
        builder.ToTable("session_atelier", "cadrage", t =>
        {
            t.HasCheckConstraint("session_atelier_type_atelier_check", "type_atelier IN ('LIBRE','SWOT','CINQ_POURQUOI','PERSONA','EMPATHY_MAP','LEAN_CANVAS','MOSCOW','PARTIES_PRENANTES')");
            t.HasCheckConstraint("session_atelier_statut_check", "statut IN ('PLANIFIEE','EN_COURS','TERMINEE')");
            t.HasCheckConstraint("session_atelier_duree_minuteur_min_check", "duree_minuteur_min > 0");
            t.HasCheckConstraint("ck_session_atelier_dates", "fin_le IS NULL OR debut_le IS NULL OR fin_le >= debut_le");
        });

        builder.Property(e => e.Titre).HasMaxLength(200);
        builder.Property(e => e.TypeAtelier).HasMaxLength(20).HasDefaultValueSql("'LIBRE'");
        builder.Property(e => e.Statut).HasMaxLength(15).HasDefaultValueSql("'PLANIFIEE'");
        builder.Property(e => e.EstAnonyme).HasDefaultValueSql("false");

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Animateur).WithMany().HasForeignKey(e => e.AnimateurId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => e.ProjetId, "ix_session_atelier_projet");
        builder.HasIndex(e => e.AnimateurId, "ix_session_atelier_animateur");
    }
}
