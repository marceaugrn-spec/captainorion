#!/bin/bash
# Lance le joueur automatique : joueur.sh <jeu> <dossier des images> <journal> <durée maximale> <délai pour démarrer>
# S'il se bloque, demande au jeu où il en est (SIGQUIT : Mono écrit la pile de chaque tâche) avant de l'arrêter.
export LIBGL_ALWAYS_SOFTWARE=1; t0=$SECONDS
"$1" -screen-width 1704 -screen-height 786 -screen-fullscreen 0 -force-glcore -logFile - -essai "$2" > "$3" 2>&1 & p=$!
while kill -0 $p 2>/dev/null; do
  sleep 2; t=$((SECONDS - t0)); if [ $t -gt $4 ] || { [ $t -gt $5 ] && [ -z "$(ls "$2" 2>/dev/null)" ]; }; then echo "bloqué après $t s"; kill -QUIT $p; sleep 8; kill -9 $p; wait $p 2>/dev/null; exit 124; fi
done
wait $p
