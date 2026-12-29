# Dar Adam

Simulation 3D de riad au Maghreb, pensée pour iPhone 16 et jouable dans Safari.
Adam gère un vieux riad aux portes du désert et en fait un palace.

- `js/sim/` : simulation (clients, employés, économie, météo), sans affichage, testable seule
- `js/view/` : rendu 3D (Three.js, fourni dans `vendor/`)
- `js/play/` : commandes, joueur, véhicules, construction
- `js/ui/` : interface
- `tests/` : `node tests/sim.mjs 40 1` simule 40 jours ; `node tests/serve.mjs` lance le jeu sur http://localhost:8123
