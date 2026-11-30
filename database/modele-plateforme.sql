-- =============================================================================
-- MPD PostgreSQL généré depuis le MLD par GestionProjet : ne pas modifier à la main.
--   * PK id uuid DEFAULT uuidv7() ; concurrence optimiste : colonne système xmin
--   * Unicité : index uniques, partiels WHERE NOT est_supprime (suppression logique)
--   * Clés étrangères en fin de script (références circulaires et réflexives)
--   * Réexécutable : IF NOT EXISTS, une table existante n'est pas modifiée
-- Tables : 102 ; clés étrangères : 207
-- =============================================================================

CREATE SCHEMA IF NOT EXISTS cadrage;
CREATE SCHEMA IF NOT EXISTS commun;
CREATE SCHEMA IF NOT EXISTS conception;
CREATE SCHEMA IF NOT EXISTS deploiement;
CREATE SCHEMA IF NOT EXISTS exigences;
CREATE SCHEMA IF NOT EXISTS modelisation;
CREATE SCHEMA IF NOT EXISTS org;
CREATE SCHEMA IF NOT EXISTS planif;
CREATE SCHEMA IF NOT EXISTS projet;
CREATE SCHEMA IF NOT EXISTS qualite;
CREATE SCHEMA IF NOT EXISTS securite;
CREATE SCHEMA IF NOT EXISTS temps;
CREATE SCHEMA IF NOT EXISTS wiki;

CREATE TABLE IF NOT EXISTS cadrage.idee (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    numero integer NOT NULL,
    titre varchar(200) NOT NULL,
    contexte text,
    problematique text,
    objectifs text,
    beneficiaires text,
    contraintes_reglementaires text,
    statut varchar(30) NOT NULL DEFAULT 'PROPOSEE',
    valeur integer,
    effort integer,
    reach integer,
    impact numeric(3,2),
    confiance numeric(3,2),
    auteur_id uuid,
    projet_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_idee_statut CHECK (statut IN ('PROPOSEE', 'RETENUE', 'ECARTEE', 'CONVERTIE'))
);

