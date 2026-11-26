#!/usr/bin/env python3
"""Où part le temps de la suite de tests ? Analyse un rapport .trx.

  python scripts/analyser-trx.py                      le plus récent de .claude/resultats-tests/
  python scripts/analyser-trx.py rapport.trx --top 20

Affiche le temps par classe de tests, la part des tests d'intégration (API + base de données) et des tests unitaires,
et la part des classes les plus lourdes. Sert à mesurer avant / après toute optimisation de la suite.
"""
from __future__ import annotations

import argparse
import statistics
import sys
import xml.etree.ElementTree as ET
from collections import defaultdict
from pathlib import Path

NS = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
RACINE = Path(__file__).resolve().parent.parent


def secondes(duree: str) -> float:
    h, m, s = duree.split(":")
    return int(h) * 3600 + int(m) * 60 + float(s)


def dernier_rapport() -> Path:
    rapports = sorted((RACINE / ".claude" / "resultats-tests").glob("**/*.trx"), key=lambda p: p.stat().st_mtime)
    if not rapports:
        sys.exit("Aucun rapport .trx trouvé : lance d'abord `python scripts/tests-complets.py`.")
    return rapports[-1]


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("rapport", nargs="?", type=Path)
    ap.add_argument("--top", type=int, default=15)
    args = ap.parse_args()
    chemin = args.rapport or dernier_rapport()

    racine = ET.parse(chemin).getroot()
    nom_complet: dict[str, str] = {}
    for u in racine.findall(".//t:UnitTest", NS):
        m = u.find("t:TestMethod", NS)
        nom_complet[u.get("id")] = m.get("className").split(",")[0] if m is not None else "?"

    par_classe: dict[str, list[float]] = defaultdict(list)
    integration: list[float] = []
    unitaires: list[float] = []
    for r in racine.findall(".//t:UnitTestResult", NS):
        if not r.get("duration"):
            continue
        nom = nom_complet.get(r.get("testId"), "?")
        d = secondes(r.get("duration"))
        par_classe[nom.split(".")[-1]].append(d)
        (integration if ".Integration." in nom else unitaires).append(d)

    tout = integration + unitaires
    total = sum(tout)
    if not tout:
        sys.exit(f"{chemin} ne contient aucun résultat.")
    t = racine.find("t:Times", NS)
    print(f"{chemin.name} : {len(tout)} tests, {total / 60:.1f} min cumulées"
          + (f", exécution du {t.get('start')[11:19]} au {t.get('finish')[11:19]}" if t is not None else ""))

    print(f"\n{'classe':44s} {'tests':>5s} {'total':>8s} {'part':>6s} {'moy.':>7s} {'max':>7s}")
    classes = sorted(par_classe.items(), key=lambda x: -sum(x[1]))
    for classe, d in classes[:args.top]:
        print(f"{classe[:44]:44s} {len(d):5d} {sum(d) / 60:6.1f} m {100 * sum(d) / total:5.1f}% {sum(d) / len(d):6.2f}s {max(d):6.1f}s")

    print("\nRépartition :")
    for libelle, groupe in (("intégration (API + base)", integration), ("unitaires et autres", unitaires)):
        if groupe:
            print(f"  {libelle:26s} {len(groupe):5d} tests  {sum(groupe) / 60:6.1f} min ({100 * sum(groupe) / total:3.0f} %)  "
                  f"médiane {statistics.median(groupe):7.3f} s")
    lourdes = classes[:3]
    print(f"  3 classes les plus lourdes : {sum(len(d) for _, d in lourdes)} tests, {sum(sum(d) for _, d in lourdes) / 60:.1f} min "
          f"({100 * sum(sum(d) for _, d in lourdes) / total:.0f} %) : {', '.join(c for c, _ in lourdes)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
