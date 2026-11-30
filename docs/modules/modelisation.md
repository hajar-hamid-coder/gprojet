# Module Modélisation (P10)

## Dogfooding : la plateforme se décrit elle-même (P10-T06)

### Objet

Vérifier que le métamodèle, la transformation MCD → MLD (`TransformationMcdMld`) et le générateur de MPD (`GenerateurMpdPostgres`) savent redonner le
schéma de la plateforme elle-même (`database/01-schema.sql`, 102 tables), et consigner tout ce qu'ils ne savent pas exprimer.

### Méthode

La chaîne est entièrement rejouée par le test d'intégration `ModelePlateformeTests` (pg-test, deux bases jetables `gp_mpd_*` supprimées à la fin) :

1. `database/01-schema.sql` est chargé dans une base vierge, son catalogue lu par `LecteurCataloguePostgres` ;
2. rétro-ingénierie (`RetroIngenierieMcd`) : 86 entités, 5 associations N:N, 173 associations binaires, énumérations ;
3. ajustements déclaratifs (`tests/Gprojet-Backend.Tests/Integration/AjustementsModelePlateforme.cs`, voir plus bas) ;
4. export au format d'échange versionné (format 1) : **`database/modele-plateforme.json`**, le modèle de la plateforme ; le test exige que le fichier du
   dépôt soit celui que la chaîne régénère, octet par octet ;
5. contrôle de cohérence : aucun défaut de gravité ERREUR ;
6. MLD (types physiques de `modelisation.correspondance_type`, cible POSTGRESQL) : 102 tables ; MPD : **`database/modele-plateforme.sql`** (vérifié octet
   par octet, génération déterministe) ;
7. le MPD est chargé dans la seconde base, et les deux catalogues sont comparés avec les requêtes de `scripts/comparer-schema.py` (portées à
   l'identique dans `ComparateurSchema`, car la CI n'a ni psql ni Python) ; la liste des écarts doit être exactement **`database/modele-plateforme.ecarts.txt`**,
   et leur répartition par catégorie celle du tableau ci-dessous.

Un second test (`ModelisationApiTests.Modele_de_la_plateforme_du_depot_importe_sans_erreur_redonne_le_MPD_du_depot`) importe
`database/modele-plateforme.json` par l'API (`POST …/modeles/import`) : modèle créé sans défaut ERREUR, MLD persisté de 102 tables, et script
`GET …/mpd/sql` identique à `database/modele-plateforme.sql`.

Après une évolution voulue du schéma ou du générateur : `GP_REGENERER_MODELE_PLATEFORME=1 dotnet test --filter ModelePlateformeTests` réécrit
les trois fichiers, puis on relit le diff et on met à jour la répartition (test et présent document).

### Commande de validation et résultat

```
python scripts/comparer-schema.py --gauche database/01-schema.sql --droite database/modele-plateforme.sql
```

`--gauche` / `--droite` (ajoutés en P10-T06) chargent chacun des deux scripts, seul et sans données, dans une base vierge de pg-test (`cmp_gauche`,
`cmp_droite`), puis appliquent **les mêmes requêtes, la même exclusion** (`__EFMigrationsHistory`, schéma `quartz`) que le mode par défaut, qui
reste inchangé (`0 écart` pour la migration EF, `--auto-test` toujours vert). Aucune exclusion n'a été ajoutée pour P10-T06.

