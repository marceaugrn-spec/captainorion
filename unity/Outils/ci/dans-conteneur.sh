#!/bin/bash
# Exécuté DANS l'image Unity : active le compte gratuit, prépare le projet, fait les images et l'export iPhone, puis rend la licence.
# Les identifiants arrivent par l'environnement (secrets GitHub) et ne sont jamais affichés.
set -uo pipefail
D=/opt/unity/Editor/Data; CLIENT="$D/Resources/Licensing/Client/Unity.Licensing.Client"; P=/projet/unity; S=/projet/sortie; mkdir -p "$S"
export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
rendre() { "$CLIENT" --deactivate-all --username "$UNITY_USERNAME" --password "$UNITY_PASSWORD" >/dev/null 2>&1; }
masquer() { python3 -c "
import os,re,sys,urllib.parse as u
t=sys.stdin.buffer.read().decode('utf-8','replace')
for k in ('UNITY_USERNAME','UNITY_PASSWORD'):
    v=os.environ.get(k,'')
    if len(v)>3:
        for w in {v,u.quote(v),u.quote(v,safe=''),u.quote_plus(v)}: t=t.replace(w,'***')
t=re.sub(r'[\w.+-]+(@|%40)[\w-]+(\.[\w-]+)+','***',t)
sys.stdout.write(t)" 2>/dev/null || sed "s/[^ ]*@[^ ]*/***/g"; }
"$CLIENT" --activate-all --include-personal --username "$UNITY_USERNAME" --password "$UNITY_PASSWORD" > /tmp/lic.txt 2>&1; code=$?
[ $code -ne 0 ] && { masquer < /tmp/lic.txt | tail -15; }   # rien sur le compte quand tout va bien : les journaux du dépôt sont publics
if [ $code -ne 0 ]; then echo "LICENCE : Unity a refusé l'activation (code $code)." | tee "$S/bilan.txt"; exit 3; fi
trap rendre EXIT
unity() { # nom, méthode, délai, arguments…
  local nom=$1 methode=$2 delai=$3; shift 3
  echo "== $nom"; timeout "$delai" xvfb-run -a -s "-screen 0 1920x1080x24" /opt/unity/Editor/Unity -batchmode -projectPath "$P" -buildTarget "${CIBLE:-iOS}" -executeMethod "$methode" -logFile - "$@" 2>&1 | masquer > "$S/$nom.log"; local c=${PIPESTATUS[0]}
  grep -aE "error CS|Shader error|MOTEL|Exception|Fatal|No valid Unity|licen[sc]e.*(fail|error)" "$S/$nom.log" | sort -u | head -80; echo "$nom : code $c" | tee -a "$S/bilan.txt"; return $c; }
veut() { case " ${CIBLES:-essai ios} " in *" $1 "*) return 0;; esac; return 1; }   # ce qu'il faut fabriquer : essai, ios, web
veut web && export CIBLE=WebGL
unity preparer Motel.Editeur.Usine.ToutPreparer 2700 -quit || exit 4
if veut web; then unity web Motel.Editeur.Usine.ConstruireWeb 4500 -quit || { chmod -R a+rwX "$S"; exit 6; }; du -sh "$S"/web/Build/*; chmod -R a+rwX "$S"; exit 0; fi
# Version d'essai pour Linux : un joueur automatique la parcourt au doigt, vérifie chaque système et prend des photos.
if veut essai && CIBLE=Linux64 unity essai Motel.Editeur.Usine.ConstruireEssai 2700 -quit; then
  dpkg -s libgl1-mesa-dri >/dev/null 2>&1 || { apt-get update -qq && apt-get install -y -qq libgl1-mesa-dri libglx-mesa0 >/dev/null; }
  mkdir -p "$S/captures"; echo "== joueur automatique"
  tar -C "$S" -cf - essai | gzip -6 | split -b 90m - "$S/essai.tgz."   # gardé pour chercher les bugs sans refaire tout le travail
  xvfb-run -a -s "-screen 0 1704x786x24 +extension GLX" bash /projet/unity/Outils/ci/joueur.sh "$S/essai/motel" "$S/captures" "$S/joueur.log" 1500 240; c=$?
  cat "$S/captures/essai.txt" 2>/dev/null || tail -60 "$S/joueur.log"; echo "joueur : code $c" | tee -a "$S/bilan.txt"; rm -rf "$S/essai"
fi
veut ios && { unity ios Motel.Editeur.Usine.ExporterIOS 3000 -quit || exit 5; }
chmod -R a+rwX "$S"; exit 0
