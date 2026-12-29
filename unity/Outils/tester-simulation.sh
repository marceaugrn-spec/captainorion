#!/bin/sh
# Compile et lance la simulation seule avec le compilateur livré dans Unity. Usage : UNITY_DATA=/opt/unity/Editor/Data ./tester-simulation.sh [jours] [graine]
set -e
D=${UNITY_DATA:-/opt/unity/Editor/Data}; ICI=$(cd "$(dirname "$0")" && pwd); O=${SORTIE:-$(mktemp -d)}; F="$D/NetCoreRuntime/shared/Microsoft.NETCore.App"; V=$(ls "$F" | tail -1)
REFS=$(for f in "$F/$V"/System*.dll "$F/$V"/mscorlib.dll "$F/$V"/netstandard.dll "$F/$V"/Microsoft.CSharp.dll; do printf ' -r:%s' "$f"; done)
"$D/NetCoreRuntime/dotnet" exec "$(ls "$D"/DotNetSdkRoslyn/csc.dll 2>/dev/null || find "$D" -name csc.dll | head -1)" -nologo -langversion:9 -optimize+ -nowarn:1701,1702 -nostdlib $REFS -r:"$D/Managed/Newtonsoft.Json.dll" -out:"$O/essai.dll" "$ICI"/../Assets/Motel/Simulation/*.cs "$ICI"/../Assets/Motel/Jeu/Systeme/Reprise.cs "$ICI"/TestSimulation/*.cs
cp "$D/Managed/Newtonsoft.Json.dll" "$O/"
printf '{"runtimeOptions":{"framework":{"name":"Microsoft.NETCore.App","version":"%s"},"configProperties":{"System.Globalization.Invariant":true}}}' "$V" > "$O/essai.runtimeconfig.json"
"$D/NetCoreRuntime/dotnet" exec "$O/essai.dll" "$@"
