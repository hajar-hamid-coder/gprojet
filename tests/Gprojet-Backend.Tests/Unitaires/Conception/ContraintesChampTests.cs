using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Conception;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Conception;

namespace Gprojet.Backend.Tests.Unitaires.Conception;

/// <summary>Héritage des contraintes de l'attribut par un champ d'écran (P14-T05) : fonctions pures.</summary>
public sealed class ContraintesChampTests
{
    private static Attribut Attr(TypeLogique type = TypeLogique.Texte, bool obligatoire = false, int? longueur = null) =>
        new() { Nom = "nom", NomTechnique = "nom", TypeLogique = type, EstObligatoire = obligatoire, Longueur = longueur };

    [Fact]
    public void Un_attribut_obligatoire_rend_le_champ_obligatoire_par_heritage()
    {
        var k = ContraintesChamp.Calculer(Attr(obligatoire: true), obligatoireChamp: false);
        k.Obligatoire.Should().BeTrue();
        k.ObligatoireHerite.Should().BeTrue();
        ContraintesChamp.ObligatoireAEnregistrer(Attr(obligatoire: true), demande: null).Should().BeTrue();
    }

    [Fact]
    public void Un_champ_peut_etre_plus_strict_que_son_attribut()
    {
        var k = ContraintesChamp.Calculer(Attr(obligatoire: false), obligatoireChamp: true);
        k.Obligatoire.Should().BeTrue();
        k.ObligatoireHerite.Should().BeFalse();
        ContraintesChamp.ExigerNonRelache(Attr(obligatoire: false), obligatoireDemande: true);
        ContraintesChamp.ExigerNonRelache(Attr(obligatoire: false), obligatoireDemande: false);
    }

    [Fact]
    public void Relacher_un_attribut_obligatoire_est_refuse()
    {
        var relacher = () => ContraintesChamp.ExigerNonRelache(Attr(obligatoire: true), obligatoireDemande: false);
        relacher.Should().Throw<RegleMetierException>();
        ContraintesChamp.ExigerNonRelache(Attr(obligatoire: true), obligatoireDemande: null); // absent = hérité
        ContraintesChamp.ExigerNonRelache(Attr(obligatoire: true), obligatoireDemande: true);
    }

    [Fact]
    public void Un_champ_libre_n_herite_de_rien()
    {
        var k = ContraintesChamp.Calculer(null, obligatoireChamp: false);
        k.Should().Be(new ContraintesEffectives(false, false, null, false, null, null, null, null, TypeChamp.Texte));
        ContraintesChamp.ObligatoireAEnregistrer(null, true).Should().BeTrue();
    }

    [Fact]
    public void La_longueur_du_champ_ne_depasse_pas_celle_de_l_attribut()
    {
        ContraintesChamp.Calculer(Attr(longueur: 50), false).LongueurMax.Should().Be(50);
        ContraintesChamp.Calculer(Attr(longueur: 50), false, longueurChamp: 20).LongueurMax.Should().Be(20);
        ContraintesChamp.Calculer(Attr(longueur: 50), false, longueurChamp: 80).LongueurMax.Should().Be(50);
        var depasser = () => ContraintesChamp.ExigerNonRelache(Attr(longueur: 50), null, longueurChamp: 80);
        depasser.Should().Throw<RegleMetierException>();
        ContraintesChamp.ExigerNonRelache(Attr(longueur: 50), null, longueurChamp: 50);
    }

    [Fact]
    public void Les_autres_contraintes_de_l_attribut_sont_heritees()
    {
        var enumeration = Guid.CreateVersion7();
        var a = Attr(TypeLogique.Enum);
        (a.EstUnique, a.ValeurMin, a.ValeurMax, a.RegexValidation, a.EnumerationId) = (true, "1", "9", "^x$", enumeration);
        ContraintesChamp.Calculer(a, false).Should().BeEquivalentTo(new ContraintesEffectives(false, false, null, true, "1", "9", "^x$", enumeration, TypeChamp.Liste));
    }

    [Theory]
    [InlineData(TypeLogique.Texte, TypeChamp.Texte)]
    [InlineData(TypeLogique.TexteLong, TypeChamp.ZoneTexte)]
    [InlineData(TypeLogique.Entier, TypeChamp.Nombre)]
    [InlineData(TypeLogique.Decimal, TypeChamp.Nombre)]
    [InlineData(TypeLogique.Booleen, TypeChamp.CaseACocher)]
    [InlineData(TypeLogique.Date, TypeChamp.Date)]
    [InlineData(TypeLogique.DateHeure, TypeChamp.Date)]
    [InlineData(TypeLogique.Enum, TypeChamp.Liste)]
    [InlineData(TypeLogique.Fichier, TypeChamp.Fichier)]
    [InlineData(TypeLogique.Json, TypeChamp.ZoneTexte)]
    [InlineData(TypeLogique.Uuid, TypeChamp.Texte)]
    public void Le_composant_par_defaut_derive_du_type_logique(TypeLogique type, TypeChamp attendu) =>
        ContraintesChamp.ComposantParDefaut(Attr(type)).Should().Be(attendu);

    [Fact]
    public void Le_controle_ui_de_l_attribut_l_emporte_sur_le_type_logique()
    {
        var a = Attr(TypeLogique.Texte);
        a.ControleUi = ControleUi.Zone;
        ContraintesChamp.ComposantParDefaut(a).Should().Be(TypeChamp.ZoneTexte);
        a.ControleUi = ControleUi.Case;
        ContraintesChamp.ComposantParDefaut(a).Should().Be(TypeChamp.CaseACocher);
    }
}
