# SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿pueden terreno, agua y caminos funcionar juntos? / Fecha: 2026-11-27
# Parte A: lote de mediciones. Salidas en resultados/ (una por ejecución).
$exe = 'C:\GameDev\The Grass\.claude\worktrees\spike-terreno\prototypes\spike-terreno-agua-caminos\sim\bin\Release\net8.0\SpikeSim.dll'
$res = 'C:\GameDev\The Grass\.claude\worktrees\spike-terreno\prototypes\spike-terreno-agua-caminos\resultados'
New-Item -ItemType Directory -Force $res | Out-Null

# A9/A1: generacion y memoria por escala
foreach ($km in 4, 8) { foreach ($c in 2, 1.5, 1, 0.5) {
  & dotnet $exe gen --size-km $km --cell $c --reps 3 --out "$res\A9-gen-${km}km-c$c.txt" | Out-Null
  & dotnet $exe mem --size-km $km --cell $c --out "$res\A1-mem-${km}km-c$c.txt" | Out-Null
} }

# A2: escenarios dispersos, 4 km, 1.5 m, 24 hilos y 1 hilo
foreach ($s in 'estiaje', 'primavera', 'pico', 'tormenta') {
  & dotnet $exe water --size-km 4 --cell 1.5 --scenario $s --warm-s 12000 --measure-s 600 --out "$res\A2-sparse-4km-c1.5-$s-24h.txt" | Out-Null
}
& dotnet $exe water --size-km 4 --cell 1.5 --scenario primavera --warm-s 12000 --measure-s 600 --threads 1 --out "$res\A2-sparse-4km-c1.5-primavera-1h.txt" | Out-Null
& dotnet $exe water --size-km 4 --cell 1.5 --scenario primavera --warm-s 12000 --measure-s 600 --threads 8 --out "$res\A2-sparse-4km-c1.5-primavera-8h.txt" | Out-Null

# A2 denso: coste por subpaso en toda la rejilla
foreach ($km in 4, 8) { foreach ($c in 2, 1.5, 1, 0.5) {
  & dotnet $exe water --size-km $km --cell $c --scenario primavera --warm-s 2000 --dense --substeps 20 --out "$res\A2-dense-${km}km-c$c.txt" | Out-Null
} }

# A2 disperso en el resto de escalas
foreach ($km in 4, 8) { foreach ($c in 2, 1, 0.5) {
  & dotnet $exe water --size-km $km --cell $c --scenario primavera --warm-s 3000 --substeps 200 --out "$res\A2-sparse-${km}km-c$c-primavera.txt" | Out-Null
} }
& dotnet $exe water --size-km 8 --cell 1.5 --scenario primavera --warm-s 3000 --substeps 200 --out "$res\A2-sparse-8km-c1.5-primavera.txt" | Out-Null
