---
titulo: Revisión previa de sesion/r663-spike-ecologia (ficha del spike de ecología viva)
sistema: transversal
estado: borrador
fecha: 2026-12-22
relacionados:
  - docs/30-investigacion/spike-ecologia-viva.md
  - docs/10-sistemas/ecologia/vegetacion/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
---

# Previa de `main...sesion/r663-spike-ecologia`

Diff: una ficha nueva (`docs/30-investigacion/spike-ecologia-viva.md`, 244 líneas). Revisor de solo lectura (r666), sin dotnet.

## Normas de spikes
- Criterios fijados y fechados antes de medir («fijados el 2026-12-22»), «Cambios posteriores: ninguno», registro de ejecución vacío, `resultado: pendiente`. Correcto.
- `## Destino` sin tabla: permitido con veredicto PENDIENTE (`spikes.md`, regla 3). No existe `prototypes/spike-ecologia-viva/`, así que `prototypes/indice.md` no tiene fila que añadir todavía; `nuevo-spike.ps1` existe y la base es `net8.0`, como dice el plan.

## Las tres advertencias, contra especificaciones y `data/` (correctas)
1. **Verde de 1-2 casillas:** `lateral_moisture_reach_m: 2` (`hydrology.jsonc:24`); hidrología, regla 9 y CA-11 (línea 329: supera el seco a 2 m y no a 6 m); la herbácea solo lee la H de su celda (vegetación, regla 15).
2. **Chopo que aguanta un verano:** τ del chopo = 60 días naturales (vegetación, tabla, línea 633); verano = 15 × 6,0875 ≈ 91 días naturales; 100·e^(−91/60) ≈ 22; con margen 40-100/20, f_H ≈ 0,1 < `v_estres` 0,15 solo al final (ejemplos de las líneas 237 y 304). La cuenta de H6 sale.
3. **Río que no se seca:** verano 0,03 m³/s × `dry_year_factor` 0,5 = 0,015 m³/s, nunca 0 (`hydrology.jsonc:8,11`).
- E4 con 10, 15 y 90 días por estación cabe en el esquema (`time.schema.json`: 10-90). F8 dentro de los rangos de `tau_humedad_dias` (1-365) y `dano_estres_dia` (0,001-0,2).

## Hallazgos
1. **Menor — el escenario no se parece al MVP en la lluvia ni en el año** (línea 169): usa el año tipo de clima con tormentas de primavera y otoño, y un año 2 seco, pero en la partida no llueve (`AbsentRain`) y todos los años son normales (`AbsentYearType`), y el plan del MVP (r662, pregunta 3) recomienda una estación seca sin lluvia. Escenario: F1 (erial ≤ 0,1) y F6/F7 pasan con lluvia y luego no se cumplen en el MVP sin ella. Arreglo: añadir la variante «sin lluvia, años normales» a los escenarios zanja y seca, o anotarlo como `[PREGUNTA]` en las primeras siete.

## Repaso (r671, `487060c1`)
1. Cerrado: variante MVP «sin lluvia, años normales» añadida a los escenarios (línea 177), con F1, F3, F6 y F7 por separado y `[PREGUNTA: aplicada la recomendada …]`.

Veredicto: APROBADA
Hallazgos abiertos: 0
