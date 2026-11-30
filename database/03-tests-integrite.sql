-- =============================================================================
-- Tests d'intégrité du schéma (à exécuter sur une base de TEST après 01 et 02)
-- Chaque bloc « attendu ERREUR » doit échouer ; les autres doivent réussir.
-- psql -d <base_test> -f 03-tests-integrite.sql
-- =============================================================================
\set ON_ERROR_STOP 0
\set VERBOSITY terse
-- Organigramme : 1 direction, 2 divisions, 1 service par division
INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES
 ('00000000-0000-7000-8000-000000000001','DSI','Direction SI','DIRECTION',NULL,'d1'),
 ('00000000-0000-7000-8000-000000000002','DEV','Division Dev','DIVISION','00000000-0000-7000-8000-000000000001','d1.dv1'),
 ('00000000-0000-7000-8000-000000000003','INF','Division Infra','DIVISION','00000000-0000-7000-8000-000000000001','d1.dv2'),
 ('00000000-0000-7000-8000-000000000004','SAPP','Service Applis','SERVICE','00000000-0000-7000-8000-000000000002','d1.dv1.s1'),
 ('00000000-0000-7000-8000-000000000005','SRES','Service Reseau','SERVICE','00000000-0000-7000-8000-000000000003','d1.dv2.s2');

INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES
 ('00000000-0000-7000-8000-0000000000a1','M1','Dir','A','dir@x.ma','00000000-0000-7000-8000-000000000001'),
 ('00000000-0000-7000-8000-0000000000a2','M2','ChefDiv','B','div@x.ma','00000000-0000-7000-8000-000000000002'),
 ('00000000-0000-7000-8000-0000000000a3','M3','ChefSrv','C','srv@x.ma','00000000-0000-7000-8000-000000000004'),
 ('00000000-0000-7000-8000-0000000000a4','M4','Agent','D','agt@x.ma','00000000-0000-7000-8000-000000000004');
UPDATE org.entite_organisationnelle SET responsable_id='00000000-0000-7000-8000-0000000000a1' WHERE code='DSI';

\echo '--- T1 attendu ERREUR : email en double (casse differente)'
INSERT INTO org.agent (matricule, nom, prenom, email, entite_id) VALUES ('M9','X','Y','DIR@x.ma','00000000-0000-7000-8000-000000000001');

-- Deux projets : un dans le service Applis (division Dev), un dans le service Reseau (division Infra)
INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, entite_porteuse_id, chemin_entite)
SELECT v.id::uuid, v.code, v.intitule, tp.id, '00000000-0000-7000-8000-0000000000a1', '00000000-0000-7000-8000-000000000001', v.porteuse::uuid, v.chemin::ltree
FROM projet.type_projet tp,
 (VALUES ('00000000-0000-7000-8000-0000000000b1','PRJ-2026-0001','Portail citoyen','00000000-0000-7000-8000-000000000004','d1.dv1.s1'),
         ('00000000-0000-7000-8000-0000000000b2','PRJ-2026-0002','Refonte reseau','00000000-0000-7000-8000-000000000005','d1.dv2.s2')) v(id,code,intitule,porteuse,chemin)
WHERE tp.code='DEV';

\echo '--- T2 perimetre : directeur (d1) attend 2, chef division Dev (d1.dv1) attend 1, chef service Reseau attend 1'
SELECT 'directeur' qui, count(*) FROM projet.projet WHERE chemin_entite <@ 'd1'
UNION ALL SELECT 'chef_div_dev', count(*) FROM projet.projet WHERE chemin_entite <@ 'd1.dv1'
UNION ALL SELECT 'chef_srv_reseau', count(*) FROM projet.projet WHERE chemin_entite <@ 'd1.dv2.s2';

