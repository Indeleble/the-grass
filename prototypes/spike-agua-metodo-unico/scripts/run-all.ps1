# SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿qué método de agua único cabe a todas las velocidades? / Fecha: 2026-11-27
# Lote de mediciones. Ejecutar desde la carpeta del spike: powershell -NoProfile -File scripts/run-all.ps1 <parte>
# Partes: a-fid, a-charca, a-embalse, a-cost, a-cost-hilos, a-paso, b, c, d
param([string]$Parte = "a-cost")
$dll = "sim/bin/Release/net8.0/SpikeAgua.dll"
$r = "resultados"
switch ($Parte) {
  "a-fid"      { dotnet $dll fid --methods exp,imp,c1:0,c1:0.1,c1:0.2,c1:0.3,c1:1000 --use-cache --out "$r/A3-fid.txt" }
  "a-charca"   { dotnet $dll charca --out "$r/A3-charca.txt" }
  "a-embalse"  { dotnet $dll embalse --out "$r/A3-embalse.txt" }
  "a-cost"     { dotnet $dll cost --out "$r/A1-cost-4km-c2-16h.txt" }
  "a-cost-hilos" { dotnet $dll cost --threads 1 --reps 2 --methods exp,c1:0 --flows estiaje,pico --out "$r/A1-cost-4km-c2-1h.txt" }
  "a-paso"     { foreach ($p in 30,120,180) { dotnet $dll cost --paso $p --methods exp,imp --flows estiaje,pico --out "$r/A1-cost-paso$p.txt" } }
  "b"          { dotnet $dll settle --out "$r/B-settle.txt" }
  "c"          { dotnet $dll int --out "$r/C-int.txt"; dotnet $dll cost --methods exp,int --flows pico --out "$r/C-cost-int-vs-float.txt" }
  "d"          { dotnet $dll storm --det --out "$r/D-storm.txt" }
}
