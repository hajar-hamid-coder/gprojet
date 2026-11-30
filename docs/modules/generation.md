# Module Génération (P11)

## Dogfooding : générer le squelette de GestionProjet (P11-T07)

### Objet

Générer, avec le moteur et les templates embarqués (P11-T01 à T06), l'application **complète** (backend, front, socle) décrite par le modèle de la
plateforme (`database/modele-plateforme.json`, P10-T06), vérifier qu'elle compile et démarre, puis la comparer au code réel de GestionProjet :
structure à deux projets, couches, modules, entités, configuration EF, DTO. Chaque écart reçoit une décision : **corrigé** (template, modèle de rendu
ou modèle de la plateforme corrigé) ou **assumé** (limite du métamodèle ou du générateur, ou code manuel légitime absent du modèle).

### Méthode

Tout est rejoué par le test d'intégration `DogfoodingGenerationTests` (`tests/Gprojet-Backend.Tests/Integration/`, pg-test, aucun fichier écrit
dans le dépôt hors mode régénération) :

1. `ModelePlateformeEnMemoire` charge `database/modele-plateforme.json` en mémoire (inverse de l'export : clés logiques → identifiants), sans base ;
   contrôle de cohérence sans ERREUR ;
2. `MoteurGeneration.Generer` avec tous les templates embarqués (namespace racine `Gprojet` : projets `Gprojet-Backend` et `Gprojet-Front`, espaces
   de noms `Gprojet.Backend.*`, comme le dépôt) ; les fichiers sont écrits dans un dossier temporaire supprimé à la fin ;
3. `dotnet build Gprojet.slnx -warnaserror -c Release` de la solution générée ;
4. les 13 règles de couches du dépôt (`ReglesDeCouches`, NetArchTest) sur la DLL produite, puis `dotnet test` des tests générés (architecture et bUnit) ;
5. le script `database/01-schema.sql` généré est appliqué sur une base vierge dédiée de pg-test (`gp_dog_*`, supprimée à la fin) ; l'API générée est
   démarrée sur un port libre (mode développement explicite) : `/health` puis **chaque** liste `GET /api/{schéma}/{pluriel}` doivent répondre 200 ;
6. `ComparateurDogfooding` compare le squelette au code réel (lecture seule des deux côtés) et produit une ligne par écart, `[CODE] élément : détail`,
   triée en ordinal : la liste doit être exactement **`docs/modules/generation.ecarts.txt`** ;
7. le présent document doit porter les chiffres de l'exécution (tableau « Résultat ») et, pour chaque code d'écart, son nombre exact et sa décision
   (tableau « Écarts restants ») : le test les relit.

Ce que compare `ComparateurDogfooding` :

| Axe | Moyen | Appariement |
|---|---|---|
| Projets de la solution | fichiers `*.csproj` sous `src/` et `tests/` | chemin du projet |
| Couches et modules | dossiers de 1er et 2e niveau de chaque projet `src/` (hors `bin`, `obj`, `wwwroot`, `Properties`) | nom de dossier |
| Entités | modèles EF de conception, sans base (`GpDbContext` ; DbContext généré chargé dans un `AssemblyLoadContext` isolé et déchargeable, EF Core et Npgsql partagés) | table `schéma.table`, puis colonne |
| Propriétés | nom, type CLR, nullabilité EF de la propriété de chaque colonne | colonne |
| Navigations | noms des navigations et navigations « skip » | nom |
| Configuration EF | FK (table cible, nom de contrainte, `DeleteBehavior`), index (colonnes, unicité, filtre), CHECK | colonnes de la FK, nom d'index, nom de CHECK |
| DTO | les quatre DTO générés par entité (`{X}Dto`, `Creer{X}Dto`, `Modifier{X}Dto`, `{X}ListeDto`) cherchés dans `*.Contracts.*` réels ; propriétés `nom:type` | nom du type |

### Commandes

```
python scripts/pg-test.py demarrer --vide
dotnet test tests/Gprojet-Backend.Tests --filter "FullyQualifiedName~DogfoodingGenerationTests|FullyQualifiedName~TemplatesDogfoodingTests"
python scripts/pg-test.py arreter
```

Après une évolution voulue (templates, modèle de la plateforme ou code réel) : `GP_REGENERER_DOGFOODING=1` réécrit `docs/modules/generation.ecarts.txt` ;
on relit le diff, puis on met à jour les deux tableaux ci-dessous (le test échoue tant qu'ils ne correspondent pas).

### Résultat

| Mesure | Valeur |
|---|---|
| Fichiers générés : Backend (racine du projet) | 3 |
| Fichiers générés : Backend Common | 4 |
| Fichiers générés : Backend Contracts | 666 |
| Fichiers générés : Backend Entities | 193 |
| Fichiers générés : Backend Infrastructure | 2 |
| Fichiers générés : Backend Mapping | 95 |
| Fichiers générés : Backend Orchestration | 96 |
| Fichiers générés : Backend Repositories | 384 |
| Fichiers générés : Backend Services | 191 |
| Fichiers générés : Backend Web | 98 |
| Fichiers générés : Front | 588 |
| Fichiers générés : Socle (racine, database, deploy) | 12 |
| Fichiers générés : Tests | 99 |
| Fichiers générés (total) | 2431 |
| Compilation -warnaserror (erreurs / avertissements) | 0 / 0 |
| Règles de couches du dépôt sur la DLL générée | 13 / 13 |
| Tests d'architecture générés réussis | 13 |
| Tests bUnit générés réussis | 380 |
| Listes GET de l'API générée en 200 (base vierge) | 95 / 95 |
| Écarts avec le code réel | 2065 |

Lecture : 95 entités (une par table d'entité du modèle) produisent chacune entité, configuration EF, 4 DTO et 2 validateurs, mapper, repository
(interface et implémentation), service (interface et implémentation), orchestrateur, contrôleur, et côté front client d'API, service, modèle de
formulaire, pages liste / détail / édition, textes et test bUnit ; 95 énumérations produisent leur type entité, leur homologue de contrat et leur
conversion EF. Ce qui concorde **exactement** avec le code réel : les 4 projets de la solution, les 9 dossiers de couches du backend, les 7 modules métier de chaque couche du backend (13 dans `Entities` : `Wiki`, P16-T01, a son API mais pas encore de front, comme `Qualite` et `Securite` ; `Conception`, P14-T01, n'a encore ni API ni front, de même que `Qualite` et `Securite`, P15-T01 (leurs API : P15-T02 à T04) ; `Cadrage` et `Exigences` (P14-T02 à T04) ont leur API et leurs pages, le front rangeant clients d'API et services à plat, cf. `STRUCT-MODULE`),
les noms des 94 classes d'entité, le nom de propriété, la nullabilité et la présence de chacune des colonnes (une seule exception, la colonne
générée `criticite`), toutes les FK (mêmes colonnes, même table cible, même `ON DELETE`).

### Corrections apportées

Révélées par la première génération du modèle de la plateforme (avant correction : la solution ne compilait pas, ou s'écartait du réel sans
raison). Chaque correction est couverte par un test de régression ; le nombre est celui mesuré avant correction.

| Code | Avant | Décision | Correction et test |
|---|---|---|---|
| `MOD-NAMESPACE` | 6 | corrigé | Les 6 modules avaient un espace de noms absolu (`Gprojet.Backend.Organisation`) et le modèle la racine `Gprojet.Backend`, alors que le générateur attend un espace de noms de module **relatif** à la racine (`{racine}.Backend.Entities.{module}`) : namespaces `Gprojet.Backend.Backend.…`, dossiers `Contracts/Gprojet.Modelisation`. Défaut du modèle, corrigé à la source : `RetroIngenierieMcd` produit `Pascal(schéma)`, `AjustementsModelePlateforme` le nom du module, `ModelePlateformeTests` la racine `Gprojet` ; `database/modele-plateforme.json` régénéré (seuls ces 7 champs changent ; SQL et 630 écarts du P10-T06 inchangés). Test : `RetroIngenierieMcdTests` (espaces de noms `Org`, `Projet`). |
| `GEN-MEMBRE-ENUM` | 4 | corrigé | Erreurs CS1001 : la valeur `1` de `patte_card_max` donnait le membre C# `1`. `ModeleRendu` : membre = PascalCase du code, préfixé de `Valeur` s'il ne commence pas par une lettre (`Valeur1`) ; le code SQL reste `1` dans la conversion. Test : `TemplatesDogfoodingTests.Code_de_valeur_qui_ne_commence_pas_par_une_lettre_donne_un_membre_Valeur_prefixe`. |
| `GEN-JETON-VERSION` | 15 | corrigé | Erreurs CS0100 / CS0102 sur `ModeleDomaine`, `Diagramme`, `TemplateGeneration` : leur attribut métier `version` entrait en collision avec le jeton de concurrence `Version` des DTO et du formulaire front. Nouvelle variable de rendu `entite.jeton` (`Version`, ou `VersionLigne` si la lignée a un attribut `Version`, comme `EntiteAuditable.VersionLigne` du code réel), utilisée par les templates DTO lecture / modification, mapper, orchestrateur et formulaire front. Test : `TemplatesDogfoodingTests.Attribut_version_ne_masque_pas_le_jeton_de_concurrence_qui_devient_VersionLigne`. |
| `GEN-NAVIGATION-DOUBLON` | 71 | corrigé | Erreurs CS0102 / CS0229 : 14 navigations en double sur 8 entités (`Agent.Projets` par `chef_projet_id` et `createur_id`, `Entite.Entites`, `TableBd.CleEtrangeres`…). `ModeleRendu` calcule les noms de navigation une fois pour tout le modèle : un nom déjà pris (autre navigation, attribut, `Id`, nom de la classe) reçoit le rôle de la patte source (`ProjetsChefProjet`, `ProjetsCreateur`), sinon le nom de l'association, sinon un numéro ; la navigation réciproque (`inverse`) lit le même nom. Sans collision le nom brut est gardé (modèle d'exemple inchangé). Test : `TemplatesDogfoodingTests.Deux_associations_vers_la_meme_cible_donnent_des_navigations_distinctes_par_role_puis_par_association`. |
| `MOD-CONCURRENCE` | 1 | corrigé | `commun.historique` avait un jeton `xmin` généré, absent du code réel (historique en ajout seul) : la rétro-ingénierie ne voit pas `xmin` (colonne système) et met la concurrence par défaut. Ajustement déclaratif dans `AjustementsModelePlateforme` (aucun effet sur le SQL, voir docs/modules/modelisation.md). Test : `ModelePlateformeTests` (modèle régénéré octet par octet). |

Aucune correction n'est un contournement dans le test : le squelette compile parce que le rendu et le modèle sont corrects.

### Écarts restants

Nombre de lignes de `docs/modules/generation.ecarts.txt` par code (total 2065), toutes **assumées** :

| Code | Nombre | Décision | Justification |
|---|---|---|---|
| `STRUCT-COUCHE` | 2 | assumé | Front : `Auth` (BFF Keycloak / OIDC, H-198 : le front généré n'a pas d'authentification) et `State` (état applicatif propre aux pages spécifiques) n'existent que dans le code réel. |
| `STRUCT-MODULE` | 70 | assumé | 40 dossiers du réel absents du généré : modules sans table propre (`Generation`, `Reporting`) et technique manuelle (`Common/Webhooks` et `Infrastructure/Webhooks` : signature, garde SSRF, file et envoi des webhooks sortants, P16-T05 ; `Infrastructure/Authentification`, `Courriel`, `Jobs` Quartz, `Gitlab` (client, webhooks, P12), `Qualite` de `Common` et d'`Infrastructure` (client SonarQube optionnel, P15-T03), `Stockage`, `Deploiement` (sonde de santé), `Evenements`, `Web/Hubs` SignalR, `Repositories/Migrations`, `Audit`…). 24 dossiers générés absents du réel : le front réel range ses clients d'API et services à plat (pas de sous-dossier par module) et n'a pas de pages ni de modèles `Commun` ; le générateur range tout par module, de façon uniforme (16 `Api`, `Services`, `Models`, `Pages` de `Commun`, `Deploiement`, `Modelisation`, `Organisation`, `Planification`, `Projets`, `Temps`, plus `Api` et `Services` de `Cadrage`, de `Exigences` et de `Conception`, et les 4 dossiers front `Api`, `Models`, `Pages`, `Services` de `Wiki` (P16-T01 : API seule, pages au P16-T02 ou plus tard) : 26 ; la conception des écrans, P14-T05, range elle aussi ses clients d'API et services à plat) ; le module `Conception` (P14-T01 : modèle et migration seulement) n'a pas encore de dossier `Contracts`, `Mapping`, `Orchestration`, `Repositories`, `Services` ni, côté front, `Api`, `Models`, `Pages`, `Services` (9 ; ses configurations EF sont sous `Repositories/Configurations`) ; `Securite` a désormais son API (P15-T04 : vulnérabilités ; P15-T05 : checklists et menaces) : seuls ses dossiers front `Api`, `Models`, `Pages`, `Services` restent absents du réel (4) ; `Qualite` a désormais son API et ses pages (P15-T02) : seuls ses clients d'API et services front, rangés à plat, restent absents du réel (2). |
| `STRUCT-PROJET` | 1 | assumé | Solution : `tests/Gprojet-E2E.Tests` (parcours critiques de bout en bout dans un navigateur, P17-T08) n'existe que dans le code réel. Le générateur produit les deux projets de tests (backend, front) ; un projet E2E dépend de l'outillage navigateur et du déploiement de l'application, hors du métamodèle. |
| `ENT-TABLE` | 6 | assumé | `org.agent_competence`, `planif.baseline_tache`, `planif.dependance_tache`, `modelisation.index_attribut`, `planif.sprint_membre` (disponibilité d'un agent sur un sprint, P16-T03), `planif.vote_poker` (vote de planning poker, P16-T03) : associations N:N **porteuses** (attributs sur l'association), non mappées par le générateur (H-194) ; leur table est bien dans le SQL généré. Le code réel en fait des classes. |
| `ENT-CLASSE` | 1 | assumé | `modelisation.entite_interface` : N:N pure, mappée par le générateur en navigations « skip » (`UsingEntity`, sans classe) ; le code réel en fait une classe `EntiteInterface`. Les deux sont valides. |
| `ENT-COLONNE` | 1 | assumé | `projet.element_raid.criticite` : colonne générée (`GENERATED ALWAYS AS … STORED`). Le métamodèle marque l'attribut calculé mais ne porte pas l'expression : le générateur ne le mappe pas (pas de `HasComputedColumnSql` possible). |
| `ENT-PROPRIETE-TYPE` | 138 | assumé | 94 énumérations nommées par la rétro-ingénierie `{table}_{colonne}` (`ProjetStatut`) au lieu du nom du domaine choisi à la main (`StatutProjet`) : le schéma ne porte pas ce nom. 31 `smallint` et 4 `bigint` (dont `historique.id`, les 2 identifiants GitLab de `depot_gitlab`, identité 64 bits contre la convention PK `uuid` du générateur) et 1 `inet` : le métamodèle n'a qu'`ENTIER` et pas de type adresse. 4 `jsonb` lus en `string` ou `List<string>` par le code réel contre `JsonDocument` généré, et 1 `text[]` (`webhook_sortant.evenements`, P16-T05) lu en `List<string>` contre `JsonDocument` généré. 2 `type_cible` : énumération du code réel sans `CHECK` en base, donc texte dans le modèle. 1 `patte.card_min` : énumération `ZERO` / `UN` déclarée au P10-T06 (même CHECK), entier dans le code réel. |
| `ENT-NAVIGATION` | 174 | assumé | 160 navigations générées absentes du réel : le générateur déclare les deux sens de chaque association navigable ; le code manuel ne déclare que celles qu'il utilise. 14 du réel absentes du généré : 6 vers les N:N porteuses non mappées (H-194), et 8 nommées ou déclarées à la main (`RegleAutomatisation.Actions`, P16-T04, `Commentaire.Enfants`, `Projet.ConfigGenerations`, `Ecran.Champs`, `Ecran.Actions`, `PlanTest.Cas`, `CampagneTest.Executions`, `ChecklistSecurite.Points`). |
| `EF-FK-NOM` | 193 | assumé | Convention de nommage du MLD (`fk_{table}_{colonne}`) contre les noms par défaut de PostgreSQL (`{table}_{colonne}_fkey`) du schéma de référence : déjà justifié au P10-T06 (docs/modules/modelisation.md). Mêmes colonnes, même cible, même `ON DELETE` partout. |
| `EF-INDEX` | 225 | assumé | 218 index du réel absents du généré : index sur FK, partiels (`WHERE NOT est_supprime`, prédicats métier), d'expression ou de recherche ; le métamodèle n'exprime un index que sur des attributs, sans prédicat (le modèle de la plateforme n'en porte que 2), écarts déjà listés au P10-T06. 7 index uniques générés absents du réel : unicités d'attribut nommées `ux_{table}_{colonne}` par le MLD là où le réel les nomme autrement (`ux_agent_keycloak`, filtré ; `ux_vulnerabilite_ticket`, P15-T01). |
| `EF-INDEX-DEFINITION` | 11 | assumé | Index uniques du réel filtrés `WHERE NOT est_supprime`, générés sans filtre (H-193 ; H-179 pour les prédicats métier retirés). |
| `EF-CHECK` | 278 | assumé | Noms : `ck_{table}_{colonne}` du MLD (95) contre les noms par défaut de PostgreSQL (183), et CHECK métier du réel que le métamodèle n'exprime pas (bornes croisées, dates ordonnées…) : écarts du P10-T06. |
| `DTO-ABSENT` | 287 | assumé | Les DTO du réel sont des DTO de cas d'usage (`Saisie{X}Dto` commun à la création et à la modification, DTO de projection), pas le quatuor CRUD générique : 88 `Creer{X}Dto`, 88 `Modifier{X}Dto`, 95 `{X}ListeDto` et 16 `{X}Dto` n'existent pas sous ce nom. |
| `DTO-PROPRIETE` | 678 | assumé | Sur les DTO de même nom : 473 propriétés générées absentes du réel (audit, FK, libellés de liste déroulante, `Version`, exposés uniformément) et 205 du réel absentes du généré (collections imbriquées `Statuts`, `Phases`, `Etat`…, champs calculés, énumérations renommées, cf. `ENT-PROPRIETE-TYPE`). |

### Imports Jira, Redmine, Trello, CSV et Excel (P16-T06)

Aucune table ni entité : les 7 DTO de `Contracts/Planification` (`ImporterProjetDto`, `RapportImportDto`, `ElementImporteDto`, `CorrespondanceStatutDto`, `FormatImport`, `LimitesImport`, validateur), `ImportOrchestrator`, `ImportsController`, `ImportMapper` et le sous-dossier `Services/Planification/Importation` (lecteurs de fichiers, plan, correspondance des statuts) sont écrits à la main, sans homologue généré : ils ne créent aucun écart (`generation.ecarts.txt` régénéré avec `GP_REGENERER_DOGFOODING=1`, aucun changement) et les chiffres ci-dessus sont inchangés.

### Recherche globale et palette de commandes (P17-T01)

Aucune table ni colonne : 4 index GIN d'expression (`ix_projet_recherche`, `ix_tache_recherche`, `ix_ticket_recherche`, `ix_agent_recherche`, `to_tsvector('french', …)`) sont déclarés par `HasIndex(...).HasMethod("gin").IsTsVectorExpressionIndex("french")` et créés par la migration `RechercheGlobale` ; ils s'ajoutent aux écarts `EF-INDEX` (+4, 2053 lignes, `generation.ecarts.txt` régénéré avec `GP_REGENERER_DOGFOODING=1`). Le DTO `ResultatRechercheDto`, `RechercheOrchestrator`, `RechercheController`, `RechercheMapper`, `RechercheService` et `RechercheRepository` (lecture seule, projections) sont écrits à la main, sans homologue généré : ils ne créent aucun autre écart.

### Vues enregistrées et filtres avancés (P17-T02)

Une table, `commun.vue_enregistree` (modèle de la plateforme et MLD régénérés, `modele-plateforme.*` à 102 tables), donc une entité de plus : 95 entités, 95 énumérations, 95 / 95 listes GET, et 11 écarts de plus (2064 lignes, `generation.ecarts.txt` régénéré avec `GP_REGENERER_DOGFOODING=1`) : les modules front `Commun` (pages et modèles de formulaire) existent désormais dans le réel, donc 2 `STRUCT-MODULE` de moins ; 4 `DTO-ABSENT`, 2 `EF-CHECK` et 2 `EF-FK-NOM` (noms de contraintes), 2 `EF-INDEX` (index unique composite et index partiel sur `partage_entite_id`), 2 `ENT-NAVIGATION` (`Agent.VueEnregistrees`, `EntiteOrganisationnelle.VueEnregistrees`, générées et absentes du réel) et 1 `ENT-PROPRIETE-TYPE` (`CibleVue` réel contre `VueEnregistreeCible` généré). Le langage de requête (`Services/Commun/Vues` : lexeur, analyseur, catalogue de champs, constructeur de prédicat), `VueService`, `VueRepository`, `VueOrchestrator`, `VuesController`, `VueMapper` et les DTO `SaisieVueDto`, `SaisieRequeteDto`, `VueDto`, `LigneVueDto`, `AnalyseRequeteDto`, `ChampVueDto`, `CibleDeVue`, `LimitesVue` sont écrits à la main, sans homologue généré : ils ne créent aucun autre écart.

### Fiche écran dans le modèle de rendu (P14-T05)

Quand un écran du projet est lié à une entité du modèle généré (`conception.ecran.entite_id`), le modèle de rendu expose `entite.ecran` (null sinon) : numéro, nom, type, statut, `champs` (dans l'ordre de la fiche : libellé, nom technique, `propriete` de l'attribut lié, composant, `est_obligatoire` effectif hérité de l'attribut, longueur) et `actions`. Le template embarqué `front-page-edition` boucle d'abord sur les champs de la fiche liés à un attribut, puis ajoute à la suite les attributs absents de la fiche (ordre du modèle : un formulaire ne perd jamais un attribut) et marque obligatoire (`aria-required`) tout champ obligatoire dans l'attribut ou dans la fiche. Sans fiche, la sortie est strictement inchangée (test `FicheEcranGenerationTests`). Le moteur reste pur : les fiches sont lues par `IGenerationRepository.ListerEcransAsync` et passées à `MoteurGeneration.Generer`. Si le modèle généré est une autre version que celle de l'entité liée, aucune fiche ne correspond (les identifiants d'entités diffèrent).

### Limites connues et pistes

- **Héritage** : le modèle de la plateforme n'en a pas (le schéma n'en montre pas), le dogfooding ne compile donc aucune hiérarchie TPH / TPT / TPC
  (H-195 reste ouverte ; piste : un mini-modèle d'héritage dans `GenerationBackendCompileTests`).
- **N:N porteuses et n-aires** (H-194) et **méthodes** du métamodèle : pas encore générées.
- **Unicités et index** : pas de filtre `NOT est_supprime` sur les unicités (H-193), pas de prédicat, pas d'index sur FK ; piste : un prédicat dans le
  métamodèle d'index.
- **Types physiques** : pas de `smallint`, `bigint`, `inet`, colonne générée ; piste : enrichir `TypeLogique` ou une surcharge de type physique par attribut.
- **Front** : pas d'OIDC (H-198), pas d'icônes ni de police binaires (H-200), pluriels de routes calculés mot à mot (`entite-organisationnelles`).
- **Comparaison** : la nullabilité des propriétés de DTO de type référence n'est pas comparée (type CLR seul) ; les pages et composants Razor ne sont
  comparés que par dossier.
- Les noms d'énumérations (`ENT-PROPRIETE-TYPE`) se corrigeraient en renommant les énumérations du modèle (ajustements déclaratifs) : non fait, pour
  garder le modèle fidèle à ce que la rétro-ingénierie lit du schéma.