CREATE TABLE IF NOT EXISTS cadrage.post_it (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    libelle varchar(500) NOT NULL,
    groupe varchar(100),
    position_x numeric(10,2) NOT NULL DEFAULT 0,
    position_y numeric(10,2) NOT NULL DEFAULT 0,
    auteur_id uuid,
    session_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS cadrage.session_atelier (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    titre varchar(200) NOT NULL,
    type_atelier varchar(30) NOT NULL DEFAULT 'LIBRE',
    statut varchar(30) NOT NULL DEFAULT 'PLANIFIEE',
    debut_le timestamptz,
    fin_le timestamptz,
    duree_minuteur_min integer,
    est_anonyme boolean NOT NULL DEFAULT false,
    animateur_id uuid,
    projet_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_session_atelier_statut CHECK (statut IN ('PLANIFIEE', 'EN_COURS', 'TERMINEE')),
    CONSTRAINT ck_session_atelier_type_atelier CHECK (type_atelier IN ('LIBRE', 'SWOT', 'CINQ_POURQUOI', 'PERSONA', 'EMPATHY_MAP', 'LEAN_CANVAS', 'MOSCOW', 'PARTIES_PRENANTES'))
);

CREATE TABLE IF NOT EXISTS cadrage.vote (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    poids integer NOT NULL DEFAULT 1,
    agent_id uuid NOT NULL,
    idee_id uuid,
    post_it_id uuid,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS commun.abonnement (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    type_cible varchar(30) NOT NULL,
    cible_id uuid NOT NULL,
    agent_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS commun.commentaire (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    type_cible varchar(30) NOT NULL,
    cible_id uuid NOT NULL,
    contenu text NOT NULL,
    est_modifie boolean NOT NULL DEFAULT false,
    auteur_id uuid NOT NULL,
    parent_id uuid,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS commun.historique (
    id uuid NOT NULL DEFAULT uuidv7(),
    type_cible varchar(30) NOT NULL,
    cible_id uuid NOT NULL,
    action varchar(30) NOT NULL,
    champ varchar(100),
    ancienne_valeur text,
    nouvelle_valeur text,
    agent_id uuid,
    date_action timestamptz NOT NULL DEFAULT now(),
    adresse_ip text,
    correlation_id uuid,
    empreinte_precedente varchar(64),
    empreinte varchar(64) NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_historique_action CHECK (action IN ('CREATION', 'MODIFICATION', 'SUPPRESSION', 'RESTAURATION', 'CONSULTATION'))
);

CREATE TABLE IF NOT EXISTS commun.jeton_acces (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    nom varchar(100) NOT NULL,
    prefixe varchar(12) NOT NULL,
    empreinte varchar(64) NOT NULL,
    portee varchar(30) NOT NULL,
    expire_le timestamptz NOT NULL,
    revoque_le timestamptz,
    agent_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_jeton_acces_portee CHECK (portee IN ('LECTURE', 'ECRITURE'))
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_jeton_acces_empreinte ON commun.jeton_acces (empreinte) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS commun.notification (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    type varchar(50) NOT NULL,
    titre varchar(200) NOT NULL,
    message text,
    lien varchar(500),
    est_lue boolean NOT NULL DEFAULT false,
    date_lecture timestamptz,
    destinataire_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS commun.parametre (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    cle varchar(100) NOT NULL,
    valeur text NOT NULL,
    type_valeur varchar(30) NOT NULL,
    description varchar(300),
    PRIMARY KEY (id),
    CONSTRAINT ck_parametre_type_valeur CHECK (type_valeur IN ('TEXTE', 'ENTIER', 'DECIMAL', 'BOOLEEN', 'JSON'))
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_parametre_cle ON commun.parametre (cle) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS commun.piece_jointe (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    type_cible varchar(30) NOT NULL,
    cible_id uuid NOT NULL,
    nom_fichier varchar(255) NOT NULL,
    type_mime varchar(100) NOT NULL,
    taille_octets integer NOT NULL,
    chemin_stockage varchar(500) NOT NULL,
    empreinte_sha256 varchar(64) NOT NULL,
    televerse_par_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS commun.preference_notification (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    type varchar(50) NOT NULL,
    est_active boolean NOT NULL DEFAULT true,
    agent_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS commun.vue_enregistree (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    nom varchar(100) NOT NULL,
    cible varchar(30) NOT NULL,
    requete varchar(500) NOT NULL,
    agent_id uuid NOT NULL,
    partage_entite_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_vue_enregistree_cible CHECK (cible IN ('PROJET', 'TACHE', 'TICKET'))
);

CREATE TABLE IF NOT EXISTS commun.webhook_sortant (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    nom varchar(100) NOT NULL,
    url varchar(500) NOT NULL,
    secret varchar(80) NOT NULL,
    evenements jsonb NOT NULL,
    est_actif boolean NOT NULL DEFAULT true,
    projet_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS conception.action_ecran (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    ordre integer NOT NULL DEFAULT 0,
    libelle varchar(150) NOT NULL,
    type_action varchar(30) NOT NULL,
    endpoint_api varchar(300),
    message varchar(500),
    ecran_id uuid NOT NULL,
    ecran_cible_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_action_ecran_type_action CHECK (type_action IN ('CREER', 'MODIFIER', 'SUPPRIMER', 'VALIDER', 'EXPORTER', 'NAVIGUER', 'AUTRE'))
);

CREATE TABLE IF NOT EXISTS conception.champ_ecran (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    ordre integer NOT NULL DEFAULT 0,
    libelle varchar(150) NOT NULL,
    nom_technique varchar(100) NOT NULL,
    type_champ varchar(30) NOT NULL DEFAULT 'TEXTE',
    est_obligatoire boolean NOT NULL DEFAULT false,
    regle_validation varchar(500),
    source varchar(200),
    attribut_id uuid,
    ecran_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_champ_ecran_type_champ CHECK (type_champ IN ('TEXTE', 'ZONE_TEXTE', 'NOMBRE', 'DATE', 'LISTE', 'CASE_A_COCHER', 'FICHIER'))
);

CREATE TABLE IF NOT EXISTS conception.ecran (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    numero integer NOT NULL,
    nom varchar(150) NOT NULL,
    module_fonctionnel varchar(100),
    description text,
    profils_autorises varchar(500),
    type_ecran varchar(30) NOT NULL DEFAULT 'FORMULAIRE',
    statut varchar(30) NOT NULL DEFAULT 'BROUILLON',
    entite_id uuid,
    projet_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_ecran_statut CHECK (statut IN ('BROUILLON', 'A_VALIDER', 'VALIDE')),
    CONSTRAINT ck_ecran_type_ecran CHECK (type_ecran IN ('LISTE', 'DETAIL', 'FORMULAIRE', 'TABLEAU_DE_BORD', 'AUTRE'))
);

CREATE TABLE IF NOT EXISTS deploiement.environnement (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    type_environnement varchar(30) NOT NULL,
    nom varchar(100) NOT NULL,
    url varchar(500),
    serveurs varchar(1000),
    projet_id uuid NOT NULL,
    responsable_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_environnement_type_environnement CHECK (type_environnement IN ('DEV', 'RECETTE', 'PREPROD', 'PROD'))
);

CREATE TABLE IF NOT EXISTS deploiement.execution_deploiement (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    version varchar(100) NOT NULL,
    statut varchar(30) NOT NULL DEFAULT 'PLANIFIE',
    debut_le timestamptz,
    fin_le timestamptz,
    commentaire text,
    pipeline_id varchar(30),
    pipeline_url varchar(500),
    tickets_inclus text,
    approuve_le timestamptz,
    est_rollback boolean NOT NULL DEFAULT false,
    approuve_par_id uuid,
    deploye_par_id uuid,
    environnement_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_execution_deploiement_statut CHECK (statut IN ('PLANIFIE', 'EN_COURS', 'REUSSI', 'ECHEC', 'ANNULE'))
);

CREATE TABLE IF NOT EXISTS exigences.critere_acceptation (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    ordre integer NOT NULL DEFAULT 0,
    etant_donne text NOT NULL,
    quand text NOT NULL,
    alors text NOT NULL,
    user_story_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS exigences.demande_changement (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    numero integer NOT NULL,
    titre varchar(250) NOT NULL,
    description text NOT NULL,
    analyse_impact text,
    impact_charge_jh numeric(8,2),
    titre_propose varchar(250),
    description_proposee text,
    statut varchar(30) NOT NULL DEFAULT 'SOUMISE',
    decide_le timestamptz,
    motif_decision text,
    decideur_id uuid,
    demandeur_id uuid NOT NULL,
    exigence_id uuid,
    projet_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_demande_changement_statut CHECK (statut IN ('SOUMISE', 'EN_ANALYSE', 'ACCEPTEE', 'REJETEE', 'REALISEE'))
);

CREATE TABLE IF NOT EXISTS exigences.exigence (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    numero integer NOT NULL,
    type_exigence varchar(30) NOT NULL,
    titre varchar(250) NOT NULL,
    description text,
    priorite varchar(30) NOT NULL DEFAULT 'SHOULD',
    source varchar(200),
    statut varchar(30) NOT NULL DEFAULT 'BROUILLON',
    valide_le timestamptz,
    version integer NOT NULL DEFAULT 1,
    est_courante boolean NOT NULL DEFAULT true,
    idee_id uuid,
    post_it_id uuid,
    projet_id uuid NOT NULL,
    valide_par_id uuid,
    version_precedente_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_exigence_priorite CHECK (priorite IN ('MUST', 'SHOULD', 'COULD', 'WONT')),
    CONSTRAINT ck_exigence_statut CHECK (statut IN ('BROUILLON', 'A_VALIDER', 'VALIDEE', 'REJETEE', 'OBSOLETE')),
    CONSTRAINT ck_exigence_type_exigence CHECK (type_exigence IN ('FONCTIONNELLE', 'NON_FONCTIONNELLE'))
);

CREATE TABLE IF NOT EXISTS exigences.lien_tracabilite (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    ecran_id uuid,
    entite_id uuid,
    exigence_id uuid NOT NULL,
    regle_gestion_id uuid,
    ticket_id uuid,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS exigences.regle_gestion (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    numero integer NOT NULL,
    titre varchar(250) NOT NULL,
    description text NOT NULL,
    projet_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS exigences.terme_glossaire (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    terme varchar(150) NOT NULL,
    definition text NOT NULL,
    synonymes varchar(500),
    projet_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS exigences.user_story (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    numero integer NOT NULL,
    en_tant_que varchar(200) NOT NULL,
    je_veux text NOT NULL,
    afin_de text,
    priorite varchar(30) NOT NULL DEFAULT 'SHOULD',
    statut varchar(30) NOT NULL DEFAULT 'BROUILLON',
    exigence_id uuid,
    projet_id uuid NOT NULL,
    ticket_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_user_story_priorite CHECK (priorite IN ('MUST', 'SHOULD', 'COULD', 'WONT')),
    CONSTRAINT ck_user_story_statut CHECK (statut IN ('BROUILLON', 'PRETE', 'REALISEE', 'ABANDONNEE'))
);

CREATE TABLE IF NOT EXISTS modelisation.association (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    nom varchar(100) NOT NULL,
    nom_technique varchar(63) NOT NULL,
    nature varchar(30) NOT NULL DEFAULT 'ASSOCIATION',
    regle_suppression varchar(30) NOT NULL DEFAULT 'RESTRICT',
    description text,
    modele_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_association_nature CHECK (nature IN ('ASSOCIATION', 'COMPOSITION', 'AGREGATION', 'POLYMORPHE')),
    CONSTRAINT ck_association_regle_suppression CHECK (regle_suppression IN ('CASCADE', 'RESTRICT', 'SET_NULL'))
);

CREATE TABLE IF NOT EXISTS modelisation.attribut (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    nom varchar(100) NOT NULL,
    nom_technique varchar(63) NOT NULL,
    libelle_ui varchar(150),
    type_logique varchar(30) NOT NULL,
    longueur integer,
    precision_num integer,
    echelle integer,
    est_identifiant boolean NOT NULL DEFAULT false,
    est_obligatoire boolean NOT NULL DEFAULT false,
    est_unique boolean NOT NULL DEFAULT false,
    est_calcule boolean NOT NULL DEFAULT false,
    valeur_defaut varchar(200),
    visibilite varchar(30) NOT NULL DEFAULT 'PUBLIC',
    regex_validation varchar(300),
    valeur_min varchar(50),
    valeur_max varchar(50),
    controle_ui varchar(30),
    afficher_dans_liste boolean NOT NULL DEFAULT true,
    est_filtrable boolean NOT NULL DEFAULT false,
    est_triable boolean NOT NULL DEFAULT true,
    ordre integer NOT NULL DEFAULT 1,
    association_id uuid,
    entite_id uuid,
    enumeration_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_attribut_controle_ui CHECK (controle_ui IN ('TEXTE', 'ZONE', 'NOMBRE', 'DATE', 'LISTE', 'CASE', 'FICHIER')),
    CONSTRAINT ck_attribut_type_logique CHECK (type_logique IN ('TEXTE', 'TEXTE_LONG', 'ENTIER', 'DECIMAL', 'BOOLEEN', 'DATE', 'DATE_HEURE', 'UUID', 'ENUM', 'JSON', 'FICHIER')),
    CONSTRAINT ck_attribut_visibilite CHECK (visibilite IN ('PUBLIC', 'PROTEGE', 'PRIVE'))
);

CREATE TABLE IF NOT EXISTS modelisation.cle_etrangere (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    nom varchar(63) NOT NULL,
    on_delete varchar(30) NOT NULL DEFAULT 'RESTRICT',
    colonne_id uuid NOT NULL,
    colonne_referencee_id uuid NOT NULL,
    patte_source_id uuid,
    table_id uuid NOT NULL,
    table_referencee_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_cle_etrangere_on_delete CHECK (on_delete IN ('CASCADE', 'RESTRICT', 'SET_NULL'))
);

CREATE TABLE IF NOT EXISTS modelisation.colonne (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    nom varchar(63) NOT NULL,
    type_physique varchar(100) NOT NULL,
    est_nullable boolean NOT NULL DEFAULT true,
    est_cle_primaire boolean NOT NULL DEFAULT false,
    valeur_defaut varchar(200),
    ordre integer NOT NULL DEFAULT 1,
    est_surchargee boolean NOT NULL DEFAULT false,
    attribut_source_id uuid,
    table_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS modelisation.config_generation (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    stack_back varchar(30) NOT NULL DEFAULT 'DOTNET_10',
    stack_front varchar(30) NOT NULL DEFAULT 'BLAZOR_WASM',
    architecture varchar(30) NOT NULL DEFAULT 'COUCHES_GP',
    depot_gitlab_id varchar(100),
    branche_cible varchar(100) NOT NULL DEFAULT 'generation/socle',
    projet_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_config_generation_architecture CHECK (architecture IN ('COUCHES_GP')),
    CONSTRAINT ck_config_generation_stack_back CHECK (stack_back IN ('DOTNET_10')),
    CONSTRAINT ck_config_generation_stack_front CHECK (stack_front IN ('BLAZOR_WASM'))
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_config_generation_projet_id ON modelisation.config_generation (projet_id) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS modelisation.correspondance_type (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    type_logique varchar(15) NOT NULL,
    cible varchar(30) NOT NULL,
    type_physique varchar(100) NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_correspondance_type_cible CHECK (cible IN ('POSTGRESQL', 'CSHARP'))
);

CREATE TABLE IF NOT EXISTS modelisation.diagramme (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    type varchar(30) NOT NULL,
    nom varchar(150) NOT NULL,
    contenu jsonb,
    source_texte text,
    statut_validation varchar(30) NOT NULL DEFAULT 'BROUILLON',
    version integer NOT NULL DEFAULT 1,
    modele_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_diagramme_statut_validation CHECK (statut_validation IN ('BROUILLON', 'EN_VALIDATION', 'VALIDE', 'REJETE')),
    CONSTRAINT ck_diagramme_type CHECK (type IN ('MCD', 'CLASSES', 'MLD', 'SEQUENCE', 'CAS_UTILISATION', 'ACTIVITE', 'ETATS', 'COMPOSANTS', 'DEPLOIEMENT', 'BPMN', 'C4'))
);

CREATE TABLE IF NOT EXISTS modelisation.element_diagramme (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    type_element varchar(30) NOT NULL,
    element_id uuid NOT NULL,
    x numeric(10,2) NOT NULL DEFAULT 0,
    y numeric(10,2) NOT NULL DEFAULT 0,
    largeur numeric(10,2),
    hauteur numeric(10,2),
    style jsonb,
    diagramme_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_element_diagramme_type_element CHECK (type_element IN ('ENTITE', 'ASSOCIATION', 'ENUMERATION', 'TABLE', 'NOTE'))
);

CREATE TABLE IF NOT EXISTS modelisation.entite (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    nom varchar(100) NOT NULL,
    nom_technique varchar(63) NOT NULL,
    nom_pluriel varchar(100) NOT NULL,
    libelle_ui varchar(150),
    description text,
    stereotype varchar(30) NOT NULL DEFAULT 'ENTITE',
    est_abstraite boolean NOT NULL DEFAULT false,
    strategie_heritage varchar(30),
    est_racine_agregat boolean NOT NULL DEFAULT true,
    avec_audit boolean NOT NULL DEFAULT true,
    avec_suppression_logique boolean NOT NULL DEFAULT true,
    avec_concurrence boolean NOT NULL DEFAULT true,
    generer_api boolean NOT NULL DEFAULT true,
    generer_pages boolean NOT NULL DEFAULT true,
    attribut_libelle_id uuid,
    entite_parent_id uuid,
    module_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_entite_stereotype CHECK (stereotype IN ('ENTITE', 'REFERENTIEL', 'VALEUR', 'INTERFACE')),
    CONSTRAINT ck_entite_strategie_heritage CHECK (strategie_heritage IN ('TPH', 'TPT', 'TPC'))
);

CREATE TABLE IF NOT EXISTS modelisation.entite_interface (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    entite_id uuid NOT NULL,
    interface_id uuid NOT NULL,
    PRIMARY KEY (id)
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_entite_interface_entite_id_interface_id ON modelisation.entite_interface (entite_id, interface_id) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS modelisation.enumeration (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    nom varchar(100) NOT NULL,
    nom_technique varchar(63) NOT NULL,
    stockage varchar(30) NOT NULL DEFAULT 'TEXTE',
    description text,
    module_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_enumeration_stockage CHECK (stockage IN ('ENTIER', 'TEXTE'))
);

CREATE TABLE IF NOT EXISTS modelisation.execution_generation (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    version_modele integer NOT NULL,
    date_execution timestamptz NOT NULL DEFAULT now(),
    statut varchar(30) NOT NULL DEFAULT 'EN_COURS',
    nb_fichiers integer,
    branche varchar(100),
    commit_sha varchar(40),
    rapport jsonb,
    lanceur_id uuid NOT NULL,
    modele_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_execution_generation_statut CHECK (statut IN ('EN_COURS', 'SUCCES', 'ECHEC'))
);

CREATE TABLE IF NOT EXISTS modelisation.index_attribut (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    index_id uuid NOT NULL,
    attribut_id uuid NOT NULL,
    ordre integer NOT NULL DEFAULT 1,
    PRIMARY KEY (id)
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_index_attribut_index_id_attribut_id ON modelisation.index_attribut (index_id, attribut_id) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS modelisation.index_entite (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    nom varchar(63) NOT NULL,
    est_unique boolean NOT NULL DEFAULT false,
    entite_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS modelisation.methode (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    nom varchar(100) NOT NULL,
    type_retour varchar(150) NOT NULL DEFAULT 'void',
    visibilite varchar(30) NOT NULL DEFAULT 'PUBLIC',
    couche_cible varchar(30) NOT NULL DEFAULT 'SERVICE',
    est_async boolean NOT NULL DEFAULT true,
    est_statique boolean NOT NULL DEFAULT false,
    description text,
    ordre integer NOT NULL DEFAULT 1,
    entite_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_methode_couche_cible CHECK (couche_cible IN ('ENTITE', 'SERVICE', 'ORCHESTRATION')),
    CONSTRAINT ck_methode_visibilite CHECK (visibilite IN ('PUBLIC', 'PROTEGE', 'PRIVE'))
);

CREATE TABLE IF NOT EXISTS modelisation.modele_domaine (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    nom varchar(150) NOT NULL,
    version integer NOT NULL DEFAULT 1,
    statut varchar(30) NOT NULL DEFAULT 'BROUILLON',
    namespace_racine varchar(100) NOT NULL,
    sgbd_cible varchar(30) NOT NULL DEFAULT 'POSTGRESQL',
    description text,
    projet_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_modele_domaine_sgbd_cible CHECK (sgbd_cible IN ('POSTGRESQL')),
    CONSTRAINT ck_modele_domaine_statut CHECK (statut IN ('BROUILLON', 'EN_VALIDATION', 'VALIDE', 'FIGE'))
);

CREATE TABLE IF NOT EXISTS modelisation.module (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    code varchar(50) NOT NULL,
    nom varchar(150) NOT NULL,
    schema_bd varchar(63) NOT NULL,
    namespace varchar(100) NOT NULL,
    ordre integer NOT NULL DEFAULT 1,
    modele_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS modelisation.parametre_methode (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    nom varchar(100) NOT NULL,
    type varchar(150) NOT NULL,
    ordre integer NOT NULL DEFAULT 1,
    est_optionnel boolean NOT NULL DEFAULT false,
    valeur_defaut varchar(200),
    methode_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS modelisation.patte (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    card_min integer NOT NULL,
    card_max varchar(30) NOT NULL,
    role varchar(63),
    nom_navigation varchar(100),
    est_navigable boolean NOT NULL DEFAULT true,
    ordre integer NOT NULL DEFAULT 1,
    association_id uuid NOT NULL,
    entite_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_patte_card_max CHECK (card_max IN ('1', 'N')),
    CONSTRAINT ck_patte_card_min CHECK (card_min IN (0, 1))
);

CREATE TABLE IF NOT EXISTS modelisation.table_bd (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    nom varchar(63) NOT NULL,
    schema_bd varchar(63) NOT NULL,
    est_table_association boolean NOT NULL DEFAULT false,
    est_surchargee boolean NOT NULL DEFAULT false,
    association_source_id uuid,
    entite_source_id uuid,
    modele_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS modelisation.template_generation (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    couche varchar(30) NOT NULL,
    portee varchar(30) NOT NULL DEFAULT 'ENTITE',
    nom varchar(100) NOT NULL,
    chemin_sortie varchar(300) NOT NULL,
    contenu text NOT NULL,
    version integer NOT NULL DEFAULT 1,
    est_defaut boolean NOT NULL DEFAULT false,
    config_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_template_generation_couche CHECK (couche IN ('ENTITE', 'DTO', 'MAPPING', 'REPOSITORY', 'SERVICE', 'ORCHESTRATION', 'CONTROLLER', 'API_CLIENT', 'FRONT_SERVICE', 'FRONT_MODEL', 'PAGE', 'SQL', 'DOCKER', 'CI')),
    CONSTRAINT ck_template_generation_portee CHECK (portee IN ('ENTITE', 'MODULE', 'MODELE'))
);

CREATE TABLE IF NOT EXISTS modelisation.valeur_enumeration (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    code varchar(50) NOT NULL,
    libelle varchar(150) NOT NULL,
    valeur integer,
    ordre integer NOT NULL DEFAULT 1,
    enumeration_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS org.absence (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    date_debut date NOT NULL,
    date_fin date NOT NULL,
    type varchar(30) NOT NULL,
    demi_journee boolean NOT NULL DEFAULT false,
    commentaire varchar(300),
    agent_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_absence_type CHECK (type IN ('CONGE', 'MALADIE', 'FORMATION', 'MISSION', 'AUTRE'))
);

CREATE TABLE IF NOT EXISTS org.agent (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    matricule varchar(30) NOT NULL,
    nom varchar(100) NOT NULL,
    prenom varchar(100) NOT NULL,
    email varchar(254) NOT NULL,
    telephone varchar(30),
    capacite_hebdo_h numeric(5,2) NOT NULL DEFAULT 40,
    keycloak_sub varchar(100),
    actif boolean NOT NULL DEFAULT true,
    entite_id uuid NOT NULL,
    fonction_id uuid,
    PRIMARY KEY (id)
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_agent_keycloak_sub ON org.agent (keycloak_sub) WHERE NOT est_supprime;
CREATE UNIQUE INDEX IF NOT EXISTS ux_agent_matricule ON org.agent (matricule) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS org.agent_competence (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    agent_id uuid NOT NULL,
    competence_id uuid NOT NULL,
    niveau integer NOT NULL,
    PRIMARY KEY (id)
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_agent_competence_agent_id_competence_id ON org.agent_competence (agent_id, competence_id) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS org.competence (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    code varchar(30) NOT NULL,
    libelle varchar(150) NOT NULL,
    categorie varchar(100),
    PRIMARY KEY (id)
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_competence_code ON org.competence (code) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS org.delegation (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    date_debut date NOT NULL,
    date_fin date NOT NULL,
    motif varchar(200),
    peut_creer_projet boolean NOT NULL DEFAULT false,
    peut_affecter boolean NOT NULL DEFAULT false,
    peut_valider boolean NOT NULL DEFAULT false,
    delegant_id uuid NOT NULL,
    delegataire_id uuid NOT NULL,
    entite_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS org.entite_organisationnelle (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    code varchar(30) NOT NULL,
    libelle varchar(200) NOT NULL,
    sigle varchar(30),
    niveau varchar(30) NOT NULL,
    chemin text NOT NULL,
    actif boolean NOT NULL DEFAULT true,
    parent_id uuid,
    responsable_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_entite_organisationnelle_niveau CHECK (niveau IN ('DIRECTION', 'DIVISION', 'SERVICE'))
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_entite_organisationnelle_code ON org.entite_organisationnelle (code) WHERE NOT est_supprime;
CREATE UNIQUE INDEX IF NOT EXISTS ux_entite_organisationnelle_responsable_id ON org.entite_organisationnelle (responsable_id) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS org.fonction (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    code varchar(30) NOT NULL,
    libelle varchar(150) NOT NULL,
    PRIMARY KEY (id)
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_fonction_code ON org.fonction (code) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS org.jour_ferie (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    date_ferie date NOT NULL,
    libelle varchar(150) NOT NULL,
    PRIMARY KEY (id)
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_jour_ferie_date_ferie ON org.jour_ferie (date_ferie) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS org.rattachement (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    date_debut date NOT NULL,
    date_fin date,
    motif varchar(200),
    agent_id uuid NOT NULL,
    entite_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS planif.action_automatisation (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    ordre integer NOT NULL,
    type_action varchar(30) NOT NULL,
    destinataire varchar(30),
    agent_id uuid,
    regle_id uuid NOT NULL,
    statut_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_action_automatisation_destinataire CHECK (destinataire IN ('CHEF_PROJET', 'ASSIGNE', 'RAPPORTEUR')),
    CONSTRAINT ck_action_automatisation_type_action CHECK (type_action IN ('ASSIGNER', 'NOTIFIER', 'CHANGER_STATUT', 'ESCALADER'))
);

CREATE TABLE IF NOT EXISTS planif.baseline (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    libelle varchar(150) NOT NULL,
    date_creation timestamptz NOT NULL DEFAULT now(),
    projet_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS planif.baseline_tache (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    baseline_id uuid NOT NULL,
    tache_id uuid NOT NULL,
    date_debut date,
    date_fin date,
    charge_h numeric(8,2),
    PRIMARY KEY (id)
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_baseline_tache_baseline_id_tache_id ON planif.baseline_tache (baseline_id, tache_id) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS planif.dependance_tache (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    predecesseur_id uuid NOT NULL,
    successeur_id uuid NOT NULL,
    type_lien varchar(30) NOT NULL DEFAULT 'FIN_DEBUT',
    delai_j numeric(6,2) NOT NULL DEFAULT 0,
    PRIMARY KEY (id),
    CONSTRAINT ck_dependance_tache_type_lien CHECK (type_lien IN ('FIN_DEBUT', 'DEBUT_DEBUT', 'FIN_FIN', 'DEBUT_FIN'))
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_dependance_tache_predecesseur_id_successeur_id ON planif.dependance_tache (predecesseur_id, successeur_id) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS planif.derogation_ordre (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    justification text NOT NULL,
    date_derogation timestamptz NOT NULL DEFAULT now(),
    agent_id uuid NOT NULL,
    predecesseur_id uuid NOT NULL,
    tache_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS planif.execution_automatisation (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    date_execution timestamptz NOT NULL,
    profondeur integer NOT NULL,
    resultat varchar(30) NOT NULL,
    detail varchar(1000),
    projet_id uuid NOT NULL,
    regle_id uuid NOT NULL,
    ticket_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_execution_automatisation_resultat CHECK (resultat IN ('SUCCES', 'ECHEC', 'BOUCLE'))
);

CREATE TABLE IF NOT EXISTS planif.lien_ticket (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    type_lien varchar(30) NOT NULL,
    cible_id uuid NOT NULL,
    source_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_lien_ticket_type_lien CHECK (type_lien IN ('BLOQUE', 'DUPLIQUE', 'LIE_A', 'CAUSE'))
);

CREATE TABLE IF NOT EXISTS planif.livrable (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    libelle varchar(200) NOT NULL,
    description text,
    statut varchar(30) NOT NULL DEFAULT 'A_PRODUIRE',
    date_prevue date,
    date_livraison date,
    phase_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_livrable_statut CHECK (statut IN ('A_PRODUIRE', 'EN_COURS', 'LIVRE', 'VALIDE', 'REJETE'))
);

CREATE TABLE IF NOT EXISTS planif.phase (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    code varchar(30),
    nom varchar(150) NOT NULL,
    objectif text,
    ordre integer NOT NULL,
    statut varchar(30) NOT NULL DEFAULT 'A_VENIR',
    mode_enchainement varchar(30) NOT NULL DEFAULT 'SEQUENTIEL',
    pct_min_chevauchement numeric(5,2),
    criteres_entree text,
    criteres_sortie text,
    date_debut_prevue date,
    date_fin_prevue date,
    date_debut_reelle date,
    date_fin_reelle date,
    charge_estimee_h numeric(10,2) NOT NULL DEFAULT 0,
    avancement_pct numeric(5,2) NOT NULL DEFAULT 0,
    projet_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_phase_mode_enchainement CHECK (mode_enchainement IN ('SEQUENTIEL', 'CHEVAUCHEMENT', 'PARALLELE')),
    CONSTRAINT ck_phase_statut CHECK (statut IN ('A_VENIR', 'EN_COURS', 'EN_VALIDATION', 'VALIDEE', 'GELEE'))
);

CREATE TABLE IF NOT EXISTS planif.point_retrospective (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    type_point varchar(30) NOT NULL,
    texte varchar(500) NOT NULL,
    auteur_id uuid,
    sprint_id uuid NOT NULL,
    ticket_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_point_retrospective_type_point CHECK (type_point IN ('BIEN', 'A_AMELIORER', 'ACTION'))
);

CREATE TABLE IF NOT EXISTS planif.regle_automatisation (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    nom varchar(150) NOT NULL,
    est_active boolean NOT NULL DEFAULT true,
    declencheur varchar(30) NOT NULL,
    si_priorite varchar(30),
    si_bloquant boolean,
    si_jours_inactif integer,
    projet_id uuid NOT NULL,
    si_statut_id uuid,
    si_type_ticket_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_regle_automatisation_declencheur CHECK (declencheur IN ('TICKET_CREE', 'TICKET_STATUT_MODIFIE', 'TICKET_INACTIF')),
    CONSTRAINT ck_regle_automatisation_si_priorite CHECK (si_priorite IN ('BASSE', 'NORMALE', 'HAUTE', 'CRITIQUE'))
);

CREATE TABLE IF NOT EXISTS planif.sprint (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    numero integer NOT NULL,
    nom varchar(150) NOT NULL,
    objectif text,
    date_debut date NOT NULL,
    date_fin date NOT NULL,
    statut varchar(30) NOT NULL DEFAULT 'PLANIFIE',
    points_engages numeric(8,1),
    points_termines numeric(8,1),
    phase_id uuid NOT NULL,
    projet_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_sprint_statut CHECK (statut IN ('PLANIFIE', 'EN_COURS', 'TERMINE'))
);

CREATE TABLE IF NOT EXISTS planif.sprint_membre (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    sprint_id uuid NOT NULL,
    agent_id uuid NOT NULL,
    disponibilite_jh numeric(5,2) NOT NULL,
    PRIMARY KEY (id)
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_sprint_membre_sprint_id_agent_id ON planif.sprint_membre (sprint_id, agent_id) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS planif.sprint_ticket (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    points numeric(5,1),
    poker_revele boolean NOT NULL DEFAULT false,
    ajoute_le date NOT NULL,
    sprint_id uuid NOT NULL,
    ticket_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS planif.statut_workflow (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    code varchar(30) NOT NULL,
    libelle varchar(100) NOT NULL,
    categorie varchar(30) NOT NULL,
    couleur varchar(7),
    ordre integer NOT NULL,
    est_initial boolean NOT NULL DEFAULT false,
    workflow_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_statut_workflow_categorie CHECK (categorie IN ('A_FAIRE', 'EN_COURS', 'TERMINE'))
);

CREATE TABLE IF NOT EXISTS planif.tache (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    code_wbs varchar(20) NOT NULL,
    titre varchar(250) NOT NULL,
    description text,
    ordre integer NOT NULL,
    mode_execution varchar(30) NOT NULL DEFAULT 'SEQUENTIELLE',
    priorite varchar(30) NOT NULL DEFAULT 'NORMALE',
    date_debut_prevue date,
    date_fin_prevue date,
    date_debut_reelle date,
    date_fin_reelle date,
    charge_estimee_h numeric(8,2),
    charge_optimiste_h numeric(8,2),
    charge_pessimiste_h numeric(8,2),
    reste_a_faire_h numeric(8,2),
    avancement_pct numeric(5,2) NOT NULL DEFAULT 0,
    marge_totale_j numeric(6,2),
    marge_libre_j numeric(6,2),
    est_critique boolean NOT NULL DEFAULT false,
    est_recurrente boolean NOT NULL DEFAULT false,
    regle_recurrence varchar(100),
    phase_id uuid NOT NULL,
    projet_id uuid NOT NULL,
    responsable_id uuid,
    statut_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_tache_mode_execution CHECK (mode_execution IN ('SEQUENTIELLE', 'PARALLELE')),
    CONSTRAINT ck_tache_priorite CHECK (priorite IN ('BASSE', 'NORMALE', 'HAUTE', 'CRITIQUE'))
);

CREATE TABLE IF NOT EXISTS planif.ticket (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    numero varchar(40) NOT NULL,
    titre varchar(250) NOT NULL,
    description text,
    priorite varchar(30) NOT NULL DEFAULT 'NORMALE',
    severite varchar(30),
    rang integer NOT NULL DEFAULT 0,
    est_bloquant boolean NOT NULL DEFAULT false,
    environnement varchar(50),
    etapes_reproduction text,
    criteres_acceptation text,
    estimation_h numeric(8,2),
    reste_a_faire_h numeric(8,2),
    date_echeance date,
    assigne_id uuid,
    projet_id uuid NOT NULL,
    rapporteur_id uuid NOT NULL,
    statut_id uuid NOT NULL,
    tache_id uuid NOT NULL,
    type_ticket_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_ticket_priorite CHECK (priorite IN ('BASSE', 'NORMALE', 'HAUTE', 'CRITIQUE')),
    CONSTRAINT ck_ticket_severite CHECK (severite IN ('MINEURE', 'MAJEURE', 'CRITIQUE', 'BLOQUANTE'))
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_ticket_numero ON planif.ticket (numero) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS planif.transition (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    libelle varchar(100),
    roles_autorises jsonb NOT NULL,
    statut_depuis_id uuid NOT NULL,
    statut_vers_id uuid NOT NULL,
    workflow_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS planif.type_ticket (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    code varchar(30) NOT NULL,
    libelle varchar(100) NOT NULL,
    icone varchar(50),
    actif boolean NOT NULL DEFAULT true,
    workflow_id uuid NOT NULL,
    PRIMARY KEY (id)
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_type_ticket_code ON planif.type_ticket (code) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS planif.validation_phase (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    tour integer NOT NULL DEFAULT 1,
    ordre_niveau integer NOT NULL,
    decision varchar(30) NOT NULL DEFAULT 'EN_ATTENTE',
    commentaire text,
    date_decision timestamptz,
    phase_id uuid NOT NULL,
    valideur_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_validation_phase_decision CHECK (decision IN ('EN_ATTENTE', 'APPROUVEE', 'REJETEE'))
);

CREATE TABLE IF NOT EXISTS planif.vote_poker (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    sprint_ticket_id uuid NOT NULL,
    agent_id uuid NOT NULL,
    valeur numeric(5,1) NOT NULL,
    PRIMARY KEY (id)
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_vote_poker_sprint_ticket_id_agent_id ON planif.vote_poker (sprint_ticket_id, agent_id) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS planif.workflow (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    code varchar(30) NOT NULL,
    libelle varchar(150) NOT NULL,
    type_element varchar(30) NOT NULL,
    est_defaut boolean NOT NULL DEFAULT false,
    PRIMARY KEY (id),
    CONSTRAINT ck_workflow_type_element CHECK (type_element IN ('TACHE', 'TICKET'))
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_workflow_code ON planif.workflow (code) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS projet.affectation_projet (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    niveau_cible varchar(30) NOT NULL,
    statut varchar(30) NOT NULL DEFAULT 'EN_ATTENTE',
    instructions text,
    echeance_souhaitee date,
    charge_prevue_jh numeric(10,2),
    date_affectation timestamptz NOT NULL DEFAULT now(),
    date_reponse timestamptz,
    motif_reponse text,
    est_active boolean NOT NULL DEFAULT true,
    affecte_par_id uuid NOT NULL,
    entite_cible_id uuid NOT NULL,
    entite_source_id uuid NOT NULL,
    precedente_id uuid,
    projet_id uuid NOT NULL,
    repondu_par_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_affectation_projet_niveau_cible CHECK (niveau_cible IN ('DIVISION', 'SERVICE')),
    CONSTRAINT ck_affectation_projet_statut CHECK (statut IN ('EN_ATTENTE', 'ACCEPTEE', 'RENVOYEE', 'ANNULEE'))
);

CREATE TABLE IF NOT EXISTS projet.depot_gitlab (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    type_depot varchar(30) NOT NULL,
    groupe_gitlab_id integer NOT NULL,
    depot_gitlab_id integer NOT NULL,
    chemin varchar(300) NOT NULL,
    url_web varchar(500) NOT NULL,
    projet_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_depot_gitlab_type_depot CHECK (type_depot IN ('BACKEND', 'FRONTEND', 'INFRA'))
);

CREATE TABLE IF NOT EXISTS projet.element_raid (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    type varchar(30) NOT NULL,
    titre varchar(250) NOT NULL,
    description text,
    probabilite integer,
    impact integer,
    statut varchar(30) NOT NULL DEFAULT 'OUVERT',
    plan_action text,
    echeance date,
    projet_id uuid NOT NULL,
    responsable_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_element_raid_statut CHECK (statut IN ('OUVERT', 'EN_COURS', 'CLOS', 'ANNULE')),
    CONSTRAINT ck_element_raid_type CHECK (type IN ('RISQUE', 'ACTION', 'PROBLEME', 'DECISION'))
);

CREATE TABLE IF NOT EXISTS projet.jalon (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    libelle varchar(200) NOT NULL,
    date_prevue date NOT NULL,
    date_reelle date,
    statut varchar(30) NOT NULL DEFAULT 'A_VENIR',
    phase_id uuid,
    projet_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_jalon_statut CHECK (statut IN ('A_VENIR', 'ATTEINT', 'EN_RETARD', 'ANNULE'))
);

CREATE TABLE IF NOT EXISTS projet.membre_projet (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    role_projet varchar(30) NOT NULL DEFAULT 'MEMBRE',
    quota_pct numeric(5,2) NOT NULL DEFAULT 100,
    date_debut date,
    date_fin date,
    affecte_par_id uuid,
    agent_id uuid NOT NULL,
    projet_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_membre_projet_role_projet CHECK (role_projet IN ('CHEF_PROJET', 'MEMBRE', 'OBSERVATEUR'))
);

CREATE TABLE IF NOT EXISTS projet.modele_phase (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    ordre integer NOT NULL,
    nom varchar(150) NOT NULL,
    objectif text,
    criteres_entree text,
    criteres_sortie text,
    mode_enchainement varchar(30) NOT NULL DEFAULT 'SEQUENTIEL',
    pct_min_chevauchement numeric(5,2),
    type_projet_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_modele_phase_mode_enchainement CHECK (mode_enchainement IN ('SEQUENTIEL', 'CHEVAUCHEMENT', 'PARALLELE'))
);

CREATE TABLE IF NOT EXISTS projet.projet (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    code varchar(30) NOT NULL,
    intitule varchar(250) NOT NULL,
    description text,
    objectifs text,
    perimetre text,
    priorite varchar(30) NOT NULL DEFAULT 'NORMALE',
    statut varchar(30) NOT NULL DEFAULT 'BROUILLON',
    meteo varchar(30) NOT NULL DEFAULT 'VERT',
    classification varchar(30) NOT NULL DEFAULT 'INTERNE',
    mode_ordonnancement varchar(30) NOT NULL DEFAULT 'BLOQUANT',
    chemin_entite text NOT NULL,
    date_debut_prevue date,
    date_fin_prevue date,
    date_debut_reelle date,
    date_fin_reelle date,
    charge_estimee_jh numeric(10,2) NOT NULL DEFAULT 0,
    charge_consommee_jh numeric(10,2) NOT NULL DEFAULT 0,
    avancement_pct numeric(5,2) NOT NULL DEFAULT 0,
    prochain_numero_ticket integer NOT NULL DEFAULT 1,
    chef_projet_id uuid,
    createur_id uuid NOT NULL,
    entite_creatrice_id uuid NOT NULL,
    entite_porteuse_id uuid,
    type_projet_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_projet_classification CHECK (classification IN ('PUBLIC', 'INTERNE', 'CONFIDENTIEL', 'DIFFUSION_RESTREINTE')),
    CONSTRAINT ck_projet_meteo CHECK (meteo IN ('VERT', 'ORANGE', 'ROUGE')),
    CONSTRAINT ck_projet_mode_ordonnancement CHECK (mode_ordonnancement IN ('BLOQUANT', 'SOUPLE')),
    CONSTRAINT ck_projet_priorite CHECK (priorite IN ('BASSE', 'NORMALE', 'HAUTE', 'CRITIQUE')),
    CONSTRAINT ck_projet_statut CHECK (statut IN ('BROUILLON', 'EN_AFFECTATION', 'EN_COURS', 'SUSPENDU', 'CLOTURE', 'ARCHIVE'))
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_projet_code ON projet.projet (code) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS projet.type_projet (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    code varchar(30) NOT NULL,
    libelle varchar(150) NOT NULL,
    description text,
    actif boolean NOT NULL DEFAULT true,
    PRIMARY KEY (id)
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_type_projet_code ON projet.type_projet (code) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS qualite.campagne_test (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    numero integer NOT NULL,
    titre varchar(200) NOT NULL,
    type_campagne varchar(30) NOT NULL DEFAULT 'VABF',
    version varchar(100) NOT NULL,
    statut varchar(30) NOT NULL DEFAULT 'PLANIFIEE',
    debut_le timestamptz,
    fin_le timestamptz,
    reserves text,
    valide_le timestamptz,
    environnement_id uuid,
    plan_test_id uuid NOT NULL,
    projet_id uuid NOT NULL,
    valide_par_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_campagne_test_statut CHECK (statut IN ('PLANIFIEE', 'EN_COURS', 'TERMINEE', 'VALIDEE')),
    CONSTRAINT ck_campagne_test_type_campagne CHECK (type_campagne IN ('VABF', 'VSR', 'NON_REGRESSION', 'AUTRE'))
);

CREATE TABLE IF NOT EXISTS qualite.cas_test (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    numero integer NOT NULL,
    titre varchar(250) NOT NULL,
    preconditions text,
    etapes text,
    resultat_attendu text,
    priorite varchar(30) NOT NULL DEFAULT 'NORMALE',
    type_cas varchar(30) NOT NULL DEFAULT 'MANUEL',
    nom_automatise varchar(300),
    statut varchar(30) NOT NULL DEFAULT 'ACTIF',
    critere_acceptation_id uuid,
    exigence_id uuid,
    plan_test_id uuid NOT NULL,
    projet_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_cas_test_priorite CHECK (priorite IN ('BASSE', 'NORMALE', 'HAUTE', 'CRITIQUE')),
    CONSTRAINT ck_cas_test_statut CHECK (statut IN ('ACTIF', 'OBSOLETE')),
    CONSTRAINT ck_cas_test_type_cas CHECK (type_cas IN ('MANUEL', 'AUTOMATISE'))
);

CREATE TABLE IF NOT EXISTS qualite.execution_test (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    statut varchar(30) NOT NULL DEFAULT 'NON_EXECUTE',
    source varchar(30) NOT NULL DEFAULT 'MANUELLE',
    execute_le timestamptz,
    duree_ms integer,
    etape_en_echec integer,
    commentaire text,
    pipeline_id varchar(30),
    campagne_id uuid NOT NULL,
    cas_test_id uuid NOT NULL,
    executeur_id uuid,
    ticket_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_execution_test_source CHECK (source IN ('MANUELLE', 'AUTOMATIQUE')),
    CONSTRAINT ck_execution_test_statut CHECK (statut IN ('NON_EXECUTE', 'PASSE', 'ECHEC', 'BLOQUE', 'NON_APPLICABLE'))
);

CREATE TABLE IF NOT EXISTS qualite.plan_test (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    numero integer NOT NULL,
    titre varchar(200) NOT NULL,
    description text,
    version_cible varchar(100),
    statut varchar(30) NOT NULL DEFAULT 'BROUILLON',
    projet_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_plan_test_statut CHECK (statut IN ('BROUILLON', 'VALIDE', 'ARCHIVE'))
);

CREATE TABLE IF NOT EXISTS securite.checklist_securite (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    referentiel varchar(30) NOT NULL,
    titre varchar(200) NOT NULL,
    statut varchar(30) NOT NULL DEFAULT 'EN_COURS',
    phase_id uuid,
    projet_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_checklist_securite_referentiel CHECK (referentiel IN ('OWASP_TOP10', 'ASVS', 'NATIONAL', 'AUTRE')),
    CONSTRAINT ck_checklist_securite_statut CHECK (statut IN ('EN_COURS', 'TERMINEE'))
);

CREATE TABLE IF NOT EXISTS securite.menace (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    numero integer NOT NULL,
    titre varchar(250) NOT NULL,
    description text,
    categorie_stride varchar(30) NOT NULL,
    element_cible varchar(250),
    probabilite integer,
    impact integer,
    contre_mesure text,
    statut varchar(30) NOT NULL DEFAULT 'IDENTIFIEE',
    diagramme_id uuid,
    projet_id uuid NOT NULL,
    ticket_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_menace_categorie_stride CHECK (categorie_stride IN ('USURPATION', 'ALTERATION', 'REPUDIATION', 'DIVULGATION', 'DENI_DE_SERVICE', 'ELEVATION_PRIVILEGES')),
    CONSTRAINT ck_menace_statut CHECK (statut IN ('IDENTIFIEE', 'ATTENUEE', 'ACCEPTEE', 'TRANSFEREE'))
);

CREATE TABLE IF NOT EXISTS securite.point_controle (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    ordre integer NOT NULL DEFAULT 0,
    code varchar(30) NOT NULL,
    libelle varchar(500) NOT NULL,
    statut varchar(30) NOT NULL DEFAULT 'A_VERIFIER',
    commentaire text,
    verifie_le timestamptz,
    checklist_id uuid NOT NULL,
    verifie_par_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_point_controle_statut CHECK (statut IN ('A_VERIFIER', 'CONFORME', 'NON_CONFORME', 'NON_APPLICABLE'))
);

CREATE TABLE IF NOT EXISTS securite.vulnerabilite (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    source varchar(30) NOT NULL DEFAULT 'MANUELLE',
    cvss_vecteur varchar(200),
    cvss_score numeric(3,1),
    criticite varchar(30) NOT NULL DEFAULT 'MOYENNE',
    cwe varchar(20),
    cve varchar(30),
    actif varchar(250),
    emplacement varchar(500),
    outil varchar(100),
    empreinte varchar(64),
    detectee_le timestamptz NOT NULL DEFAULT now(),
    echeance_correction date,
    corrigee_le timestamptz,
    projet_id uuid NOT NULL,
    ticket_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_vulnerabilite_criticite CHECK (criticite IN ('AUCUNE', 'FAIBLE', 'MOYENNE', 'ELEVEE', 'CRITIQUE')),
    CONSTRAINT ck_vulnerabilite_source CHECK (source IN ('MANUELLE', 'SAST', 'DAST', 'DEPENDANCES', 'CONTENEURS', 'SECRETS', 'PENTEST'))
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_vulnerabilite_ticket_id ON securite.vulnerabilite (ticket_id) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS temps.alerte_charge (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    type_element varchar(30) NOT NULL,
    element_id uuid NOT NULL,
    projet_id uuid NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT ck_alerte_charge_type_element CHECK (type_element IN ('PROJET', 'PHASE', 'TACHE'))
);

CREATE TABLE IF NOT EXISTS temps.categorie_activite (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    code varchar(30) NOT NULL,
    libelle varchar(100) NOT NULL,
    est_projet boolean NOT NULL DEFAULT true,
    actif boolean NOT NULL DEFAULT true,
    PRIMARY KEY (id)
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_categorie_activite_code ON temps.categorie_activite (code) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS temps.chronometre (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    debut timestamptz NOT NULL,
    agent_id uuid NOT NULL,
    categorie_id uuid NOT NULL,
    projet_id uuid NOT NULL,
    tache_id uuid NOT NULL,
    ticket_id uuid NOT NULL,
    PRIMARY KEY (id)
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_chronometre_agent_id ON temps.chronometre (agent_id) WHERE NOT est_supprime;

CREATE TABLE IF NOT EXISTS temps.feuille_temps (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    semaine_debut date NOT NULL,
    statut varchar(30) NOT NULL DEFAULT 'BROUILLON',
    date_soumission timestamptz,
    date_validation timestamptz,
    motif_rejet text,
    agent_id uuid NOT NULL,
    valideur_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_feuille_temps_statut CHECK (statut IN ('BROUILLON', 'SOUMISE', 'VALIDEE', 'REJETEE', 'VERROUILLEE'))
);

CREATE TABLE IF NOT EXISTS temps.saisie_temps (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    date_saisie date NOT NULL,
    duree_h numeric(5,2) NOT NULL,
    commentaire varchar(500),
    source varchar(30) NOT NULL DEFAULT 'MANUEL',
    chrono_debut timestamptz,
    chrono_fin timestamptz,
    reference_gitlab varchar(100),
    agent_id uuid NOT NULL,
    categorie_id uuid NOT NULL,
    feuille_id uuid NOT NULL,
    projet_id uuid,
    tache_id uuid,
    ticket_id uuid,
    PRIMARY KEY (id),
    CONSTRAINT ck_saisie_temps_source CHECK (source IN ('MANUEL', 'CHRONO', 'GITLAB'))
);

CREATE TABLE IF NOT EXISTS wiki.page_wiki (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    titre varchar(200) NOT NULL,
    contenu text NOT NULL DEFAULT '',
    ordre integer NOT NULL DEFAULT 0,
    numero_version integer NOT NULL DEFAULT 1,
    parent_id uuid,
    projet_id uuid NOT NULL,
    PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS wiki.version_page_wiki (
    id uuid NOT NULL DEFAULT uuidv7(),
    cree_le timestamptz NOT NULL DEFAULT now(),
    cree_par uuid,
    modifie_le timestamptz,
    modifie_par uuid,
    est_supprime boolean NOT NULL DEFAULT false,
    supprime_le timestamptz,
    supprime_par uuid,
    numero integer NOT NULL,
    titre varchar(200) NOT NULL,
    contenu text NOT NULL,
    commentaire varchar(300),
    auteur_id uuid,
    page_id uuid NOT NULL,
    PRIMARY KEY (id)
);

-- Clés étrangères
ALTER TABLE cadrage.idee DROP CONSTRAINT IF EXISTS fk_idee_auteur_id, ADD CONSTRAINT fk_idee_auteur_id FOREIGN KEY (auteur_id) REFERENCES org.agent (id) ON DELETE SET NULL;
ALTER TABLE cadrage.idee DROP CONSTRAINT IF EXISTS fk_idee_projet_id, ADD CONSTRAINT fk_idee_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE cadrage.post_it DROP CONSTRAINT IF EXISTS fk_post_it_auteur_id, ADD CONSTRAINT fk_post_it_auteur_id FOREIGN KEY (auteur_id) REFERENCES org.agent (id) ON DELETE SET NULL;
ALTER TABLE cadrage.post_it DROP CONSTRAINT IF EXISTS fk_post_it_session_id, ADD CONSTRAINT fk_post_it_session_id FOREIGN KEY (session_id) REFERENCES cadrage.session_atelier (id) ON DELETE CASCADE;
ALTER TABLE cadrage.session_atelier DROP CONSTRAINT IF EXISTS fk_session_atelier_animateur_id, ADD CONSTRAINT fk_session_atelier_animateur_id FOREIGN KEY (animateur_id) REFERENCES org.agent (id) ON DELETE SET NULL;
ALTER TABLE cadrage.session_atelier DROP CONSTRAINT IF EXISTS fk_session_atelier_projet_id, ADD CONSTRAINT fk_session_atelier_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE cadrage.vote DROP CONSTRAINT IF EXISTS fk_vote_agent_id, ADD CONSTRAINT fk_vote_agent_id FOREIGN KEY (agent_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE cadrage.vote DROP CONSTRAINT IF EXISTS fk_vote_idee_id, ADD CONSTRAINT fk_vote_idee_id FOREIGN KEY (idee_id) REFERENCES cadrage.idee (id) ON DELETE CASCADE;
ALTER TABLE cadrage.vote DROP CONSTRAINT IF EXISTS fk_vote_post_it_id, ADD CONSTRAINT fk_vote_post_it_id FOREIGN KEY (post_it_id) REFERENCES cadrage.post_it (id) ON DELETE CASCADE;
ALTER TABLE commun.abonnement DROP CONSTRAINT IF EXISTS fk_abonnement_agent_id, ADD CONSTRAINT fk_abonnement_agent_id FOREIGN KEY (agent_id) REFERENCES org.agent (id) ON DELETE CASCADE;
ALTER TABLE commun.commentaire DROP CONSTRAINT IF EXISTS fk_commentaire_auteur_id, ADD CONSTRAINT fk_commentaire_auteur_id FOREIGN KEY (auteur_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE commun.commentaire DROP CONSTRAINT IF EXISTS fk_commentaire_parent_id, ADD CONSTRAINT fk_commentaire_parent_id FOREIGN KEY (parent_id) REFERENCES commun.commentaire (id) ON DELETE CASCADE;
ALTER TABLE commun.jeton_acces DROP CONSTRAINT IF EXISTS fk_jeton_acces_agent_id, ADD CONSTRAINT fk_jeton_acces_agent_id FOREIGN KEY (agent_id) REFERENCES org.agent (id) ON DELETE CASCADE;
ALTER TABLE commun.notification DROP CONSTRAINT IF EXISTS fk_notification_destinataire_id, ADD CONSTRAINT fk_notification_destinataire_id FOREIGN KEY (destinataire_id) REFERENCES org.agent (id) ON DELETE CASCADE;
ALTER TABLE commun.piece_jointe DROP CONSTRAINT IF EXISTS fk_piece_jointe_televerse_par_id, ADD CONSTRAINT fk_piece_jointe_televerse_par_id FOREIGN KEY (televerse_par_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE commun.preference_notification DROP CONSTRAINT IF EXISTS fk_preference_notification_agent_id, ADD CONSTRAINT fk_preference_notification_agent_id FOREIGN KEY (agent_id) REFERENCES org.agent (id) ON DELETE CASCADE;
ALTER TABLE commun.vue_enregistree DROP CONSTRAINT IF EXISTS fk_vue_enregistree_agent_id, ADD CONSTRAINT fk_vue_enregistree_agent_id FOREIGN KEY (agent_id) REFERENCES org.agent (id) ON DELETE CASCADE;
ALTER TABLE commun.vue_enregistree DROP CONSTRAINT IF EXISTS fk_vue_enregistree_partage_entite_id, ADD CONSTRAINT fk_vue_enregistree_partage_entite_id FOREIGN KEY (partage_entite_id) REFERENCES org.entite_organisationnelle (id) ON DELETE SET NULL;
ALTER TABLE commun.webhook_sortant DROP CONSTRAINT IF EXISTS fk_webhook_sortant_projet_id, ADD CONSTRAINT fk_webhook_sortant_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE conception.action_ecran DROP CONSTRAINT IF EXISTS fk_action_ecran_ecran_cible_id, ADD CONSTRAINT fk_action_ecran_ecran_cible_id FOREIGN KEY (ecran_cible_id) REFERENCES conception.ecran (id) ON DELETE SET NULL;
ALTER TABLE conception.action_ecran DROP CONSTRAINT IF EXISTS fk_action_ecran_ecran_id, ADD CONSTRAINT fk_action_ecran_ecran_id FOREIGN KEY (ecran_id) REFERENCES conception.ecran (id) ON DELETE CASCADE;
ALTER TABLE conception.champ_ecran DROP CONSTRAINT IF EXISTS fk_champ_ecran_attribut_id, ADD CONSTRAINT fk_champ_ecran_attribut_id FOREIGN KEY (attribut_id) REFERENCES modelisation.attribut (id) ON DELETE SET NULL;
ALTER TABLE conception.champ_ecran DROP CONSTRAINT IF EXISTS fk_champ_ecran_ecran_id, ADD CONSTRAINT fk_champ_ecran_ecran_id FOREIGN KEY (ecran_id) REFERENCES conception.ecran (id) ON DELETE CASCADE;
ALTER TABLE conception.ecran DROP CONSTRAINT IF EXISTS fk_ecran_entite_id, ADD CONSTRAINT fk_ecran_entite_id FOREIGN KEY (entite_id) REFERENCES modelisation.entite (id) ON DELETE SET NULL;
ALTER TABLE conception.ecran DROP CONSTRAINT IF EXISTS fk_ecran_projet_id, ADD CONSTRAINT fk_ecran_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE deploiement.environnement DROP CONSTRAINT IF EXISTS fk_environnement_projet_id, ADD CONSTRAINT fk_environnement_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE deploiement.environnement DROP CONSTRAINT IF EXISTS fk_environnement_responsable_id, ADD CONSTRAINT fk_environnement_responsable_id FOREIGN KEY (responsable_id) REFERENCES org.agent (id) ON DELETE SET NULL;
ALTER TABLE deploiement.execution_deploiement DROP CONSTRAINT IF EXISTS fk_execution_deploiement_approuve_par_id, ADD CONSTRAINT fk_execution_deploiement_approuve_par_id FOREIGN KEY (approuve_par_id) REFERENCES org.agent (id) ON DELETE SET NULL;
ALTER TABLE deploiement.execution_deploiement DROP CONSTRAINT IF EXISTS fk_execution_deploiement_deploye_par_id, ADD CONSTRAINT fk_execution_deploiement_deploye_par_id FOREIGN KEY (deploye_par_id) REFERENCES org.agent (id) ON DELETE SET NULL;
ALTER TABLE deploiement.execution_deploiement DROP CONSTRAINT IF EXISTS fk_execution_deploiement_environnement_id, ADD CONSTRAINT fk_execution_deploiement_environnement_id FOREIGN KEY (environnement_id) REFERENCES deploiement.environnement (id) ON DELETE CASCADE;
ALTER TABLE exigences.critere_acceptation DROP CONSTRAINT IF EXISTS fk_critere_acceptation_user_story_id, ADD CONSTRAINT fk_critere_acceptation_user_story_id FOREIGN KEY (user_story_id) REFERENCES exigences.user_story (id) ON DELETE CASCADE;
ALTER TABLE exigences.demande_changement DROP CONSTRAINT IF EXISTS fk_demande_changement_decideur_id, ADD CONSTRAINT fk_demande_changement_decideur_id FOREIGN KEY (decideur_id) REFERENCES org.agent (id) ON DELETE SET NULL;
ALTER TABLE exigences.demande_changement DROP CONSTRAINT IF EXISTS fk_demande_changement_demandeur_id, ADD CONSTRAINT fk_demande_changement_demandeur_id FOREIGN KEY (demandeur_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE exigences.demande_changement DROP CONSTRAINT IF EXISTS fk_demande_changement_exigence_id, ADD CONSTRAINT fk_demande_changement_exigence_id FOREIGN KEY (exigence_id) REFERENCES exigences.exigence (id) ON DELETE SET NULL;
ALTER TABLE exigences.demande_changement DROP CONSTRAINT IF EXISTS fk_demande_changement_projet_id, ADD CONSTRAINT fk_demande_changement_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE exigences.exigence DROP CONSTRAINT IF EXISTS fk_exigence_idee_id, ADD CONSTRAINT fk_exigence_idee_id FOREIGN KEY (idee_id) REFERENCES cadrage.idee (id) ON DELETE SET NULL;
ALTER TABLE exigences.exigence DROP CONSTRAINT IF EXISTS fk_exigence_post_it_id, ADD CONSTRAINT fk_exigence_post_it_id FOREIGN KEY (post_it_id) REFERENCES cadrage.post_it (id) ON DELETE SET NULL;
ALTER TABLE exigences.exigence DROP CONSTRAINT IF EXISTS fk_exigence_projet_id, ADD CONSTRAINT fk_exigence_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE exigences.exigence DROP CONSTRAINT IF EXISTS fk_exigence_valide_par_id, ADD CONSTRAINT fk_exigence_valide_par_id FOREIGN KEY (valide_par_id) REFERENCES org.agent (id) ON DELETE SET NULL;
ALTER TABLE exigences.exigence DROP CONSTRAINT IF EXISTS fk_exigence_version_precedente_id, ADD CONSTRAINT fk_exigence_version_precedente_id FOREIGN KEY (version_precedente_id) REFERENCES exigences.exigence (id) ON DELETE SET NULL;
ALTER TABLE exigences.lien_tracabilite DROP CONSTRAINT IF EXISTS fk_lien_tracabilite_ecran_id, ADD CONSTRAINT fk_lien_tracabilite_ecran_id FOREIGN KEY (ecran_id) REFERENCES conception.ecran (id) ON DELETE CASCADE;
ALTER TABLE exigences.lien_tracabilite DROP CONSTRAINT IF EXISTS fk_lien_tracabilite_entite_id, ADD CONSTRAINT fk_lien_tracabilite_entite_id FOREIGN KEY (entite_id) REFERENCES modelisation.entite (id) ON DELETE CASCADE;
ALTER TABLE exigences.lien_tracabilite DROP CONSTRAINT IF EXISTS fk_lien_tracabilite_exigence_id, ADD CONSTRAINT fk_lien_tracabilite_exigence_id FOREIGN KEY (exigence_id) REFERENCES exigences.exigence (id) ON DELETE CASCADE;
ALTER TABLE exigences.lien_tracabilite DROP CONSTRAINT IF EXISTS fk_lien_tracabilite_regle_gestion_id, ADD CONSTRAINT fk_lien_tracabilite_regle_gestion_id FOREIGN KEY (regle_gestion_id) REFERENCES exigences.regle_gestion (id) ON DELETE CASCADE;
ALTER TABLE exigences.lien_tracabilite DROP CONSTRAINT IF EXISTS fk_lien_tracabilite_ticket_id, ADD CONSTRAINT fk_lien_tracabilite_ticket_id FOREIGN KEY (ticket_id) REFERENCES planif.ticket (id) ON DELETE CASCADE;
ALTER TABLE exigences.regle_gestion DROP CONSTRAINT IF EXISTS fk_regle_gestion_projet_id, ADD CONSTRAINT fk_regle_gestion_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE exigences.terme_glossaire DROP CONSTRAINT IF EXISTS fk_terme_glossaire_projet_id, ADD CONSTRAINT fk_terme_glossaire_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE exigences.user_story DROP CONSTRAINT IF EXISTS fk_user_story_exigence_id, ADD CONSTRAINT fk_user_story_exigence_id FOREIGN KEY (exigence_id) REFERENCES exigences.exigence (id) ON DELETE SET NULL;
ALTER TABLE exigences.user_story DROP CONSTRAINT IF EXISTS fk_user_story_projet_id, ADD CONSTRAINT fk_user_story_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE exigences.user_story DROP CONSTRAINT IF EXISTS fk_user_story_ticket_id, ADD CONSTRAINT fk_user_story_ticket_id FOREIGN KEY (ticket_id) REFERENCES planif.ticket (id) ON DELETE SET NULL;
ALTER TABLE modelisation.association DROP CONSTRAINT IF EXISTS fk_association_modele_id, ADD CONSTRAINT fk_association_modele_id FOREIGN KEY (modele_id) REFERENCES modelisation.modele_domaine (id) ON DELETE CASCADE;
ALTER TABLE modelisation.attribut DROP CONSTRAINT IF EXISTS fk_attribut_association_id, ADD CONSTRAINT fk_attribut_association_id FOREIGN KEY (association_id) REFERENCES modelisation.association (id) ON DELETE CASCADE;
ALTER TABLE modelisation.attribut DROP CONSTRAINT IF EXISTS fk_attribut_entite_id, ADD CONSTRAINT fk_attribut_entite_id FOREIGN KEY (entite_id) REFERENCES modelisation.entite (id) ON DELETE CASCADE;
ALTER TABLE modelisation.attribut DROP CONSTRAINT IF EXISTS fk_attribut_enumeration_id, ADD CONSTRAINT fk_attribut_enumeration_id FOREIGN KEY (enumeration_id) REFERENCES modelisation.enumeration (id) ON DELETE RESTRICT;
ALTER TABLE modelisation.cle_etrangere DROP CONSTRAINT IF EXISTS fk_cle_etrangere_colonne_id, ADD CONSTRAINT fk_cle_etrangere_colonne_id FOREIGN KEY (colonne_id) REFERENCES modelisation.colonne (id) ON DELETE CASCADE;
ALTER TABLE modelisation.cle_etrangere DROP CONSTRAINT IF EXISTS fk_cle_etrangere_colonne_referencee_id, ADD CONSTRAINT fk_cle_etrangere_colonne_referencee_id FOREIGN KEY (colonne_referencee_id) REFERENCES modelisation.colonne (id) ON DELETE CASCADE;
ALTER TABLE modelisation.cle_etrangere DROP CONSTRAINT IF EXISTS fk_cle_etrangere_patte_source_id, ADD CONSTRAINT fk_cle_etrangere_patte_source_id FOREIGN KEY (patte_source_id) REFERENCES modelisation.patte (id) ON DELETE SET NULL;
ALTER TABLE modelisation.cle_etrangere DROP CONSTRAINT IF EXISTS fk_cle_etrangere_table_id, ADD CONSTRAINT fk_cle_etrangere_table_id FOREIGN KEY (table_id) REFERENCES modelisation.table_bd (id) ON DELETE CASCADE;
ALTER TABLE modelisation.cle_etrangere DROP CONSTRAINT IF EXISTS fk_cle_etrangere_table_referencee_id, ADD CONSTRAINT fk_cle_etrangere_table_referencee_id FOREIGN KEY (table_referencee_id) REFERENCES modelisation.table_bd (id) ON DELETE CASCADE;
ALTER TABLE modelisation.colonne DROP CONSTRAINT IF EXISTS fk_colonne_attribut_source_id, ADD CONSTRAINT fk_colonne_attribut_source_id FOREIGN KEY (attribut_source_id) REFERENCES modelisation.attribut (id) ON DELETE SET NULL;
ALTER TABLE modelisation.colonne DROP CONSTRAINT IF EXISTS fk_colonne_table_id, ADD CONSTRAINT fk_colonne_table_id FOREIGN KEY (table_id) REFERENCES modelisation.table_bd (id) ON DELETE CASCADE;
ALTER TABLE modelisation.config_generation DROP CONSTRAINT IF EXISTS fk_config_generation_projet_id, ADD CONSTRAINT fk_config_generation_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE modelisation.diagramme DROP CONSTRAINT IF EXISTS fk_diagramme_modele_id, ADD CONSTRAINT fk_diagramme_modele_id FOREIGN KEY (modele_id) REFERENCES modelisation.modele_domaine (id) ON DELETE CASCADE;
ALTER TABLE modelisation.element_diagramme DROP CONSTRAINT IF EXISTS fk_element_diagramme_diagramme_id, ADD CONSTRAINT fk_element_diagramme_diagramme_id FOREIGN KEY (diagramme_id) REFERENCES modelisation.diagramme (id) ON DELETE CASCADE;
ALTER TABLE modelisation.entite DROP CONSTRAINT IF EXISTS fk_entite_attribut_libelle_id, ADD CONSTRAINT fk_entite_attribut_libelle_id FOREIGN KEY (attribut_libelle_id) REFERENCES modelisation.attribut (id) ON DELETE SET NULL;
ALTER TABLE modelisation.entite DROP CONSTRAINT IF EXISTS fk_entite_entite_parent_id, ADD CONSTRAINT fk_entite_entite_parent_id FOREIGN KEY (entite_parent_id) REFERENCES modelisation.entite (id) ON DELETE RESTRICT;
ALTER TABLE modelisation.entite DROP CONSTRAINT IF EXISTS fk_entite_module_id, ADD CONSTRAINT fk_entite_module_id FOREIGN KEY (module_id) REFERENCES modelisation.module (id) ON DELETE CASCADE;
ALTER TABLE modelisation.entite_interface DROP CONSTRAINT IF EXISTS fk_entite_interface_entite_id, ADD CONSTRAINT fk_entite_interface_entite_id FOREIGN KEY (entite_id) REFERENCES modelisation.entite (id) ON DELETE CASCADE;
ALTER TABLE modelisation.entite_interface DROP CONSTRAINT IF EXISTS fk_entite_interface_interface_id, ADD CONSTRAINT fk_entite_interface_interface_id FOREIGN KEY (interface_id) REFERENCES modelisation.entite (id) ON DELETE CASCADE;
ALTER TABLE modelisation.enumeration DROP CONSTRAINT IF EXISTS fk_enumeration_module_id, ADD CONSTRAINT fk_enumeration_module_id FOREIGN KEY (module_id) REFERENCES modelisation.module (id) ON DELETE CASCADE;
ALTER TABLE modelisation.execution_generation DROP CONSTRAINT IF EXISTS fk_execution_generation_lanceur_id, ADD CONSTRAINT fk_execution_generation_lanceur_id FOREIGN KEY (lanceur_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE modelisation.execution_generation DROP CONSTRAINT IF EXISTS fk_execution_generation_modele_id, ADD CONSTRAINT fk_execution_generation_modele_id FOREIGN KEY (modele_id) REFERENCES modelisation.modele_domaine (id) ON DELETE CASCADE;
ALTER TABLE modelisation.index_attribut DROP CONSTRAINT IF EXISTS fk_index_attribut_attribut_id, ADD CONSTRAINT fk_index_attribut_attribut_id FOREIGN KEY (attribut_id) REFERENCES modelisation.attribut (id) ON DELETE CASCADE;
ALTER TABLE modelisation.index_attribut DROP CONSTRAINT IF EXISTS fk_index_attribut_index_id, ADD CONSTRAINT fk_index_attribut_index_id FOREIGN KEY (index_id) REFERENCES modelisation.index_entite (id) ON DELETE CASCADE;
ALTER TABLE modelisation.index_entite DROP CONSTRAINT IF EXISTS fk_index_entite_entite_id, ADD CONSTRAINT fk_index_entite_entite_id FOREIGN KEY (entite_id) REFERENCES modelisation.entite (id) ON DELETE CASCADE;
ALTER TABLE modelisation.methode DROP CONSTRAINT IF EXISTS fk_methode_entite_id, ADD CONSTRAINT fk_methode_entite_id FOREIGN KEY (entite_id) REFERENCES modelisation.entite (id) ON DELETE CASCADE;
ALTER TABLE modelisation.modele_domaine DROP CONSTRAINT IF EXISTS fk_modele_domaine_projet_id, ADD CONSTRAINT fk_modele_domaine_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE modelisation.module DROP CONSTRAINT IF EXISTS fk_module_modele_id, ADD CONSTRAINT fk_module_modele_id FOREIGN KEY (modele_id) REFERENCES modelisation.modele_domaine (id) ON DELETE CASCADE;
ALTER TABLE modelisation.parametre_methode DROP CONSTRAINT IF EXISTS fk_parametre_methode_methode_id, ADD CONSTRAINT fk_parametre_methode_methode_id FOREIGN KEY (methode_id) REFERENCES modelisation.methode (id) ON DELETE CASCADE;
ALTER TABLE modelisation.patte DROP CONSTRAINT IF EXISTS fk_patte_association_id, ADD CONSTRAINT fk_patte_association_id FOREIGN KEY (association_id) REFERENCES modelisation.association (id) ON DELETE CASCADE;
ALTER TABLE modelisation.patte DROP CONSTRAINT IF EXISTS fk_patte_entite_id, ADD CONSTRAINT fk_patte_entite_id FOREIGN KEY (entite_id) REFERENCES modelisation.entite (id) ON DELETE CASCADE;
ALTER TABLE modelisation.table_bd DROP CONSTRAINT IF EXISTS fk_table_bd_association_source_id, ADD CONSTRAINT fk_table_bd_association_source_id FOREIGN KEY (association_source_id) REFERENCES modelisation.association (id) ON DELETE SET NULL;
ALTER TABLE modelisation.table_bd DROP CONSTRAINT IF EXISTS fk_table_bd_entite_source_id, ADD CONSTRAINT fk_table_bd_entite_source_id FOREIGN KEY (entite_source_id) REFERENCES modelisation.entite (id) ON DELETE SET NULL;
ALTER TABLE modelisation.table_bd DROP CONSTRAINT IF EXISTS fk_table_bd_modele_id, ADD CONSTRAINT fk_table_bd_modele_id FOREIGN KEY (modele_id) REFERENCES modelisation.modele_domaine (id) ON DELETE CASCADE;
ALTER TABLE modelisation.template_generation DROP CONSTRAINT IF EXISTS fk_template_generation_config_id, ADD CONSTRAINT fk_template_generation_config_id FOREIGN KEY (config_id) REFERENCES modelisation.config_generation (id) ON DELETE CASCADE;
ALTER TABLE modelisation.valeur_enumeration DROP CONSTRAINT IF EXISTS fk_valeur_enumeration_enumeration_id, ADD CONSTRAINT fk_valeur_enumeration_enumeration_id FOREIGN KEY (enumeration_id) REFERENCES modelisation.enumeration (id) ON DELETE CASCADE;
ALTER TABLE org.absence DROP CONSTRAINT IF EXISTS fk_absence_agent_id, ADD CONSTRAINT fk_absence_agent_id FOREIGN KEY (agent_id) REFERENCES org.agent (id) ON DELETE CASCADE;
ALTER TABLE org.agent DROP CONSTRAINT IF EXISTS fk_agent_entite_id, ADD CONSTRAINT fk_agent_entite_id FOREIGN KEY (entite_id) REFERENCES org.entite_organisationnelle (id) ON DELETE RESTRICT;
ALTER TABLE org.agent DROP CONSTRAINT IF EXISTS fk_agent_fonction_id, ADD CONSTRAINT fk_agent_fonction_id FOREIGN KEY (fonction_id) REFERENCES org.fonction (id) ON DELETE SET NULL;
ALTER TABLE org.agent_competence DROP CONSTRAINT IF EXISTS fk_agent_competence_agent_id, ADD CONSTRAINT fk_agent_competence_agent_id FOREIGN KEY (agent_id) REFERENCES org.agent (id) ON DELETE CASCADE;
ALTER TABLE org.agent_competence DROP CONSTRAINT IF EXISTS fk_agent_competence_competence_id, ADD CONSTRAINT fk_agent_competence_competence_id FOREIGN KEY (competence_id) REFERENCES org.competence (id) ON DELETE CASCADE;
ALTER TABLE org.delegation DROP CONSTRAINT IF EXISTS fk_delegation_delegant_id, ADD CONSTRAINT fk_delegation_delegant_id FOREIGN KEY (delegant_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE org.delegation DROP CONSTRAINT IF EXISTS fk_delegation_delegataire_id, ADD CONSTRAINT fk_delegation_delegataire_id FOREIGN KEY (delegataire_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE org.delegation DROP CONSTRAINT IF EXISTS fk_delegation_entite_id, ADD CONSTRAINT fk_delegation_entite_id FOREIGN KEY (entite_id) REFERENCES org.entite_organisationnelle (id) ON DELETE RESTRICT;
ALTER TABLE org.entite_organisationnelle DROP CONSTRAINT IF EXISTS fk_entite_organisationnelle_parent_id, ADD CONSTRAINT fk_entite_organisationnelle_parent_id FOREIGN KEY (parent_id) REFERENCES org.entite_organisationnelle (id) ON DELETE RESTRICT;
ALTER TABLE org.entite_organisationnelle DROP CONSTRAINT IF EXISTS fk_entite_organisationnelle_responsable_id, ADD CONSTRAINT fk_entite_organisationnelle_responsable_id FOREIGN KEY (responsable_id) REFERENCES org.agent (id) ON DELETE SET NULL;
ALTER TABLE org.rattachement DROP CONSTRAINT IF EXISTS fk_rattachement_agent_id, ADD CONSTRAINT fk_rattachement_agent_id FOREIGN KEY (agent_id) REFERENCES org.agent (id) ON DELETE CASCADE;
ALTER TABLE org.rattachement DROP CONSTRAINT IF EXISTS fk_rattachement_entite_id, ADD CONSTRAINT fk_rattachement_entite_id FOREIGN KEY (entite_id) REFERENCES org.entite_organisationnelle (id) ON DELETE RESTRICT;
ALTER TABLE planif.action_automatisation DROP CONSTRAINT IF EXISTS fk_action_automatisation_agent_id, ADD CONSTRAINT fk_action_automatisation_agent_id FOREIGN KEY (agent_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE planif.action_automatisation DROP CONSTRAINT IF EXISTS fk_action_automatisation_regle_id, ADD CONSTRAINT fk_action_automatisation_regle_id FOREIGN KEY (regle_id) REFERENCES planif.regle_automatisation (id) ON DELETE CASCADE;
ALTER TABLE planif.action_automatisation DROP CONSTRAINT IF EXISTS fk_action_automatisation_statut_id, ADD CONSTRAINT fk_action_automatisation_statut_id FOREIGN KEY (statut_id) REFERENCES planif.statut_workflow (id) ON DELETE RESTRICT;
ALTER TABLE planif.baseline DROP CONSTRAINT IF EXISTS fk_baseline_projet_id, ADD CONSTRAINT fk_baseline_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE planif.baseline_tache DROP CONSTRAINT IF EXISTS fk_baseline_tache_baseline_id, ADD CONSTRAINT fk_baseline_tache_baseline_id FOREIGN KEY (baseline_id) REFERENCES planif.baseline (id) ON DELETE CASCADE;
ALTER TABLE planif.baseline_tache DROP CONSTRAINT IF EXISTS fk_baseline_tache_tache_id, ADD CONSTRAINT fk_baseline_tache_tache_id FOREIGN KEY (tache_id) REFERENCES planif.tache (id) ON DELETE CASCADE;
ALTER TABLE planif.dependance_tache DROP CONSTRAINT IF EXISTS fk_dependance_tache_predecesseur_id, ADD CONSTRAINT fk_dependance_tache_predecesseur_id FOREIGN KEY (predecesseur_id) REFERENCES planif.tache (id) ON DELETE CASCADE;
ALTER TABLE planif.dependance_tache DROP CONSTRAINT IF EXISTS fk_dependance_tache_successeur_id, ADD CONSTRAINT fk_dependance_tache_successeur_id FOREIGN KEY (successeur_id) REFERENCES planif.tache (id) ON DELETE CASCADE;
ALTER TABLE planif.derogation_ordre DROP CONSTRAINT IF EXISTS fk_derogation_ordre_agent_id, ADD CONSTRAINT fk_derogation_ordre_agent_id FOREIGN KEY (agent_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE planif.derogation_ordre DROP CONSTRAINT IF EXISTS fk_derogation_ordre_predecesseur_id, ADD CONSTRAINT fk_derogation_ordre_predecesseur_id FOREIGN KEY (predecesseur_id) REFERENCES planif.tache (id) ON DELETE CASCADE;
ALTER TABLE planif.derogation_ordre DROP CONSTRAINT IF EXISTS fk_derogation_ordre_tache_id, ADD CONSTRAINT fk_derogation_ordre_tache_id FOREIGN KEY (tache_id) REFERENCES planif.tache (id) ON DELETE CASCADE;
ALTER TABLE planif.execution_automatisation DROP CONSTRAINT IF EXISTS fk_execution_automatisation_projet_id, ADD CONSTRAINT fk_execution_automatisation_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE planif.execution_automatisation DROP CONSTRAINT IF EXISTS fk_execution_automatisation_regle_id, ADD CONSTRAINT fk_execution_automatisation_regle_id FOREIGN KEY (regle_id) REFERENCES planif.regle_automatisation (id) ON DELETE CASCADE;
ALTER TABLE planif.execution_automatisation DROP CONSTRAINT IF EXISTS fk_execution_automatisation_ticket_id, ADD CONSTRAINT fk_execution_automatisation_ticket_id FOREIGN KEY (ticket_id) REFERENCES planif.ticket (id) ON DELETE CASCADE;
ALTER TABLE planif.lien_ticket DROP CONSTRAINT IF EXISTS fk_lien_ticket_cible_id, ADD CONSTRAINT fk_lien_ticket_cible_id FOREIGN KEY (cible_id) REFERENCES planif.ticket (id) ON DELETE CASCADE;
ALTER TABLE planif.lien_ticket DROP CONSTRAINT IF EXISTS fk_lien_ticket_source_id, ADD CONSTRAINT fk_lien_ticket_source_id FOREIGN KEY (source_id) REFERENCES planif.ticket (id) ON DELETE CASCADE;
ALTER TABLE planif.livrable DROP CONSTRAINT IF EXISTS fk_livrable_phase_id, ADD CONSTRAINT fk_livrable_phase_id FOREIGN KEY (phase_id) REFERENCES planif.phase (id) ON DELETE CASCADE;
ALTER TABLE planif.phase DROP CONSTRAINT IF EXISTS fk_phase_projet_id, ADD CONSTRAINT fk_phase_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE planif.point_retrospective DROP CONSTRAINT IF EXISTS fk_point_retrospective_auteur_id, ADD CONSTRAINT fk_point_retrospective_auteur_id FOREIGN KEY (auteur_id) REFERENCES org.agent (id) ON DELETE SET NULL;
ALTER TABLE planif.point_retrospective DROP CONSTRAINT IF EXISTS fk_point_retrospective_sprint_id, ADD CONSTRAINT fk_point_retrospective_sprint_id FOREIGN KEY (sprint_id) REFERENCES planif.sprint (id) ON DELETE CASCADE;
ALTER TABLE planif.point_retrospective DROP CONSTRAINT IF EXISTS fk_point_retrospective_ticket_id, ADD CONSTRAINT fk_point_retrospective_ticket_id FOREIGN KEY (ticket_id) REFERENCES planif.ticket (id) ON DELETE SET NULL;
ALTER TABLE planif.regle_automatisation DROP CONSTRAINT IF EXISTS fk_regle_automatisation_projet_id, ADD CONSTRAINT fk_regle_automatisation_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE planif.regle_automatisation DROP CONSTRAINT IF EXISTS fk_regle_automatisation_si_statut_id, ADD CONSTRAINT fk_regle_automatisation_si_statut_id FOREIGN KEY (si_statut_id) REFERENCES planif.statut_workflow (id) ON DELETE RESTRICT;
ALTER TABLE planif.regle_automatisation DROP CONSTRAINT IF EXISTS fk_regle_automatisation_si_type_ticket_id, ADD CONSTRAINT fk_regle_automatisation_si_type_ticket_id FOREIGN KEY (si_type_ticket_id) REFERENCES planif.type_ticket (id) ON DELETE RESTRICT;
ALTER TABLE planif.sprint DROP CONSTRAINT IF EXISTS fk_sprint_phase_id, ADD CONSTRAINT fk_sprint_phase_id FOREIGN KEY (phase_id) REFERENCES planif.phase (id) ON DELETE RESTRICT;
ALTER TABLE planif.sprint DROP CONSTRAINT IF EXISTS fk_sprint_projet_id, ADD CONSTRAINT fk_sprint_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE planif.sprint_membre DROP CONSTRAINT IF EXISTS fk_sprint_membre_agent_id, ADD CONSTRAINT fk_sprint_membre_agent_id FOREIGN KEY (agent_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE planif.sprint_membre DROP CONSTRAINT IF EXISTS fk_sprint_membre_sprint_id, ADD CONSTRAINT fk_sprint_membre_sprint_id FOREIGN KEY (sprint_id) REFERENCES planif.sprint (id) ON DELETE RESTRICT;
ALTER TABLE planif.sprint_ticket DROP CONSTRAINT IF EXISTS fk_sprint_ticket_sprint_id, ADD CONSTRAINT fk_sprint_ticket_sprint_id FOREIGN KEY (sprint_id) REFERENCES planif.sprint (id) ON DELETE CASCADE;
ALTER TABLE planif.sprint_ticket DROP CONSTRAINT IF EXISTS fk_sprint_ticket_ticket_id, ADD CONSTRAINT fk_sprint_ticket_ticket_id FOREIGN KEY (ticket_id) REFERENCES planif.ticket (id) ON DELETE CASCADE;
ALTER TABLE planif.statut_workflow DROP CONSTRAINT IF EXISTS fk_statut_workflow_workflow_id, ADD CONSTRAINT fk_statut_workflow_workflow_id FOREIGN KEY (workflow_id) REFERENCES planif.workflow (id) ON DELETE CASCADE;
ALTER TABLE planif.tache DROP CONSTRAINT IF EXISTS fk_tache_phase_id, ADD CONSTRAINT fk_tache_phase_id FOREIGN KEY (phase_id) REFERENCES planif.phase (id) ON DELETE CASCADE;
ALTER TABLE planif.tache DROP CONSTRAINT IF EXISTS fk_tache_projet_id, ADD CONSTRAINT fk_tache_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE planif.tache DROP CONSTRAINT IF EXISTS fk_tache_responsable_id, ADD CONSTRAINT fk_tache_responsable_id FOREIGN KEY (responsable_id) REFERENCES org.agent (id) ON DELETE SET NULL;
ALTER TABLE planif.tache DROP CONSTRAINT IF EXISTS fk_tache_statut_id, ADD CONSTRAINT fk_tache_statut_id FOREIGN KEY (statut_id) REFERENCES planif.statut_workflow (id) ON DELETE RESTRICT;
ALTER TABLE planif.ticket DROP CONSTRAINT IF EXISTS fk_ticket_assigne_id, ADD CONSTRAINT fk_ticket_assigne_id FOREIGN KEY (assigne_id) REFERENCES org.agent (id) ON DELETE SET NULL;
ALTER TABLE planif.ticket DROP CONSTRAINT IF EXISTS fk_ticket_projet_id, ADD CONSTRAINT fk_ticket_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE planif.ticket DROP CONSTRAINT IF EXISTS fk_ticket_rapporteur_id, ADD CONSTRAINT fk_ticket_rapporteur_id FOREIGN KEY (rapporteur_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE planif.ticket DROP CONSTRAINT IF EXISTS fk_ticket_statut_id, ADD CONSTRAINT fk_ticket_statut_id FOREIGN KEY (statut_id) REFERENCES planif.statut_workflow (id) ON DELETE RESTRICT;
ALTER TABLE planif.ticket DROP CONSTRAINT IF EXISTS fk_ticket_tache_id, ADD CONSTRAINT fk_ticket_tache_id FOREIGN KEY (tache_id) REFERENCES planif.tache (id) ON DELETE CASCADE;
ALTER TABLE planif.ticket DROP CONSTRAINT IF EXISTS fk_ticket_type_ticket_id, ADD CONSTRAINT fk_ticket_type_ticket_id FOREIGN KEY (type_ticket_id) REFERENCES planif.type_ticket (id) ON DELETE RESTRICT;
ALTER TABLE planif.transition DROP CONSTRAINT IF EXISTS fk_transition_statut_depuis_id, ADD CONSTRAINT fk_transition_statut_depuis_id FOREIGN KEY (statut_depuis_id) REFERENCES planif.statut_workflow (id) ON DELETE CASCADE;
ALTER TABLE planif.transition DROP CONSTRAINT IF EXISTS fk_transition_statut_vers_id, ADD CONSTRAINT fk_transition_statut_vers_id FOREIGN KEY (statut_vers_id) REFERENCES planif.statut_workflow (id) ON DELETE CASCADE;
ALTER TABLE planif.transition DROP CONSTRAINT IF EXISTS fk_transition_workflow_id, ADD CONSTRAINT fk_transition_workflow_id FOREIGN KEY (workflow_id) REFERENCES planif.workflow (id) ON DELETE CASCADE;
ALTER TABLE planif.type_ticket DROP CONSTRAINT IF EXISTS fk_type_ticket_workflow_id, ADD CONSTRAINT fk_type_ticket_workflow_id FOREIGN KEY (workflow_id) REFERENCES planif.workflow (id) ON DELETE RESTRICT;
ALTER TABLE planif.validation_phase DROP CONSTRAINT IF EXISTS fk_validation_phase_phase_id, ADD CONSTRAINT fk_validation_phase_phase_id FOREIGN KEY (phase_id) REFERENCES planif.phase (id) ON DELETE CASCADE;
ALTER TABLE planif.validation_phase DROP CONSTRAINT IF EXISTS fk_validation_phase_valideur_id, ADD CONSTRAINT fk_validation_phase_valideur_id FOREIGN KEY (valideur_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE planif.vote_poker DROP CONSTRAINT IF EXISTS fk_vote_poker_agent_id, ADD CONSTRAINT fk_vote_poker_agent_id FOREIGN KEY (agent_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE planif.vote_poker DROP CONSTRAINT IF EXISTS fk_vote_poker_sprint_ticket_id, ADD CONSTRAINT fk_vote_poker_sprint_ticket_id FOREIGN KEY (sprint_ticket_id) REFERENCES planif.sprint_ticket (id) ON DELETE RESTRICT;
ALTER TABLE projet.affectation_projet DROP CONSTRAINT IF EXISTS fk_affectation_projet_affecte_par_id, ADD CONSTRAINT fk_affectation_projet_affecte_par_id FOREIGN KEY (affecte_par_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE projet.affectation_projet DROP CONSTRAINT IF EXISTS fk_affectation_projet_entite_cible_id, ADD CONSTRAINT fk_affectation_projet_entite_cible_id FOREIGN KEY (entite_cible_id) REFERENCES org.entite_organisationnelle (id) ON DELETE RESTRICT;
ALTER TABLE projet.affectation_projet DROP CONSTRAINT IF EXISTS fk_affectation_projet_entite_source_id, ADD CONSTRAINT fk_affectation_projet_entite_source_id FOREIGN KEY (entite_source_id) REFERENCES org.entite_organisationnelle (id) ON DELETE RESTRICT;
ALTER TABLE projet.affectation_projet DROP CONSTRAINT IF EXISTS fk_affectation_projet_precedente_id, ADD CONSTRAINT fk_affectation_projet_precedente_id FOREIGN KEY (precedente_id) REFERENCES projet.affectation_projet (id) ON DELETE SET NULL;
ALTER TABLE projet.affectation_projet DROP CONSTRAINT IF EXISTS fk_affectation_projet_projet_id, ADD CONSTRAINT fk_affectation_projet_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE projet.affectation_projet DROP CONSTRAINT IF EXISTS fk_affectation_projet_repondu_par_id, ADD CONSTRAINT fk_affectation_projet_repondu_par_id FOREIGN KEY (repondu_par_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE projet.depot_gitlab DROP CONSTRAINT IF EXISTS fk_depot_gitlab_projet_id, ADD CONSTRAINT fk_depot_gitlab_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE projet.element_raid DROP CONSTRAINT IF EXISTS fk_element_raid_projet_id, ADD CONSTRAINT fk_element_raid_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE projet.element_raid DROP CONSTRAINT IF EXISTS fk_element_raid_responsable_id, ADD CONSTRAINT fk_element_raid_responsable_id FOREIGN KEY (responsable_id) REFERENCES org.agent (id) ON DELETE SET NULL;
ALTER TABLE projet.jalon DROP CONSTRAINT IF EXISTS fk_jalon_phase_id, ADD CONSTRAINT fk_jalon_phase_id FOREIGN KEY (phase_id) REFERENCES planif.phase (id) ON DELETE SET NULL;
ALTER TABLE projet.jalon DROP CONSTRAINT IF EXISTS fk_jalon_projet_id, ADD CONSTRAINT fk_jalon_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE projet.membre_projet DROP CONSTRAINT IF EXISTS fk_membre_projet_affecte_par_id, ADD CONSTRAINT fk_membre_projet_affecte_par_id FOREIGN KEY (affecte_par_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE projet.membre_projet DROP CONSTRAINT IF EXISTS fk_membre_projet_agent_id, ADD CONSTRAINT fk_membre_projet_agent_id FOREIGN KEY (agent_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE projet.membre_projet DROP CONSTRAINT IF EXISTS fk_membre_projet_projet_id, ADD CONSTRAINT fk_membre_projet_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE projet.modele_phase DROP CONSTRAINT IF EXISTS fk_modele_phase_type_projet_id, ADD CONSTRAINT fk_modele_phase_type_projet_id FOREIGN KEY (type_projet_id) REFERENCES projet.type_projet (id) ON DELETE CASCADE;
ALTER TABLE projet.projet DROP CONSTRAINT IF EXISTS fk_projet_chef_projet_id, ADD CONSTRAINT fk_projet_chef_projet_id FOREIGN KEY (chef_projet_id) REFERENCES org.agent (id) ON DELETE SET NULL;
ALTER TABLE projet.projet DROP CONSTRAINT IF EXISTS fk_projet_createur_id, ADD CONSTRAINT fk_projet_createur_id FOREIGN KEY (createur_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE projet.projet DROP CONSTRAINT IF EXISTS fk_projet_entite_creatrice_id, ADD CONSTRAINT fk_projet_entite_creatrice_id FOREIGN KEY (entite_creatrice_id) REFERENCES org.entite_organisationnelle (id) ON DELETE RESTRICT;
ALTER TABLE projet.projet DROP CONSTRAINT IF EXISTS fk_projet_entite_porteuse_id, ADD CONSTRAINT fk_projet_entite_porteuse_id FOREIGN KEY (entite_porteuse_id) REFERENCES org.entite_organisationnelle (id) ON DELETE RESTRICT;
ALTER TABLE projet.projet DROP CONSTRAINT IF EXISTS fk_projet_type_projet_id, ADD CONSTRAINT fk_projet_type_projet_id FOREIGN KEY (type_projet_id) REFERENCES projet.type_projet (id) ON DELETE RESTRICT;
ALTER TABLE qualite.campagne_test DROP CONSTRAINT IF EXISTS fk_campagne_test_environnement_id, ADD CONSTRAINT fk_campagne_test_environnement_id FOREIGN KEY (environnement_id) REFERENCES deploiement.environnement (id) ON DELETE SET NULL;
ALTER TABLE qualite.campagne_test DROP CONSTRAINT IF EXISTS fk_campagne_test_plan_test_id, ADD CONSTRAINT fk_campagne_test_plan_test_id FOREIGN KEY (plan_test_id) REFERENCES qualite.plan_test (id) ON DELETE CASCADE;
ALTER TABLE qualite.campagne_test DROP CONSTRAINT IF EXISTS fk_campagne_test_projet_id, ADD CONSTRAINT fk_campagne_test_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE qualite.campagne_test DROP CONSTRAINT IF EXISTS fk_campagne_test_valide_par_id, ADD CONSTRAINT fk_campagne_test_valide_par_id FOREIGN KEY (valide_par_id) REFERENCES org.agent (id) ON DELETE SET NULL;
ALTER TABLE qualite.cas_test DROP CONSTRAINT IF EXISTS fk_cas_test_critere_acceptation_id, ADD CONSTRAINT fk_cas_test_critere_acceptation_id FOREIGN KEY (critere_acceptation_id) REFERENCES exigences.critere_acceptation (id) ON DELETE SET NULL;
ALTER TABLE qualite.cas_test DROP CONSTRAINT IF EXISTS fk_cas_test_exigence_id, ADD CONSTRAINT fk_cas_test_exigence_id FOREIGN KEY (exigence_id) REFERENCES exigences.exigence (id) ON DELETE SET NULL;
ALTER TABLE qualite.cas_test DROP CONSTRAINT IF EXISTS fk_cas_test_plan_test_id, ADD CONSTRAINT fk_cas_test_plan_test_id FOREIGN KEY (plan_test_id) REFERENCES qualite.plan_test (id) ON DELETE CASCADE;
ALTER TABLE qualite.cas_test DROP CONSTRAINT IF EXISTS fk_cas_test_projet_id, ADD CONSTRAINT fk_cas_test_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE qualite.execution_test DROP CONSTRAINT IF EXISTS fk_execution_test_campagne_id, ADD CONSTRAINT fk_execution_test_campagne_id FOREIGN KEY (campagne_id) REFERENCES qualite.campagne_test (id) ON DELETE CASCADE;
ALTER TABLE qualite.execution_test DROP CONSTRAINT IF EXISTS fk_execution_test_cas_test_id, ADD CONSTRAINT fk_execution_test_cas_test_id FOREIGN KEY (cas_test_id) REFERENCES qualite.cas_test (id) ON DELETE CASCADE;
ALTER TABLE qualite.execution_test DROP CONSTRAINT IF EXISTS fk_execution_test_executeur_id, ADD CONSTRAINT fk_execution_test_executeur_id FOREIGN KEY (executeur_id) REFERENCES org.agent (id) ON DELETE SET NULL;
ALTER TABLE qualite.execution_test DROP CONSTRAINT IF EXISTS fk_execution_test_ticket_id, ADD CONSTRAINT fk_execution_test_ticket_id FOREIGN KEY (ticket_id) REFERENCES planif.ticket (id) ON DELETE SET NULL;
ALTER TABLE qualite.plan_test DROP CONSTRAINT IF EXISTS fk_plan_test_projet_id, ADD CONSTRAINT fk_plan_test_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE securite.checklist_securite DROP CONSTRAINT IF EXISTS fk_checklist_securite_phase_id, ADD CONSTRAINT fk_checklist_securite_phase_id FOREIGN KEY (phase_id) REFERENCES planif.phase (id) ON DELETE SET NULL;
ALTER TABLE securite.checklist_securite DROP CONSTRAINT IF EXISTS fk_checklist_securite_projet_id, ADD CONSTRAINT fk_checklist_securite_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE securite.menace DROP CONSTRAINT IF EXISTS fk_menace_diagramme_id, ADD CONSTRAINT fk_menace_diagramme_id FOREIGN KEY (diagramme_id) REFERENCES modelisation.diagramme (id) ON DELETE SET NULL;
ALTER TABLE securite.menace DROP CONSTRAINT IF EXISTS fk_menace_projet_id, ADD CONSTRAINT fk_menace_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE securite.menace DROP CONSTRAINT IF EXISTS fk_menace_ticket_id, ADD CONSTRAINT fk_menace_ticket_id FOREIGN KEY (ticket_id) REFERENCES planif.ticket (id) ON DELETE SET NULL;
ALTER TABLE securite.point_controle DROP CONSTRAINT IF EXISTS fk_point_controle_checklist_id, ADD CONSTRAINT fk_point_controle_checklist_id FOREIGN KEY (checklist_id) REFERENCES securite.checklist_securite (id) ON DELETE CASCADE;
ALTER TABLE securite.point_controle DROP CONSTRAINT IF EXISTS fk_point_controle_verifie_par_id, ADD CONSTRAINT fk_point_controle_verifie_par_id FOREIGN KEY (verifie_par_id) REFERENCES org.agent (id) ON DELETE SET NULL;
ALTER TABLE securite.vulnerabilite DROP CONSTRAINT IF EXISTS fk_vulnerabilite_projet_id, ADD CONSTRAINT fk_vulnerabilite_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE securite.vulnerabilite DROP CONSTRAINT IF EXISTS fk_vulnerabilite_ticket_id, ADD CONSTRAINT fk_vulnerabilite_ticket_id FOREIGN KEY (ticket_id) REFERENCES planif.ticket (id) ON DELETE CASCADE;
ALTER TABLE temps.alerte_charge DROP CONSTRAINT IF EXISTS fk_alerte_charge_projet_id, ADD CONSTRAINT fk_alerte_charge_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE RESTRICT;
ALTER TABLE temps.chronometre DROP CONSTRAINT IF EXISTS fk_chronometre_agent_id, ADD CONSTRAINT fk_chronometre_agent_id FOREIGN KEY (agent_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE temps.chronometre DROP CONSTRAINT IF EXISTS fk_chronometre_categorie_id, ADD CONSTRAINT fk_chronometre_categorie_id FOREIGN KEY (categorie_id) REFERENCES temps.categorie_activite (id) ON DELETE RESTRICT;
ALTER TABLE temps.chronometre DROP CONSTRAINT IF EXISTS fk_chronometre_projet_id, ADD CONSTRAINT fk_chronometre_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE RESTRICT;
ALTER TABLE temps.chronometre DROP CONSTRAINT IF EXISTS fk_chronometre_tache_id, ADD CONSTRAINT fk_chronometre_tache_id FOREIGN KEY (tache_id) REFERENCES planif.tache (id) ON DELETE RESTRICT;
ALTER TABLE temps.chronometre DROP CONSTRAINT IF EXISTS fk_chronometre_ticket_id, ADD CONSTRAINT fk_chronometre_ticket_id FOREIGN KEY (ticket_id) REFERENCES planif.ticket (id) ON DELETE RESTRICT;
ALTER TABLE temps.feuille_temps DROP CONSTRAINT IF EXISTS fk_feuille_temps_agent_id, ADD CONSTRAINT fk_feuille_temps_agent_id FOREIGN KEY (agent_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE temps.feuille_temps DROP CONSTRAINT IF EXISTS fk_feuille_temps_valideur_id, ADD CONSTRAINT fk_feuille_temps_valideur_id FOREIGN KEY (valideur_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE temps.saisie_temps DROP CONSTRAINT IF EXISTS fk_saisie_temps_agent_id, ADD CONSTRAINT fk_saisie_temps_agent_id FOREIGN KEY (agent_id) REFERENCES org.agent (id) ON DELETE RESTRICT;
ALTER TABLE temps.saisie_temps DROP CONSTRAINT IF EXISTS fk_saisie_temps_categorie_id, ADD CONSTRAINT fk_saisie_temps_categorie_id FOREIGN KEY (categorie_id) REFERENCES temps.categorie_activite (id) ON DELETE RESTRICT;
ALTER TABLE temps.saisie_temps DROP CONSTRAINT IF EXISTS fk_saisie_temps_feuille_id, ADD CONSTRAINT fk_saisie_temps_feuille_id FOREIGN KEY (feuille_id) REFERENCES temps.feuille_temps (id) ON DELETE CASCADE;
ALTER TABLE temps.saisie_temps DROP CONSTRAINT IF EXISTS fk_saisie_temps_projet_id, ADD CONSTRAINT fk_saisie_temps_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE RESTRICT;
ALTER TABLE temps.saisie_temps DROP CONSTRAINT IF EXISTS fk_saisie_temps_tache_id, ADD CONSTRAINT fk_saisie_temps_tache_id FOREIGN KEY (tache_id) REFERENCES planif.tache (id) ON DELETE RESTRICT;
ALTER TABLE temps.saisie_temps DROP CONSTRAINT IF EXISTS fk_saisie_temps_ticket_id, ADD CONSTRAINT fk_saisie_temps_ticket_id FOREIGN KEY (ticket_id) REFERENCES planif.ticket (id) ON DELETE RESTRICT;
ALTER TABLE wiki.page_wiki DROP CONSTRAINT IF EXISTS fk_page_wiki_parent_id, ADD CONSTRAINT fk_page_wiki_parent_id FOREIGN KEY (parent_id) REFERENCES wiki.page_wiki (id) ON DELETE RESTRICT;
ALTER TABLE wiki.page_wiki DROP CONSTRAINT IF EXISTS fk_page_wiki_projet_id, ADD CONSTRAINT fk_page_wiki_projet_id FOREIGN KEY (projet_id) REFERENCES projet.projet (id) ON DELETE CASCADE;
ALTER TABLE wiki.version_page_wiki DROP CONSTRAINT IF EXISTS fk_version_page_wiki_auteur_id, ADD CONSTRAINT fk_version_page_wiki_auteur_id FOREIGN KEY (auteur_id) REFERENCES org.agent (id) ON DELETE SET NULL;
ALTER TABLE wiki.version_page_wiki DROP CONSTRAINT IF EXISTS fk_version_page_wiki_page_id, ADD CONSTRAINT fk_version_page_wiki_page_id FOREIGN KEY (page_id) REFERENCES wiki.page_wiki (id) ON DELETE CASCADE;