Résultat (2026-11-30, P17-T02) : objets comparés côté référence : schéma=14, extension=2, relation=103, colonne=1587, contrainte=1304, index=347, trigger=1,
fonction=1, lignes=102 ; **1095 écarts**, code de sortie 1 (P17-T02 : table `commun.vue_enregistree`, 13 colonnes, 2 clés étrangères, 1 CHECK d'énumération, 2 index). La sortie est identique, ligne pour ligne, à `database/modele-plateforme.ecarts.txt`.

En lecture sémantique (appariement par table + définition, nom ignoré), ces 1095 lignes se ramènent à :

- **314 objets identiques au nom près** (207 clés étrangères, 96 CHECK d'énumération, 11 index uniques), soit 628 lignes : toutes les clés étrangères
  (colonnes, cible, `ON DELETE`) et tous les CHECK d'énumération sont restitués ;
- **467 lignes d'écarts de fond**, tous dus à ce que le métamodèle ou le générateur ne savent pas exprimer (détail ci-dessous) ;
- aucun écart où le schéma régénéré serait **plus strict** que la référence (c'est l'objet de l'ajustement « unicités conditionnelles »).

### Ajustements apportés au modèle rétro-ingéniéré

Tous sont dans `AjustementsModelePlateforme` (code de test versionné, chaque cible nommée, échec si elle n'existe plus) :

| Ajustement | Effet sur le SQL | Raison |
|---|---|---|
| Modules : nom lisible et espace de noms relatif au namespace racine `Gprojet` (`org` → `Organisation`…) | aucun | modules métier de CLAUDE.md ; convention du générateur (P11-T07) : `{racine}.Backend.Entities.{module}` redonne `Gprojet.Backend.Entities.Organisation` |
| `commun.historique` sans jeton de concurrence (P11-T07) | aucun (`xmin` est une colonne système) | l'historique est en ajout seul : le code réel ne lui donne pas de jeton |
| Nature d'association déduite de la règle : CASCADE → composition, SET NULL → agrégation (94 et 42 associations) | aucun (R8 redonne le même `ON DELETE`) | la nature porte l'intention, la règle n'en est que la conséquence |
| 4 unicités conditionnelles retirées : `org.rattachement.agent_id` (`WHERE date_fin IS NULL`), `planif.statut_workflow.workflow_id` (`est_initial`), `planif.workflow.type_element` (`est_defaut`), `projet.affectation_projet.projet_id` (`est_active`) | 4 index uniques en moins | la rétro-ingénierie les lit comme des unicités simples ; le schéma régénéré interdisait alors, par exemple, plus d'un rattachement par agent, historique compris |
| 5 énumérations non reconnues déclarées : `modele_domaine.sgbd_cible`, `config_generation.stack_back` / `stack_front` / `architecture` (IN à une valeur, normalisé `col = 'X'` par PostgreSQL), `patte.card_min` (IN numérique, stockage ENTIER, codes ZERO / UN) | 5 CHECK régénérés, de même définition normalisée | intention exprimée par `CHECK (col IN (…))` dans 01-schema.sql |

Déjà fidèles sans ajustement : rôles des pattes (noms des colonnes de FK, réflexives), règles `ON DELETE`, options audit / suppression logique
(colonnes présentes) et concurrence (`xmin`, option par défaut, sauf l'historique), longueurs `varchar`, précisions `numeric`, valeurs par défaut de la liste blanche,
nullabilité, les 102 tables et leurs 1587 colonnes au type près.

### Écarts irréductibles

Nombre de lignes de `database/modele-plateforme.ecarts.txt` par cause (total 1095) :

| Catégorie | Lignes | Écart | Justification | Conséquence pour le générateur |
|---|---:|---|---|---|
| contrainte | 414 | 207 clés étrangères : `fk_<table>_<colonne>` au lieu du nom automatique PostgreSQL (`<table>_<colonne>_fkey`) ; définition identique | convention de nommage du générateur (T03) ; le format d'échange ne porte pas les noms de contraintes (le MLD persisté permet de surcharger un nom de FK, mais ce n'est pas le modèle) | aucune ; une convention de nommage paramétrable serait à décider si l'on veut 0 écart nominal |
| contrainte | 192 | 96 CHECK d'énumération : `ck_<table>_<colonne>` au lieu de `<table>_<colonne>_check` ; définition identique | idem | idem |
| contrainte | 93 | CHECK métier absents : bornes (`BETWEEN 0 AND 100`, `> 0`), ordre de dates, `a <> b`, implications (`statut <> 'REJETEE' OR motif IS NOT NULL`), motifs regex, `num_nonnulls`, `EXTRACT(isodow …)`, `cardinality(evenements) >= 1 AND evenements <@ ARRAY[…]` (`webhook_sortant`, P16-T05) | le métamodèle n'a pas de contrainte d'entité ; `valeur_min` / `valeur_max` / `regex_validation` de l'attribut sont des règles d'interface, non traduites en SQL | à envisager : traduire `valeur_min` / `valeur_max` / `regex_validation` en CHECK, et une « contrainte d'entité » (expression) pour le reste |
| index | 22 | 11 index uniques identiques au nom près (`ux_entite_code` au lieu de `ux_entite_organisationnelle_code`…) | convention de nommage `ux_<table>_<colonnes>` | aucune |
| index | 160 | index non uniques absents (dont 2 GiST sur `ltree`) ; 157 portent sur au moins une colonne `*_id` | `INDEX_ENTITE` existe dans le métamodèle mais n'est traduit ni par la transformation MCD → MLD ni par le MPD ; `index_attribut` ne peut viser qu'un attribut, pas une colonne de FK issue d'une patte ; pas de méthode d'index | **à faire** : traduire `INDEX_ENTITE` (artefact « INDEX → CREATE INDEX » de 03-mcd.md), permettre un index sur une patte, indexer d'office les colonnes de FK |
| index | 51 | index uniques multi-colonnes absents (`(module_id, nom_technique)`, `(agent_id, semaine_debut)`, `(agent_id, cible, nom)` de `vue_enregistree`, P17-T02…) | même cause (unicité composite = `INDEX_ENTITE` unique, non traduit ; la plupart mêlent une colonne de FK) | idem |
| index | 4 | unicités conditionnelles retirées par ajustement (voir ci-dessus) | prédicat métier non exprimable | à envisager : prédicat sur `INDEX_ENTITE` ; côté rétro-ingénierie, ignorer ces index au lieu d'en faire des unicités |
| index | 4 | `ux_agent_keycloak` (`WHERE keycloak_sub IS NOT NULL`) et `ux_entite_responsable` (`… IS NOT NULL AND NOT est_supprime`) : régénérés `WHERE NOT est_supprime` sous un autre nom | le générateur ne produit que le filtre `WHERE NOT est_supprime` ; pour `responsable_id` c'est équivalent (NULL jamais en collision) ; pour `keycloak_sub`, la référence compte aussi les lignes supprimées | aucune (écart de forme) |
| index | 4 | `ux_ticket_numero` : régénéré `WHERE NOT est_supprime`, la référence est totale ; de même `ux_jeton_acces_empreinte` (empreinte SHA-256 d'un jeton, P16-T05) ; de même `ux_vulnerabilite_ticket` (1:1 avec le ticket, P15-T01), régénéré sous le nom `ux_vulnerabilite_ticket_id` (2 lignes) | le générateur rend partielle toute unicité d'une table à suppression logique | à envisager : option « unicité totale » |
| index | 1 | `ux_agent_email` sur `lower(email)` absent | pas d'index sur expression | à envisager avec la traduction de `INDEX_ENTITE` |
| index | 4 | index GIN plein texte `ix_projet_recherche`, `ix_tache_recherche`, `ix_ticket_recherche`, `ix_agent_recherche` (`to_tsvector('french', …)`, recherche globale P17-T01) absents | pas d'index sur expression ni de méthode GIN dans le métamodèle | à envisager avec la traduction de `INDEX_ENTITE` (méthode d'index + expression) |
| colonne | 94 | énumérations en `varchar(30)` au lieu de `varchar(n)` (n de 1 à 20) | la correspondance ENUM → `varchar(30)` est fixe ; la longueur d'un attribut ENUM est ignorée | à envisager : longueur d'énumération = plus long code, ou longueur de l'attribut |
| colonne | 37 | `integer` au lieu de `smallint` (34) ou `bigint` (`piece_jointe.taille_octets`, `depot_gitlab.groupe_gitlab_id` et `depot_gitlab_id`) | type logique ENTIER unique → `integer` | à envisager : taille d'entier (court / long) |
| colonne | 4 | `varchar(n)` au lieu de `char(n)` (empreintes SHA, `commit_sha`) | pas de texte à longueur fixe | aucune (équivalent fonctionnel) |
| colonne | 2 | `text` au lieu de `ltree` (`entite_organisationnelle.chemin`, `projet.chemin_entite`) | type propre à une extension | à envisager : type physique libre par attribut (surcharge) |
| colonne | 1 | `text` au lieu de `inet` (`historique.adresse_ip`) | idem | idem |
| colonne | 2 | `jsonb` sans défaut au lieu de `text[]` (`transition.roles_autorises`, avec défaut `'{}'` ; `webhook_sortant.evenements`, P16-T05) | les tableaux deviennent JSON ; le défaut `'{}'::text[]` n'est pas dans la liste blanche | idem |
| colonne | 1 | `historique.id` : `uuid DEFAULT uuidv7()` au lieu de `bigint GENERATED ALWAYS AS IDENTITY` | R1 impose une PK `uuid` | aucune (choix d'architecture ; l'historique est la seule exception) |
| colonne | 1 | `element_raid.criticite` (`GENERATED ALWAYS AS (probabilite * impact) STORED`) absente | un attribut calculé n'a pas de colonne (R1) | à envisager : colonne générée stockée |
| relation | 1 | séquence `commun.historique_id_seq` absente | conséquence de l'identité ci-dessus | aucune |
| extension | 1 | extension `ltree` absente | le MPD ne crée pas d'extension | à envisager avec les types d'extension |
| fonction | 1 | `commun.fn_historique_lecture_seule()` absente | pas de code procédural dans le métamodèle | aucune (hors périmètre du générateur de MPD : script complémentaire) |
| trigger | 1 | `tg_historique_lecture_seule` absent | idem | idem |

Non comparés par `comparer-schema.py` et donc hors écarts : ordre des colonnes, commentaires SQL, propriétaires et droits.
