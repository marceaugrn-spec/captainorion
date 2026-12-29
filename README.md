# Dar Adam

Jeu de simulation hôtelière en 3D, au tactile. Adam reprend un vieux riad au bord des dunes et en fait un palace.

Version web : Three.js, sans étape de compilation. Modèles, textures, sons et musique sont générés par le code.

## Lancer

Les modules JavaScript ont besoin d'un serveur, un double-clic sur `index.html` ne suffit pas.

```sh
node tests/serve.mjs 8123   # puis ouvrir http://localhost:8123
```

## Commandes

- Tactile : joystick à gauche, regard à droite, actions en bas à droite.
- Clavier : ZQSD ou flèches, Maj pour courir, E, F et G pour les actions, T pour le téléphone, V pour la vue, Échap pour la pause.

## Organisation

| Dossier | Rôle |
| --- | --- |
| `js/data.js`, `js/layout.js` | Équilibrage et plan du riad, sans logique |
| `js/sim/` | Simulation pure (clients, employés, économie, météo), sans affichage |
| `js/view/` | Rendu 3D, qui lit l'état de la simulation |
| `js/play/` | Personnage, conduite, interactions, décoration, activités |
| `js/ui/`, `css/` | Affichage, téléphone, menus |
| `js/save.js`, `js/audio.js`, `js/main.js` | Sauvegarde, son, boucle et qualité adaptative |

## Tests

Le serveur doit tourner sur le port 8123 pour les tests dans le navigateur (Playwright).

```sh
node tests/sim.mjs 60 1     # 60 jours de jeu simulés
node tests/e2e.mjs          # parcours complets : accueil, ménage, stock, conduite, restaurant, sauvegarde…
node tests/touch.mjs        # vrais gestes tactiles, taille iPhone 16
node tests/cloud.mjs        # sauvegarde en ligne, avec une fausse base
```

Licences : Three.js (MIT), polices Rakkas et Readex Pro (OFL), voir `vendor/` et `css/fonts/`.