-- Affectation en cascade
INSERT INTO projet.affectation_projet (projet_id, entite_source_id, entite_cible_id, niveau_cible, affecte_par_id)
VALUES ('00000000-0000-7000-8000-0000000000b1','00000000-0000-7000-8000-000000000001','00000000-0000-7000-8000-000000000002','DIVISION','00000000-0000-7000-8000-0000000000a1');
\echo '--- T3 attendu ERREUR : deux affectations actives pour le meme projet'
INSERT INTO projet.affectation_projet (projet_id, entite_source_id, entite_cible_id, niveau_cible, affecte_par_id)
VALUES ('00000000-0000-7000-8000-0000000000b1','00000000-0000-7000-8000-000000000002','00000000-0000-7000-8000-000000000004','SERVICE','00000000-0000-7000-8000-0000000000a2');
\echo '--- T4 attendu ERREUR : renvoi sans motif'
UPDATE projet.affectation_projet SET statut='RENVOYEE' WHERE projet_id='00000000-0000-7000-8000-0000000000b1';

-- Phase, taches, dependances
INSERT INTO planif.phase (id, projet_id, nom, ordre) VALUES ('00000000-0000-7000-8000-0000000000c1','00000000-0000-7000-8000-0000000000b1','Conception',1);
INSERT INTO planif.tache (id, phase_id, projet_id, code_wbs, titre, ordre, statut_id)
SELECT v.id::uuid, '00000000-0000-7000-8000-0000000000c1', '00000000-0000-7000-8000-0000000000b1', v.wbs, v.titre, v.ordre, s.id
FROM planif.statut_workflow s JOIN planif.workflow w ON w.id=s.workflow_id AND w.code='WF_TACHE' AND s.est_initial,
 (VALUES ('00000000-0000-7000-8000-0000000000d1','1.1','MCD',1),('00000000-0000-7000-8000-0000000000d2','1.2','MLD',2)) v(id,wbs,titre,ordre);
INSERT INTO planif.dependance_tache (predecesseur_id, successeur_id) VALUES ('00000000-0000-7000-8000-0000000000d1','00000000-0000-7000-8000-0000000000d2');
\echo '--- T5 attendu ERREUR : dependance d une tache sur elle-meme'
INSERT INTO planif.dependance_tache (predecesseur_id, successeur_id) VALUES ('00000000-0000-7000-8000-0000000000d1','00000000-0000-7000-8000-0000000000d1');
\echo '--- T6 attendu ERREUR : charge optimiste > estimee'
UPDATE planif.tache SET charge_estimee_h=10, charge_optimiste_h=12 WHERE code_wbs='1.1';

-- Numerotation atomique des tickets
\echo '--- T7 numero de ticket attendu PRJ-2026-0001-T1'
WITH n AS (UPDATE projet.projet SET prochain_numero_ticket = prochain_numero_ticket + 1
           WHERE id='00000000-0000-7000-8000-0000000000b1' RETURNING code, prochain_numero_ticket - 1 AS num)
INSERT INTO planif.ticket (tache_id, projet_id, numero, type_ticket_id, statut_id, titre, rapporteur_id)
SELECT '00000000-0000-7000-8000-0000000000d1','00000000-0000-7000-8000-0000000000b1', n.code || '-T' || n.num, tt.id, s.id, 'Saisir les entites', '00000000-0000-7000-8000-0000000000a3'
FROM n, planif.type_ticket tt JOIN planif.statut_workflow s ON s.workflow_id = tt.workflow_id AND s.est_initial
WHERE tt.code='STORY'
RETURNING numero;

-- Temps
INSERT INTO temps.feuille_temps (id, agent_id, semaine_debut) VALUES ('00000000-0000-7000-8000-0000000000e1','00000000-0000-7000-8000-0000000000a4','2026-10-12');
\echo '--- T8 attendu ERREUR : semaine ne commencant pas un lundi'
INSERT INTO temps.feuille_temps (agent_id, semaine_debut) VALUES ('00000000-0000-7000-8000-0000000000a4','2026-10-14');
\echo '--- T9 attendu ERREUR : ticket sans tache'
INSERT INTO temps.saisie_temps (feuille_id, agent_id, date_saisie, duree_h, categorie_id, ticket_id)
SELECT '00000000-0000-7000-8000-0000000000e1','00000000-0000-7000-8000-0000000000a4','2026-10-12',2,c.id,t.id FROM temps.categorie_activite c, planif.ticket t WHERE c.code='DEVELOPPEMENT';
INSERT INTO temps.saisie_temps (feuille_id, agent_id, date_saisie, duree_h, categorie_id, projet_id, tache_id, ticket_id)
SELECT '00000000-0000-7000-8000-0000000000e1','00000000-0000-7000-8000-0000000000a4','2026-10-12',2,c.id,t.projet_id,t.tache_id,t.id FROM temps.categorie_activite c, planif.ticket t WHERE c.code='DEVELOPPEMENT';
INSERT INTO temps.saisie_temps (feuille_id, agent_id, date_saisie, duree_h, categorie_id)
SELECT '00000000-0000-7000-8000-0000000000e1','00000000-0000-7000-8000-0000000000a4','2026-10-13',1.5,c.id FROM temps.categorie_activite c WHERE c.code='FORMATION';
\echo '--- T10 jours-homme consommes par division (attendu Division Dev 0.25 projet ; hors projet 0.19)'
SELECT e.libelle, round(sum(s.duree_h) FILTER (WHERE s.projet_id IS NOT NULL)/8.0,2) jh_projet,
       round(sum(s.duree_h) FILTER (WHERE s.projet_id IS NULL)/8.0,2) jh_hors_projet
