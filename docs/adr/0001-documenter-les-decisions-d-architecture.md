# ADR 0001 — Documenter les décisions d'architecture

- **Statut :** Accepté
- **Date :** 2026-12-07

## Contexte

La solution suit la Clean Architecture : les layers (Domain, Application, Persistence, Infrastructure, Api, App) sont fixés.
À l'intérieur de chaque layer, en revanche, aucune convention n'était écrite : chacun rangeait les types « au feeling ».
Résultat : des types placés dans le mauvais layer (configuration, DTO d'API et helpers réseau dans le Domain), des styles différents d'un cas d'usage à l'autre, et aucune trace des raisons derrière ces choix.

Une revue complète, layer par layer, est en cours. Elle va produire de nombreux changements de structure.

## Décision

Chaque décision d'architecture issue de la revue est consignée dans un ADR (Architecture Decision Record), dans `docs/adr/`.

- Un fichier par décision, numéroté : `NNNN-titre-court.md`.
- Structure : **Contexte** (le problème), **Décision** (ce qu'on fait), **Conséquences** (ce que ça implique, y compris les inconvénients), et les **alternatives écartées** quand il y en a.
- Statuts possibles : `Proposé`, `Accepté`, `Remplacé par NNNN`. Un ADR accepté n'est jamais réécrit : s'il change, un nouvel ADR le remplace.
- Le code d'origine est conservé sur la branche `old`, pour pouvoir comparer avant et après.

## Conséquences

- Toute personne qui découvre le repo peut comprendre **pourquoi** le code est organisé ainsi, pas seulement comment.
- Une modification de structure sans ADR correspondant doit être questionnée en revue de code.
- Écrire un ADR prend un peu de temps à chaque décision structurante.
