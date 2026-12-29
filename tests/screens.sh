#!/bin/sh
# Captures d'écran des interfaces principales, en parallèle : tests/screens.sh dossier
cd "$(dirname "$0")/.."; O=$1; L="852 393"; P="393 852"; G="W.start(null,1);const S=W.G.S;"
r() { timeout 50 node tests/play.mjs $1 $2 $O/$3.png "$G$4" | grep -v "prêt\|erreurs: 0" ; }
A="for(let i=0;i<400&&!W.G.front();i++)sim(1);tp(-4.3,8,1.57);await wait(900);"
r $L s1 "$A" & r $L s2 "$A W.ui.press(0);await wait(300)" & r $L s3 "sim(400);W.ui.open();await wait(300)" & r $L s4 "sim(700);W.ui.open('resa');await wait(300)" & wait
r $L s5 "W.build.start('101');await wait(500);W.build.pick('plante');await wait(300)" & r $L s6 "const v=S.veh[0];W.pl.enter(v);v.x=30;v.z=41;v.ry=1.57;W.pl.yaw=1.57;W.input.sy=1;await wait(2500)" & r $P s7 "$A" & r $P s8 "sim(500);W.ui.open('travaux');await wait(300)" & wait
r $P s9 "W.build.start('102');await wait(500)" & r $L s10 "tp(-12,-7,-1.57);W.toggleView();await wait(900)" & r $L s11 "W.ui.menus.intro(1);await wait(300)" & r $L s12 "sim(500);W.ui.open('carte');await wait(300)" & wait
python3 - $O <<'PY'
import sys
from PIL import Image
o=sys.argv[1]
def m(n,l,c,w,h):
    W=Image.new('RGB',(w*c+4*(c-1),(h+4)*((len(l)+c-1)//c)),'#f0f')
    for i,k in enumerate(l): W.paste(Image.open(f'{o}/{k}.png').convert('RGB'),((i%c)*(w+4),(i//c)*(h+4)))
    W.save(f'{o}/{n}.png')
m('m1',['s1','s2','s3','s4'],2,852,393); m('m2',['s5','s6','s10','s11','s12'],2,852,393); m('m3',['s7','s8','s9'],3,393,852)
PY
