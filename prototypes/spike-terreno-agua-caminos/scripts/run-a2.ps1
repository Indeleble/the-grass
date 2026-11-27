# SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿pueden terreno, agua y caminos funcionar juntos? / Fecha: 2026-11-27
# Partes A (resto) y C: determinismo, masa, asentamiento, cuantización, red 1D, canal, caminos.
$exe = 'C:\GameDev\The Grass\.claude\worktrees\spike-terreno\prototypes\spike-terreno-agua-caminos\sim\bin\Release\net8.0\SpikeSim.dll'
$res = 'C:\GameDev\The Grass\.claude\worktrees\spike-terreno\prototypes\spike-terreno-agua-caminos\resultados'
& dotnet $exe chan --out "$res\B4-chan-metrics.txt" | Out-Null
& dotnet $exe quant --size-km 4 --cell 1.5 --out "$res\A10-quant-4km-c1.5.txt" | Out-Null
& dotnet $exe quant --size-km 4 --cell 0.5 --out "$res\A10-quant-4km-c0.5.txt" | Out-Null
& dotnet $exe det --size-km 4 --cell 1.5 --world-s 3000 --out "$res\A8-det-4km-c1.5.txt" | Out-Null
& dotnet $exe mass --size-km 1 --cell 1.5 --out "$res\A6-A7-mass-1km-c1.5.txt" | Out-Null
& dotnet $exe mass --size-km 4 --cell 1.5 --out "$res\A6-A7-mass-4km-c1.5.txt" | Out-Null
& dotnet $exe net --size-km 4 --cell 1.5 --out "$res\A3-net-4km-c1.5.txt" | Out-Null
& dotnet $exe settle --size-km 4 --cell 1.5 --budget-s 180 --out "$res\A9-settle-4km-c1.5.txt" | Out-Null
& dotnet $exe settle --size-km 8 --cell 1.5 --budget-s 300 --out "$res\A9-settle-8km-c1.5.txt" | Out-Null
foreach ($n in 1000, 5000, 20000) {
  & dotnet $exe roads --size-km 4 --cell 1.5 --tramos $n --out "$res\C-roads-4km-c1.5-t$n.txt" | Out-Null
}
& dotnet $exe roads --size-km 8 --cell 1.5 --tramos 20000 --out "$res\C-roads-8km-c1.5-t20000.txt" | Out-Null