FROM temps.saisie_temps s JOIN org.agent a ON a.id=s.agent_id
JOIN org.entite_organisationnelle sv ON sv.id=a.entite_id
JOIN org.entite_organisationnelle e ON e.niveau='DIVISION' AND sv.chemin <@ e.chemin
GROUP BY e.libelle;

-- Journal d'audit
INSERT INTO commun.historique (type_cible, cible_id, action, empreinte) VALUES ('PROJET','00000000-0000-7000-8000-0000000000b1','CREATION', repeat('a',64));
\echo '--- T11 attendu ERREUR : modification du journal interdite'
UPDATE commun.historique SET action='SUPPRESSION';
\echo '--- T12 attendu ERREUR : suppression du journal interdite'
DELETE FROM commun.historique;

-- Metamodele
INSERT INTO modelisation.modele_domaine (id, projet_id, nom, namespace_racine) VALUES ('00000000-0000-7000-8000-0000000000f1','00000000-0000-7000-8000-0000000000b1','Portail','PC');
INSERT INTO modelisation.module (id, modele_id, code, nom, schema_bd, namespace) VALUES ('00000000-0000-7000-8000-0000000000f2','00000000-0000-7000-8000-0000000000f1','Demandes','Demandes','demande','Demandes');
INSERT INTO modelisation.entite (id, module_id, nom, nom_technique, nom_pluriel) VALUES ('00000000-0000-7000-8000-0000000000f3','00000000-0000-7000-8000-0000000000f2','Demande','demande','Demandes');
\echo '--- T13 attendu ERREUR : attribut rattache a la fois a une entite et une association'
INSERT INTO modelisation.association (id, modele_id, nom, nom_technique) VALUES ('00000000-0000-7000-8000-0000000000f4','00000000-0000-7000-8000-0000000000f1','concerne','concerne');
INSERT INTO modelisation.attribut (entite_id, association_id, nom, nom_technique, type_logique) VALUES ('00000000-0000-7000-8000-0000000000f3','00000000-0000-7000-8000-0000000000f4','X','x','TEXTE');
\echo '--- T14 attendu ERREUR : type ENUM sans enumeration'
INSERT INTO modelisation.attribut (entite_id, nom, nom_technique, type_logique) VALUES ('00000000-0000-7000-8000-0000000000f3','Statut','statut','ENUM');
\echo '--- T15 attendu ERREUR : nom technique invalide'
INSERT INTO modelisation.attribut (entite_id, nom, nom_technique, type_logique) VALUES ('00000000-0000-7000-8000-0000000000f3','Nom','NomCitoyen','TEXTE');
\echo '--- T16 attendu OK : attribut valide'
INSERT INTO modelisation.attribut (entite_id, nom, nom_technique, type_logique, longueur, est_obligatoire) VALUES ('00000000-0000-7000-8000-0000000000f3','Objet','objet','TEXTE',200,true) RETURNING nom_technique;
\echo '--- T17 uuidv7 par defaut (version 7 attendue)'
SELECT uuid_extract_version(id) FROM modelisation.attribut LIMIT 1;
\echo '--- T18 xmin disponible pour la concurrence optimiste'
SELECT xmin IS NOT NULL AS xmin_ok FROM projet.projet LIMIT 1;

