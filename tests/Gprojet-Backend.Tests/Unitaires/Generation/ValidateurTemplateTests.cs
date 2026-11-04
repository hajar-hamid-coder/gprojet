using FluentAssertions;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Generation;

namespace Gprojet.Backend.Tests.Unitaires.Generation;

/// <summary>Rendu d'essai d'un template (P11-T06) sur le modèle d'exemple, dans le bac à sable du moteur.</summary>
public sealed class ValidateurTemplateTests
{
    private static DefinitionTemplate Candidat(string contenu, string chemin = "out/{{ entite.classe }}.txt", PorteeTemplate portee = PorteeTemplate.Entite) =>
        new("essai", CoucheTemplate.Dto, portee, chemin, contenu, OrigineTemplate.Projet);

    private static IReadOnlyList<ErreurGeneration> Valider(DefinitionTemplate t) => ValidateurTemplate.Valider(t, MoteurGenerationTests.Types);

    [Fact]
    public void Tous_les_templates_embarques_sont_valides_sur_le_modele_d_exemple()
    {
        foreach (var t in TemplatesEmbarques.Tous)
        {
            Valider(t with { Origine = OrigineTemplate.Projet }).Should().BeEmpty($"le template {t.Nom} doit rendre sans erreur");
        }
    }

    [Fact]
    public void Template_valide_sans_erreur()
    {
        Valider(Candidat("// {{ entite.classe }} {{ entite.nom_technique }}")).Should().BeEmpty();
    }

    [Fact]
    public void Erreur_de_syntaxe_rapportee_avec_ligne_et_colonne()
    {
        var erreurs = Valider(Candidat("ligne 1\n{{ if }}\n"));
        erreurs.Should().NotBeEmpty();
        erreurs.Should().OnlyContain(e => e.Ligne != null && e.Colonne != null && e.Template == "essai");
        erreurs[0].Ligne.Should().Be(2);
    }

    [Fact]
    public void Variable_inconnue_et_acces_interdit_rapportes_au_rendu()
    {
        Valider(Candidat("a\nb {{ inconnue.x }}")).Should().HaveCount(2).And.OnlyContain(e => e.Ligne == 2); // une erreur par entité de l'exemple
        Valider(Candidat("{{ include 'x' }}")).Should().NotBeEmpty();
    }

    [Fact]
    public void Chemin_de_sortie_hors_dossier_ou_en_collision_refuse()
    {
        Valider(Candidat("x", "../{{ entite.classe }}.txt")).Should().NotBeEmpty();
        Valider(Candidat("x", "fixe.txt")).Should().ContainSingle(e => e.Message.Contains("collision")); // 2 entités sur un même chemin
    }

    [Fact]
    public void Boucle_sans_fin_interrompue_par_les_limites()
    {
        Valider(Candidat("{{ while true }}x{{ end }}")).Should().NotBeEmpty();
    }
}
