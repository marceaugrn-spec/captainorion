# Le Motel d'Adam

Jeu de simulation hôtelière en 3D, au tactile. Adam reprend un vieux motel perdu dans la neige et en fait un palace : chauffage au bois, déneigement, motoneige, pêche sur glace et aurores boréales.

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
| `js/data.js`, `js/layout.js` | Équilibrage et plan du motel, sans logique |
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
node tests/offline.mjs      # installation, jeu sans réseau et mise à jour (lance son propre serveur)
```

## Appli sur l'écran d'accueil

Hébergé en HTTPS (GitHub Pages, par exemple), le jeu s'installe depuis Safari : Partager, puis Sur l'écran d'accueil. Il marche ensuite sans réseau.

Après chaque modification, relancer `node tools/hors-ligne.mjs` : il réécrit `sw.js` avec la liste des fichiers et leur version. `node tools/icones.mjs` redessine les icônes à partir du modèle 3D d'Adam.

La première version du jeu, dans un riad au bord des dunes, est gardée dans la branche `version-maghreb`.

Licences : Three.js (MIT), polices Oleo Script et Readex Pro (OFL), voir `vendor/` et `css/fonts/`.