-- Cadrage, exigences (P14-T01)
\echo '--- T19 attendu OK : idee, session, post-it, vote et exigence'
INSERT INTO cadrage.idee (id, projet_id, numero, titre) VALUES ('00000000-0000-7000-8000-000000000101','00000000-0000-7000-8000-0000000000b1',1,'Portail citoyen');
INSERT INTO cadrage.session_atelier (id, projet_id, titre, type_atelier) VALUES ('00000000-0000-7000-8000-000000000102','00000000-0000-7000-8000-0000000000b1','Atelier SWOT','SWOT');
INSERT INTO cadrage.post_it (id, session_id, libelle, groupe) VALUES ('00000000-0000-7000-8000-000000000103','00000000-0000-7000-8000-000000000102','Delais trop longs','FAIBLESSES');
INSERT INTO cadrage.vote (agent_id, post_it_id) VALUES ('00000000-0000-7000-8000-0000000000a3','00000000-0000-7000-8000-000000000103');
INSERT INTO exigences.exigence (id, projet_id, numero, type_exigence, titre, post_it_id) VALUES ('00000000-0000-7000-8000-000000000104','00000000-0000-7000-8000-0000000000b1',1,'FONCTIONNELLE','Suivre une demande','00000000-0000-7000-8000-000000000103') RETURNING numero;
\echo '--- T20 attendu ERREUR : deuxieme vote du meme agent sur le meme post-it'
INSERT INTO cadrage.vote (agent_id, post_it_id) VALUES ('00000000-0000-7000-8000-0000000000a3','00000000-0000-7000-8000-000000000103');
\echo '--- T21 attendu ERREUR : vote sur un post-it et une idee a la fois'
INSERT INTO cadrage.vote (agent_id, post_it_id, idee_id) VALUES ('00000000-0000-7000-8000-0000000000a4','00000000-0000-7000-8000-000000000103','00000000-0000-7000-8000-000000000101');
\echo '--- T22 attendu ERREUR : lien de tracabilite sans cible'
INSERT INTO exigences.lien_tracabilite (exigence_id) VALUES ('00000000-0000-7000-8000-000000000104');
\echo '--- T23 attendu ERREUR : demande de changement rejetee sans motif'
INSERT INTO exigences.demande_changement (projet_id, numero, titre, description, demandeur_id, statut) VALUES ('00000000-0000-7000-8000-0000000000b1',1,'Ajout export','Exporter en PDF','00000000-0000-7000-8000-0000000000a3','REJETEE');

