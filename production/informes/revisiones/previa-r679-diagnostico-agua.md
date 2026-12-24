---
tipo: revision-previa
fecha: 2026-12-23
sesion: r694-previa-agua
rama-revisada: sesion/r679-diagnostico-agua (97021421..177fa206)
diff: main...sesion/r679-diagnostico-agua (1 archivo: production/informes/diagnosticos/diagnostico-agua-2026-12-23.md)
---

# Revisión previa: r679-diagnostico-agua

Veredicto: APROBADA
Hallazgos abiertos: 0

## Repaso (r698-repaso-agua, 2026-12-23)
Diff `177fa206..sesion/r679-diagnostico-agua`: 1 archivo, solo texto. Los 3 hallazgos quedan cerrados:
1. Efectos (i) y (ii) de (b) y alternativa (c) añadidos a la ficha 2. Se añade también la decisión del usuario del 2026-12-23 (bajar el caudal, no ensanchar), coherente con la memoria del proyecto.
2. La ficha 2 dice «estimación ±30 %, no una frontera» con los tres motivos, y usa «irían» y «desbordaría».
3. Criterio de la ficha 1 corregido a 117.288 (3.735 + 113.308 + 245, suma comprobada). `ZzProbe/` figura como «ya borrado».

(Texto original de la revisión, a continuación.)

Es un diagnóstico sin código. El filtro sin modelo (premisas y batería) no aplica. Se ha comprobado cada número y cada referencia contra el código y `data/` de `main`. No se ha repetido la medición.

## Verificado (correcto)
- **Caudal y calendario:** `Calendar.cs:48` da 1461/(4×4×15) = 487/80. La base es 0,3 × 487/80 = 1,826 m³/s → 157.788 m³/día (`RiverInflow.cs:42-46`). El pico es 0,3 × 4 = 1,2 m³/s → 103.680 m³/día, sin factor (`:49-51`). El retraso de 8 pasos × 72 m³ da los 576 m³. El verano es 0,03 × 487/80 → 15.778, y el día 16 lleva +8 × 98,6 = 16.567. El balance V₀+E−S−V cierra en las seis filas (recalculado).
- **Pico:** días 4–6, `flood_peak_days` 3, `FloodPeak.cs:45-52`. Correcto. El año húmedo da 1,6 × (1,826 + 1,2) = 4,84 m³/s. Correcto.
- **Lámina:** 113.308 celdas × 4 m² = 45,3 ha. (47.120 − ~8.200 en el cauce) / 45,3 ha ≈ 8,6 cm. El tiempo de residencia es ≈ 7,2 h. La superficie en la entrada es 5,38 + 0,52 = 5,9 m. Todo cuadra.
- **Asentamiento:** `SessionWaterSettlement.cs:18-20` solo llama a `WaterSettlingStart.Build`, y `AddRegime` (`WaterSettlingStart.cs:70-85`) suma el régimen solo a las celdas del cauce y de la entrada. Es correcto que la regla 16 no se cumple (021c).
- **Borde del terreno:** `TerrainRenderGrid.cs:9-10`, `:36` (media celda) y `:89-91` (margen solo en los bordes lejanos). `terrain_surface.gdshader:59` (`_background_mode = 1`), `:91` (`ground_level = 0`, que ningún `.cs` cambia), `:264` y `:421-423`. Todo correcto.
- **Sombreador del agua:** `water_surface.gdshader:32` (clamp a la celda del borde), `:56` y `:75-76` (recorte a [0, mapa]). Correcto. Aguas abajo queda bien marcado como hipótesis sin confirmar.
- **Gemelo GPU:** `GpuWaterSolver.cs:15-20` y `HostedGame.cs:19,30`. Correcto. `WaterSources.Drain` está en `:153`.
- **Manning de la ficha 2:** el solver usa el mismo n (`SessionWater.cs:81` → `settlement_manning_n` 0,035, rozamiento de Manning en `SurfaceFlux.cs:116`). Para 6 × 1 m, con S = 0,0006: A = 6, R = 0,75 → Q ≈ 3,47 m³/s. Correcto. Contraste con lo medido: el cauce actual (1 celda de 2 m, 0,52 m de calado) lleva ~0,46 m³/s (¼ de 1,83), y Manning predice 0,36. La fórmula subestima un ~25 %, así que como orden de magnitud es fiable. S ≈ 4,38 m / (3.736 × 2 m) = 0,00059 también es correcto. Los rangos del esquema (ancho 1–10, hondo 0,2–2, factor de pico 1–10) confirman lo que dice la opción (a).

