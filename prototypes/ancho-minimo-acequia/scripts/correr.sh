#!/bin/sh
# PROTOTIPO - NO PARA PRODUCCION. Uso, desde godot/: sh ../scripts/correr.sh <hace> "<modos>" [más argumentos clave=valor]
# capturas y borde: un proceso por modo, a la vez. cpu y gpu: de uno en uno, o se ensucian la medida.
G="C:/GameDev/Godot_4.7/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe"
hace=$1; modos=$2; shift 2
mkdir -p .tmp
for m in $modos; do
  una() { timeout 400 "$G" --path . -- hace=$hace modo=$m salida=.tmp "$@" > .tmp/$hace-$m.log 2>&1; }
  case $hace in capturas|borde) una "$@" & ;; *) una "$@" ;; esac
done
wait
for m in $modos; do grep -E "^042|ERROR|Exception" .tmp/$hace-$m.log | cut -c1-260; done