-- Qualite, securite (P15-T01)
\echo '--- T24 attendu OK : plan, cas, campagne, execution, vulnerabilite, checklist et menace'
INSERT INTO qualite.plan_test (id, projet_id, numero, titre) VALUES ('00000000-0000-7000-8000-000000000201','00000000-0000-7000-8000-0000000000b1',1,'Recette V1');
INSERT INTO qualite.cas_test (id, plan_test_id, projet_id, numero, titre, exigence_id) VALUES ('00000000-0000-7000-8000-000000000202','00000000-0000-7000-8000-000000000201','00000000-0000-7000-8000-0000000000b1',1,'Suivre une demande','00000000-0000-7000-8000-000000000104');
INSERT INTO qualite.campagne_test (id, projet_id, plan_test_id, numero, titre, version) VALUES ('00000000-0000-7000-8000-000000000203','00000000-0000-7000-8000-0000000000b1','00000000-0000-7000-8000-000000000201',1,'VABF V1','1.0.0');
INSERT INTO qualite.execution_test (campagne_id, cas_test_id, statut, execute_le) VALUES ('00000000-0000-7000-8000-000000000203','00000000-0000-7000-8000-000000000202','PASSE',now());
INSERT INTO securite.vulnerabilite (ticket_id, projet_id, cvss_score, criticite, cwe, cve) SELECT id, projet_id, 9.8, 'CRITIQUE', 'CWE-89', 'CVE-2026-12345' FROM planif.ticket LIMIT 1;
INSERT INTO securite.checklist_securite (id, projet_id, referentiel, titre) VALUES ('00000000-0000-7000-8000-000000000204','00000000-0000-7000-8000-0000000000b1','OWASP_TOP10','OWASP Top 10 - Conception');
INSERT INTO securite.point_controle (checklist_id, code, libelle) VALUES ('00000000-0000-7000-8000-000000000204','A01:2021','Controle d''acces defaillant');
INSERT INTO securite.menace (projet_id, numero, titre, categorie_stride, probabilite, impact) VALUES ('00000000-0000-7000-8000-0000000000b1',1,'Usurpation de session','USURPATION',3,4) RETURNING numero;
\echo '--- T25 attendu ERREUR : execution en echec sans date d execution'
INSERT INTO qualite.execution_test (campagne_id, cas_test_id, statut) VALUES ('00000000-0000-7000-8000-000000000203','00000000-0000-7000-8000-000000000202','ECHEC');
\echo '--- T26 attendu ERREUR : identifiant CVE mal forme'
UPDATE securite.vulnerabilite SET cve = 'CVE-26-1';
\echo '--- T27 attendu ERREUR : deuxieme detail de vulnerabilite pour le meme ticket'
INSERT INTO securite.vulnerabilite (ticket_id, projet_id) SELECT id, projet_id FROM planif.ticket LIMIT 1;
\echo '--- T28 attendu ERREUR : cas de test automatise sans nom automatise'
INSERT INTO qualite.cas_test (plan_test_id, projet_id, numero, titre, type_cas) VALUES ('00000000-0000-7000-8000-000000000201','00000000-0000-7000-8000-0000000000b1',2,'Import JUnit','AUTOMATISE');
\echo '--- T29 attendu ERREUR : campagne validee sans date de validation'
UPDATE qualite.campagne_test SET statut = 'VALIDEE';

-- Wiki (P16-T01)
\echo '--- T30 attendu OK : page de wiki, sous-page et version'
INSERT INTO wiki.page_wiki (id, projet_id, titre, contenu) VALUES ('00000000-0000-7000-8000-000000000301','00000000-0000-7000-8000-0000000000b1','Accueil','# Accueil');
INSERT INTO wiki.page_wiki (id, projet_id, parent_id, titre) VALUES ('00000000-0000-7000-8000-000000000302','00000000-0000-7000-8000-0000000000b1','00000000-0000-7000-8000-000000000301','Procedures');
INSERT INTO wiki.version_page_wiki (page_id, numero, titre, contenu) VALUES ('00000000-0000-7000-8000-000000000301',1,'Accueil','# Accueil');
\echo '--- T31 attendu ERREUR : deux versions de meme numero pour une page'
INSERT INTO wiki.version_page_wiki (page_id, numero, titre, contenu) VALUES ('00000000-0000-7000-8000-000000000301',1,'Accueil','bis');
\echo '--- T32 attendu ERREUR : suppression physique d une page qui a une sous-page'
DELETE FROM wiki.page_wiki WHERE id = '00000000-0000-7000-8000-000000000301';


-- Mode Scrum (P16-T03)
\echo '--- T33 attendu OK : sprint, membre et retrospective'
INSERT INTO planif.sprint (id, projet_id, phase_id, numero, nom, date_debut, date_fin) VALUES ('00000000-0000-7000-8000-000000000401','00000000-0000-7000-8000-0000000000b1','00000000-0000-7000-8000-0000000000c1',1,'Sprint 1','2026-03-02','2026-03-13');
INSERT INTO planif.sprint_membre (sprint_id, agent_id, disponibilite_jh) SELECT '00000000-0000-7000-8000-000000000401', id, 8.5 FROM org.agent LIMIT 1;
INSERT INTO planif.point_retrospective (sprint_id, type_point, texte) VALUES ('00000000-0000-7000-8000-000000000401','BIEN','Daily efficaces');
\echo '--- T34 attendu ERREUR : sprint qui finit avant de commencer'
INSERT INTO planif.sprint (projet_id, phase_id, numero, nom, date_debut, date_fin) VALUES ('00000000-0000-7000-8000-0000000000b1','00000000-0000-7000-8000-0000000000c1',2,'Sprint 2','2026-03-16','2026-03-13');
\echo '--- T35 attendu ERREUR : sprint termine sans points figes'
UPDATE planif.sprint SET statut = 'TERMINE';