## Hallazgos
1. **[medio] La ficha 2 (b) no avisa de dos efectos de diseño.** (i) Con `channel_depth_m` 1,0 igual a `floodplain_height_above_channel_m` 1, el lecho seco (fondo + hondo, `ValleyProfile.cs`, `At`) queda a la misma cota que la llanura. Desaparece el escalón de 0,5 m que hoy separa las dos bandas. El desborde del año húmedo ya no se queda en los 120 m del lecho seco: se extiende también por la llanura (campos, meandros abandonados). (ii) El pico normal deja de desbordar, y eso contradice la regla 14 y la decisión del 2026-12-01 («al límite» en el pico; D12: la llanura «puede» inundarse en crecida normal). La ficha solo dice que cambia la decisión. *Escenario:* el usuario aprueba (b) creyendo que solo quita la lámina permanente, y pierde la crecida anual visible. **Arreglo:** añadir los dos efectos a la ficha y dar una alternativa (c) que conserve la decisión: `channel_width_m` ≈ 8–10 con un hondo de 0,5–0,6. Por Manning caben 2,1–2,2 m³/s: la base va por el cauce y el pico normal desborda poco sobre el lecho seco. O subir también `floodplain_height_above_channel_m`.
2. **[menor] La ficha 2 sobrestima la seguridad del margen.** El pico normal (3,03 m³/s) queda solo un 13 % por debajo de los 3,47 m³/s. Además, S = 0,0006 es el extremo bajo (con sinuosidad ~1,26 la pendiente física ronda 0,0009), y el ancho del cauce rasterizado varía entre 2 y 4 celdas según la orientación (`ChunkRelief.IsInChannel`). Puede desbordar en los tramos estrechos con el pico normal, o no desbordar en el húmedo. Hay que decir «estimación ±30 %, la frontera la da la medición», no «solo desborda el pico húmedo».
3. **[menor] Dos datos desfasados.** (a) El criterio de la ficha 1 pide «±5 % de 117.879» visibles, pero la tabla da 3.735 + 113.308 + 245 = 117.288. (b) «`ZzProbe/`, sin seguimiento, pendiente de borrar» ya no es verdad: el worktree de r679 está limpio y la carpeta no existe. Hay que decir «borrado».

## Riesgos de (b) para lo que viene (no son defectos de la rama)
- **Acequia y zanja:** con 6 × 1 m, la superficie del río en verano (0,18 m³/s, calado ~0,15 m) queda ~0,85 m bajo el lecho seco; hoy queda a ~0,3 m. Una toma por gravedad necesita una zanja de ≥ 1 m en la boca. Eso pesa en la meta del MVP (zanja, presa) y en los criterios de r689. Más ancho y más hondo también hacen más larga la presa: 3 celdas más el talud.
- **Generación:** con un hondo de 1,0 por encima de la pared de 0,65 m entra el talud de la regla 2: ~4,4 m por orilla (`BankSection.ReachM`), así que la huella son ~15 m. La conexión de la charca se hace más ancha (`StartPond.cs:96`). `escarpe_lecho` baja de 21,2 a 18,8 m, con lo que V1 y V9 siguen cumpliéndose. Hay que repasar la boca de las ramblas (`DryStreams.cs:213`) y el remanso en la salida.
- **Rellano de inicio (F6/F3):** con el pico normal, el nivel sube a ~fondo + 0,9 m, frente a un margen de `min_start_terrace_height_m` 3. Se cumple con holgura.
- La propuesta cambia el hash de generación: hay que renovar la línea base del soak y el punto del día 1 12:00.

## Para cerrar
Los arreglos 1–3 son de texto, en la rama r679. Después, repaso de lo cambiado y `APROBADA`.
