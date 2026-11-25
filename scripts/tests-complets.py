#!/usr/bin/env python3
"""Suite de tests COMPLÈTE de la solution, exécutée hors de toute session Claude.

Pourquoi : la suite complète dure plus d'une heure. La rejouer par tâche, dans un sous-agent qui attend, consomme la
limite d'usage et fait boucler le hook Stop. Ici : un seul lancement par phase, aucun jeton consommé pendant l'attente.

  python scripts/tests-complets.py                       lance backend puis front (à lancer en arrière-plan)
  python scripts/tests-complets.py --etat                état et progression, sans rien lancer
  python scripts/tests-complets.py --force               relance même si une suite semble en cours ou interrompue
  python scripts/tests-complets.py --exclure Dogfooding  filtre FullyQualifiedName!~<motif> (répétable)
  python scripts/tests-complets.py --avec-e2e            inclut les projets de tests E2E (navigateur)

Résultat : .claude/tests-complets.json (lu par le hook Stop et par `backlog.py valider-auto`) ; journaux complets par
projet dans .claude/resultats-tests/<horodatage>/. Un test bloqué plus de 10 min est tué (--blame-hang-timeout) et son
nom est consigné. Code de sortie : 0 = tout passe, 1 = échec, 2 = refus de lancer.
"""
from __future__ import annotations

import argparse
import json
import os
import re
import subprocess
import sys
import time
import xml.etree.ElementTree as ET
from datetime import datetime
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import backlog as bl  # noqa: E402

RESULTATS = bl.RACINE / ".claude" / "resultats-tests"
NS = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
RE_RESULTAT = re.compile(r"^\s+(Passed|Failed|Skipped) ", re.MULTILINE)  # logger console, verbosité « normal »


def projets_de_test(avec_e2e: bool) -> list[Path]:
    return sorted(p for p in (bl.RACINE / "tests").glob("*/*.csproj") if avec_e2e or "E2E" not in p.name)


def ecrire_etat(etat: dict) -> None:
    bl.SUITE_ETAT.parent.mkdir(parents=True, exist_ok=True)
    tmp = bl.SUITE_ETAT.with_suffix(".tmp")
    tmp.write_text(json.dumps(etat, ensure_ascii=False, indent=2), encoding="utf-8")
    os.replace(tmp, bl.SUITE_ETAT)  # remplacement atomique : le hook Stop ne lit jamais un fichier à moitié écrit


def lire_trx(dossier: Path) -> tuple[int, int, int, int, list[str]]:
    total = reussis = echecs = ignores = 0
    noms: list[str] = []
    for f in dossier.glob("*.trx"):
        racine = ET.parse(f).getroot()
        c = racine.find(".//t:ResultSummary/t:Counters", NS)
        if c is None:
            continue
        total += int(c.get("total", 0))
        reussis += int(c.get("passed", 0))
        echecs += int(c.get("failed", 0))
        ignores += int(c.get("notExecuted", 0))
        noms += [r.get("testName") for r in racine.findall(".//t:UnitTestResult", NS)
                 if r.get("outcome") not in ("Passed", "NotExecuted")]
    return total, reussis, echecs, ignores, noms


def tests_non_termines(dossier: Path) -> list[str]:
    """Tests démarrés mais jamais terminés (blocage ou plantage), d'après les séquences du collecteur --blame."""
    noms: list[str] = []
    for f in dossier.glob("**/Sequence_*.xml"):
        noms += [t.get("Name") for t in ET.parse(f).getroot().findall(".//Test") if t.get("Completed") == "False"]
    return list(dict.fromkeys(noms))  # dédoublonné : un même test figure dans plusieurs séquences


def progression(etat: dict) -> int:
    n = 0
    for log in (bl.RACINE / etat["resultats"]).glob("*.log"):
        n += len(RE_RESULTAT.findall(log.read_text(encoding="utf-8", errors="replace")))
    return n


def afficher_etat() -> int:
    e = bl.etat_suite()
    if not e:
        print("Aucune suite complète n'a été lancée.")
        return 0
    print(f"Phase {e['phase']} : {e['statut']} (début {e['debut']})")
    if e["statut"] == "EN_COURS":
        minutes = (datetime.now() - datetime.fromisoformat(e["debut"])).total_seconds() / 60
        attendu = f" sur ≈{e['total_attendu']}" if e.get("total_attendu") else ""
        print(f"  {progression(e)} tests terminés{attendu}, depuis {minutes:.0f} min")
    elif e["statut"] == "INTERROMPUE":
        print("  Le processus ne tourne plus (session ou terminal fermé) : relancer avec --force.")
    else:
        print(f"  {e.get('reussis')}/{e.get('total')} réussis, {e.get('echecs')} échec(s), {e.get('ignores')} ignoré(s), "
              f"{e.get('duree_min')} min")
        for nom in (e.get("echecs_noms") or [])[:10]:
            print("  ✗", nom)
        for nom in (e.get("non_termines") or [])[:10]:
            print("  ⏳ non terminé :", nom)
    return 0


