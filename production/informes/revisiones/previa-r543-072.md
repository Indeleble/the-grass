---
titulo: Revisión previa de r543-072 (historia 072, rampa de unión y pendiente máxima)
sistema: herramientas-de-trazado
estado: borrador
fecha: 2026-12-21
relacionados: [production/stories/herramientas-de-trazado/historia-072-la-rampa-de-union-respeta-la-pendiente-maxima.md]
---

# Revisión previa: `main...sesion/r543-072` (historia 072, TD-494)

Revisor: r544-previa-072 (Opus, solo lectura). Diff: 4 commits, `59a2f437..32c55e51`.

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Rama sesion/r543-072`: sin hallazgos.
- `tools/comprobar-deuda.ps1 -Rama sesion/r543-072`: EXACTA TD-494 (la paga esta rama), TD-481 y TD-493 (no las toca: ver ficha); 8 CARPETA sin disparador cumplido por este cambio.
- Batería: el último registro (`baterias/2026-12-19-bateria-b.md`) es anterior a la rama; el verde lo da la ficha (rápidas de la solución y lentas de `Roads`, `Content`, `Session`, `SimCli`). No se ha recompilado (solo lectura).

## Comprobado sin defecto
- **TDD**: `test(...)` `59a2f437` (test, `RampTooSteep` y `TooSteep` como firmas que devuelven vacío) antes de `feat(...)` `9e35e0f1`; el refactor `aab26f46` va aparte. El fallo inicial es de aserción (`Buildable` en vez de `NotBuildable`; `[]` en vez de la rampa; clave `unknown` y sin texto). La corrección de la aserción de CA-H072-1 en el commit de implementación (el tramo z va por el fondo llano) está escrita en la ficha y la aserción central, tramo 0 `NotBuildable`, ya fallaba.
- **Premisa**: `SlopeCheck.TooSteep` (`World/Terraforming/SlopeCheck.cs:21`) mide el sustrato y `JunctionPlatform.IsTooSteep` (`JunctionPlatform.cs:16-18`) solo el plano; el perfil (`FaultsOf`) no ve la rampa. Ningún otro sitio la comprobaba. La sonda del valle `h = k·d²` es coherente: con k = 11 el suelo llega al 26,4 % bajo los brazos (< 26,795 %).
- **Datos**: el máximo sale de `max_slope_deg` (`types.jsonc:11`) por `RoadPlanElevation.MaxRiseOf` (`TerrainFollowingProfile.cs:367-373`), que también aplica el límite del jugador, igual que el perfil; el largo, de `junction_ramp_m` (`junctions.jsonc:19`). `RoundingUnits` y `PartsPerMillion` (`RoadPlanRamps.cs:35-40`) son técnicos y comentados; el paso de 2 m es `GridResolve.CellSizeMm`. Sin números de diseño.
- **Frontera**: `(|Δh| − 1)·10⁶ > max·Δs·10` con Δs = 2 000 da 5 359 + 1: 5 360 por celda pasa y 5 361 se rechaza; el `Theory` de `RoadPlanRampSlopeTests.cs:57-68` prueba los dos lados (21 440 y 21 444 sobre 8 m, cuatro celdas exactas porque `Exact.ToGrid` solo convierte). La rampa del final de la pieza tiene su test.
- **Alcance de la comprobación**: las rampas salen de `RoadPlanJunctions._ramps`, alimentado con `RoadPlanGraph.Edges`, que solo tiene piezas no reutilizadas (`RoadPlanTopology.cs:458-469`): un camino existente reutilizado no se rechaza por su rampa. Pasarelas excluidas como en `SurfaceOf` (`RoadPlanEvaluator.cs:208`, `224`). El intervalo de cada rampa (`RampsOf`) coincide con el que pinta `Towards` y, con plataformas cercanas, `RampLength ≤ between` impide que una rampa entre en la otra plataforma.
- **Archivo extra**: `TerrainFollowingProfile.cs` está reclamado por r543-072 (`reclamos.ps1 -Accion listar`) y justificado (evita duplicar máximo y límite del jugador); producción = 5 archivos, sin contar `data/locale`.
- **`FixedGradeProfileTests.PlatformOfFixedGrades_IsNotBoundByTheTerrainAdjustment`**: sigue probando lo suyo (la plataforma limitada a 15° en una ladera de 27° no se rechaza por `terrain_adjustment`); solo se fija la cota del tercer brazo en la del plano (`MaxRisePpm / 10` sobre 10 m de z), y la ficha explica el cambio y que esos planos antes construibles ahora se rechazan, también en la huella de `BuildRoad`/`MoveNode` (`ResultChanged`).
- **Código y textos**: `ramp_too_steep` frente a `ramp_slope` está en «Decisiones propias»; clave en `PlanMarkModel.cs:50`; en/es coherentes con `slope_too_steep`. Determinismo: aritmética entera (`Int128`, `Exact.Rounded`), orden de `SortedDictionary`. Hash del día 1: SimCli no traza caminos; la ficha anota `b8dd4e089ab7259d`.

## Hallazgos

### m1 (menor). La pendiente de la rampa solo se mide en el eje
`RoadPlanRamps.cs` (`IsSteeper` / `PointAt`): las muestras se toman sobre el eje de la pieza. El perfil solo depende de la distancia, pero el plano de la plataforma no: en el borde, la diferencia plano-perfil que reparte la rampa cambia en `inclinación transversal del plano × media anchura`. **Escenario**: cruce en ladera de 15° con un ramal a lo largo de la curva de nivel, camino de 4 m y rampa de 8 m: el borde sube o baja 0,536 m más que el eje en la rampa, +6,7 puntos de pendiente; un eje al 21 % pasa y el borde va al 27,7 % (> 26,8 %). Es una combinación poco probable, pero es justo lo que TD-494 quiere cerrar. **Arreglo**: medir también los dos bordes (punto del eje ± media anchura en la normal), con su test (plano inclinado de través, eje dentro y borde fuera), o, si se descarta, escribir en «Decisiones propias» que se mide en el eje y la cota del error.

### m2 (menor). `ramp_too_steep` no tiene propuesta de glosario
`docs/20-arquitectura/glosario-de-identificadores.md:201-210` («Motivos, avisos y notas») lista los códigos del evaluador de planos (`junction_branches`, `terrain_adjustment`, `min_radius`…), y el ADR-0026 pide que los documentos citen los identificadores con su entrada. La ficha justifica el nombre nuevo, pero no deja a la principal la fila que debe añadir (el glosario es suyo). **Arreglo**: en la ficha, una línea «Para la principal» con la fila propuesta (`rampa_union` o «del código» | `ramp_too_steep` | T) y si la especificación de herramientas de trazado necesita citarla (`/propagate-design-change`).

## Repaso de los arreglos (`262fa036..bc9ab6f9`, sin producción)
- **m1, cerrado como decisión propia** `[PREGUNTA: aplicada la recomendada]`, que el usuario decide en `/story-done`. `RoadPlanRampSlopeTests.TooSteep_APlatformTiltedAcross_IsReadOnTheAxisOnly`: el plano `(0, 0, 0, 267 950)` sube hacia +z y el eje va por z = 0, así que en el eje la altura del plano es 0. Con un perfil de 16 800 décimas sobre 8 m (21 %, 4 200 por celda, por debajo de 5 360) sale `Assert.Empty`. En el borde bajo (z = −2 000) el plano queda en −5 359 y la rampa sube 22 159 en 8 m (27,7 %, unas 5 540 por celda): si se midieran los bordes, el test fallaría. El test separa los dos comportamientos y fija el actual con las cifras de mi caso. En «Decisiones propias», la ficha da la cota (`inclinación × media anchura / rampa`, +6,7 puntos), el caso, lo que puede fallar y cómo invertir el test. Coincide con `IsSteeper`/`PointAt` (`RoadPlanRamps.cs`), que solo leen el eje.
- **m2, cerrado**: la ficha tiene un «Para la principal» con la fila del glosario (`rampa_union` | `ramp_too_steep` | T, parámetros y textos en/es) y explica por qué no hace falta `/propagate-design-change`: la especificación no lista los códigos de motivo.
- Sin hallazgos nuevos.

## Resultado
Ningún serio ni medio. Los dos menores quedan cerrados en la rama: m1 como decisión documentada y fijada por un test, m2 como propuesta para la principal.

Veredicto: APROBADA
Hallazgos abiertos: 0