-- Moteur d'automatisation (P16-T04)
\echo '--- T36 attendu OK : regle ticket bloque depuis plus de 3 jours, action et journal'
INSERT INTO planif.regle_automatisation (id, projet_id, nom, declencheur, si_bloquant, si_jours_inactif) VALUES ('00000000-0000-7000-8000-000000000501','00000000-0000-7000-8000-0000000000b1','Escalade bloque','TICKET_INACTIF',true,3);
INSERT INTO planif.action_automatisation (regle_id, ordre, type_action, destinataire) VALUES ('00000000-0000-7000-8000-000000000501',1,'NOTIFIER','CHEF_PROJET');
INSERT INTO planif.execution_automatisation (regle_id, projet_id, ticket_id, date_execution, profondeur, resultat) SELECT '00000000-0000-7000-8000-000000000501', projet_id, id, now(), 0, 'SUCCES' FROM planif.ticket LIMIT 1;
\echo '--- T37 attendu ERREUR : regle TICKET_INACTIF sans duree d inactivite'
INSERT INTO planif.regle_automatisation (projet_id, nom, declencheur) VALUES ('00000000-0000-7000-8000-0000000000b1','Sans duree','TICKET_INACTIF');
\echo '--- T38 attendu ERREUR : action ASSIGNER sans agent'
INSERT INTO planif.action_automatisation (regle_id, ordre, type_action) VALUES ('00000000-0000-7000-8000-000000000501',2,'ASSIGNER');

-- API publique (P16-T05)
\echo '--- T39 attendu OK : jeton d acces personnel (empreinte) et webhook sortant d un projet'
INSERT INTO commun.jeton_acces (agent_id, nom, prefixe, empreinte, portee, expire_le) VALUES ('00000000-0000-7000-8000-0000000000a1','Integration','gpt_AbCdEfGh',repeat('a',64),'LECTURE',now() + interval '30 days');
INSERT INTO commun.webhook_sortant (projet_id, nom, url, secret, evenements) VALUES ('00000000-0000-7000-8000-0000000000b1','Chat','https://hooks.exemple.ma/gp','whsec_x',ARRAY['TICKET_CREE','PHASE_VALIDEE']);
\echo '--- T40 attendu ERREUR : deux jetons de meme empreinte'
INSERT INTO commun.jeton_acces (agent_id, nom, prefixe, empreinte, portee, expire_le) VALUES ('00000000-0000-7000-8000-0000000000a1','Doublon','gpt_AbCdEfGh',repeat('a',64),'ECRITURE',now() + interval '1 day');
\echo '--- T41 attendu ERREUR : webhook sur un evenement inconnu'
INSERT INTO commun.webhook_sortant (projet_id, nom, url, secret, evenements) VALUES ('00000000-0000-7000-8000-0000000000b1','Inconnu','https://hooks.exemple.ma/x','whsec_y',ARRAY['TICKET_SUPPRIME']);

-- Vues enregistrées (P17-T02)
\echo '--- T42 attendu OK : vue personnelle puis vue partagee avec une entite'
INSERT INTO commun.vue_enregistree (agent_id, nom, cible, requete) VALUES ('00000000-0000-7000-8000-0000000000a1','Mes critiques','TICKET','priorite >= HAUTE');
INSERT INTO commun.vue_enregistree (agent_id, nom, cible, requete, partage_entite_id) SELECT '00000000-0000-7000-8000-0000000000a1','Projets en cours','PROJET','statut = EN_COURS', id FROM org.entite_organisationnelle LIMIT 1;
\echo '--- T43 attendu ERREUR : cible de vue inconnue'
INSERT INTO commun.vue_enregistree (agent_id, nom, cible, requete) VALUES ('00000000-0000-7000-8000-0000000000a1','Cible inconnue','AGENT','x = 1');
\echo '--- T44 attendu ERREUR : deux vues de meme nom pour un agent et une cible'
INSERT INTO commun.vue_enregistree (agent_id, nom, cible, requete) VALUES ('00000000-0000-7000-8000-0000000000a1','Mes critiques','TICKET','priorite = BASSE');

