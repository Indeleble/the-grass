# Historia 040: La hierba nota el agua que tiene cerca

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica (datos y código)
> **Estimación**: M
> **Rama**: sesion/r822-veg-040
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), F1, «Provisional para el MVP (decisión del usuario, 2026-12-25)»
**Pruebas**: `pruebas.md` (borrador) no tiene criterio para esta regla; valen los de aquí
**Requisitos**: TR-agua-017 (parte provisional)
**ADR**: [ADR-0007](../../../docs/40-decisiones/adr-0007-datos-y-convenciones.md) (aprobado) — valores en `data/` con esquema; [ADR-0002](../../../docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md) (aprobado) — determinismo; [ADR-0013](../../../docs/40-decisiones/adr-0013-humedad-y-acuifero.md) (aprobado) — la foto de H que la sustituirá
**Ensamblado**: Simulation y Content · **APIs de Godot**: Ninguna
**Reglas del manifiesto**: determinista; valores en `data/`; sin Godot, `float`, `Random` ni fechas del sistema.

## De dónde sale el agua (comprobado en el código, 2026-12-25)
La simulación sí sabe qué celdas tienen agua, también en la partida con ventana:
- El paso que cierra el día pide la lámina (`PublishProcess`, `src/Simulation/Water/WaterProcesses.cs`). `GpuWaterSolver` copia el búfer del agua desde la tarjeta y lo entrega con `TryTakeSheet` y `WaitSheet`; `RenderThreadWaterSolver` lo reenvía. La gemela de CPU hace lo mismo.
- R pasos después, `water.cell_states` convierte esa lámina en `CellWaterStates`: `Wet` o `Flooded` = lámina de al menos `visible_min_depth_m` (0,05 m).
- Ese estado ya está en el hash y en el guardado, y `SessionWaterSettlement` lo rellena con el agua asentada al crear la partida.

No falta ninguna pieza ni hace falta tocar la tarjeta gráfica.

## Criterios de aceptación
- [ ] `WaterProximityMoisture` implementa `ICellMoisture`, el puerto que ya existe, a partir de `CellWaterStates`: agua = estado `Wet` o `Flooded`.
- [ ] Con una sola celda de agua: H = 60 % a 0, 2 y 4 m; 47,5 % a 6 m; 35 % a 8 m; 22,5 % a 10 m; 10 % a 12 m y más allá. En diagonal, a (4, 4) m = 5,657 m, 49,64 ± 0,01 %.
- [ ] Con varias aguas manda la más cercana; en el borde del mapa y en un mapa que no es cuadrado no falla. Sin agua en el mapa, 10 % en todas las celdas.
- [ ] Una celda que se queda sin agua deja de contar en la siguiente evaluación, y una que la gana cuenta en ella.
- [ ] Los cuatro valores están en `data/ecology/vegetation/vegetation.jsonc`, en un bloque propio, `provisional_moisture`, para poder quitarlo entero: `near_water_pct` 60, `full_distance_m` 4, `reach_m` 12 y `dry_ground_pct` 10. Se rechaza al arrancar `full_distance_m` ≥ `reach_m` y `dry_ground_pct` ≥ `near_water_pct`, con el nombre de la clave.
- [ ] `vegetation.jsonc` pasa a la versión de esquema siguiente (hoy 1, pasa a 2), con su migración registrada en `VegetationBinding`: un archivo de la versión anterior sin `provisional_moisture` la recibe con los cuatro valores de arriba y carga, con un test. Se anota en el informe de la historia (`.claude/rules/data.md`).
- [ ] No añade estado: ni hash ni guardado. Dos evaluaciones del mismo `CellWaterStates` dan lo mismo, con 1 y con N hilos.
- [ ] Rendimiento: un banco `Slow` evalúa 2.048 × 2.048 celdas en Release con 8 hilos en ≤ 5 ms, y usa ≤ 8 MB. `[PREGUNTA: aplicada la recomendada: un tercio de los 15 ms del paso de la hierba (028); 8 MB es el sitio reservado a la foto de H en ADR-0008 D9, que aún no existe]`

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada]` La distancia va de centro a centro de celda, como ya miden la generación (`PlantViability.WaterDistanceSquaredM`) y la orilla de hidrología (`ShoreCover`). La especificación dice «al agua más cercana» sin fijar desde qué punto.
- `SquaredDistances` (generación) no sirve a diario: pide mapas cuadrados y 64 MB. Aquí basta con mirar hasta `reach_m` (6 celdas).
- Los valores que pone la migración son una constante de la conversión, como en `TerrainViewBinding`: se comentan así en el código.
- Si la cercanía queda como capa densa, la principal la anota en la tabla de memoria de ADR-0008 D9 (documento aprobado: con OK del usuario). No convive con la foto de H: lo exige la 021.
- La distancia es en línea recta: no mira desnivel, muros ni roca entre la celda y el agua. Es lo que dice la regla.
- Se da solo a la hierba (029). `SessionPorts.CellMoisture` sigue vacío, y los estados «seca» y «húmeda» de las celdas no cambian.
- Cambiar `vegetation.jsonc` cambia la huella del contenido: comprobar el punto de control del soak.

## Fuera de alcance
- Montarla en la partida (029). La humedad de verdad (021) y la retirada de esta regla (041 y 041b).

## Archivos
- data/ecology/vegetation/vegetation.jsonc
- data/ecology/vegetation/vegetation.schema.json
- src/Simulation/Vegetation/VegetationParameters.cs
- src/Content/VegetationBinding.cs
- src/Simulation/Vegetation/WaterProximityMoisture.cs (nuevo)
- Test: tests/Simulation.Tests/Vegetation/WaterProximityMoistureTests.cs (nuevo) y tests/Simulation.Tests/Content/VegetationParametersTests.cs

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde; el que valida `data/` contra su esquema, también.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "(FullyQualifiedName~WaterProximityMoistureTests|FullyQualifiedName~VegetationParametersTests)&Category!=Slow"`, con solo las firmas (humedad siempre 0, datos sin tocar): 42 fallan y 31 pasan (los de la 002).
- `PercentAt_FromASingleWaterCell_FallsInAStraightLine(0, 60)`: `Assert.Equal() Failure` · `Expected: 60` · `Actual: 0`; igual `…WithoutWater…` (`Expected: 10`) y `PercentAt_OnAnyMap…`.
- `Evaluate_SameWater…`: `Assert.Contains() Failure` (no hay ningún 60). `BaseData_ProvisionalMoisture…`, `Load_VersionOne…` y `Load_ProvisionalMoisture…`: `Assert` sobre valores 0 o sobre una carga que aún no conoce el bloque.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 002 (Hecha).
- Desbloquea: 029.
- Conflictos: ninguno con los reclamos del 2026-12-25. No comparte archivos con la 007 ni la 030b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