def main() -> int:
    for flux in (sys.stdout, sys.stderr):
        flux.reconfigure(encoding="utf-8")
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--etat", action="store_true")
    ap.add_argument("--force", action="store_true")
    ap.add_argument("--exclure", action="append", default=[], metavar="MOTIF")
    ap.add_argument("--avec-e2e", action="store_true")
    ap.add_argument("--phase")
    args = ap.parse_args()
    if args.etat:
        return afficher_etat()

    precedent = bl.etat_suite()
    if not args.force:
        if bl.suites_en_cours():
            print(f"REFUS : une suite de tests tourne déjà (testhost {bl.suites_en_cours()}). Attends sa fin ou utilise --force.")
            return 2
        if precedent and precedent["statut"] == "EN_COURS":
            print("REFUS : une suite complète est déjà en cours (--etat pour la progression, --force pour relancer).")
            return 2

    actif = bl.phase_active(bl.charger_backlog(bl.lire(bl.BACKLOG)))
    phase = args.phase or (actif.id if actif else "HORS_PHASE")
    projets = projets_de_test(args.avec_e2e)
    if not projets:
        print("REFUS : aucun projet de tests trouvé dans tests/.")
        return 2

    dossier = RESULTATS / datetime.now().strftime("%Y%m%d-%H%M%S")
    dossier.mkdir(parents=True)
    etat = {"phase": phase, "statut": "EN_COURS", "debut": datetime.now().isoformat(timespec="seconds"), "fin": None,
            "pid": os.getpid(), "resultats": str(dossier.relative_to(bl.RACINE)), "exclusions": args.exclure,
            "total_attendu": precedent.get("total") if precedent and precedent.get("total") else None}
    ecrire_etat(etat)
    print(f"Suite complète {phase} lancée : {', '.join(p.stem for p in projets)} -> {etat['resultats']}", flush=True)
    debut = time.time()
    codes: list[int] = []
    try:
        for csproj in projets:
            cmd = ["dotnet", "test", str(csproj), "--nologo", "--blame-hang-timeout", "10m",
                   "--logger", "trx", "--logger", "console;verbosity=normal", "--results-directory", str(dossier)]
            if args.exclure:
                cmd += ["--filter", "&".join(f"FullyQualifiedName!~{m}" for m in args.exclure)]
            with (dossier / f"{csproj.stem}.log").open("w", encoding="utf-8") as journal:
                codes.append(subprocess.run(cmd, cwd=bl.RACINE, stdout=journal, stderr=subprocess.STDOUT).returncode)
    except KeyboardInterrupt:
        etat.update(statut="INTERROMPUE", fin=datetime.now().isoformat(timespec="seconds"))
        ecrire_etat(etat)
        print("Interrompue.")
        return 1

    total, reussis, echecs, ignores, noms = lire_trx(dossier)
    non_termines = tests_non_termines(dossier)
    succes = all(c == 0 for c in codes) and total > 0 and echecs == 0 and not non_termines
    duree = round((time.time() - debut) / 60, 1)
    etat.update(statut="SUCCES" if succes else "ECHEC", fin=datetime.now().isoformat(timespec="seconds"), duree_min=duree,
                total=total, reussis=reussis, echecs=echecs, ignores=ignores, codes=codes,
                echecs_noms=noms[:30], non_termines=non_termines[:30])
    ecrire_etat(etat)
    resume = f"{reussis}/{total} réussis, {echecs} échec(s), {ignores} ignoré(s), {duree} min"
    bl.journaliser(f"Suite complète {phase} : {etat['statut']} — {resume}")
    print(f"SUITE COMPLÈTE {phase} : {etat['statut']} — {resume}")
    for nom in noms[:10]:
        print("  ✗", nom)
    for nom in non_termines[:10]:
        print("  ⏳ non terminé :", nom)
    return 0 if succes else 1


if __name__ == "__main__":
    sys.exit(main())
