# Historia 008: Relieve base: bandas del valle y terrazas

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r1-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), reglas 3 y 4
**Pruebas**: `pruebas.md` de generación, CA-05a, CA-05b, CA-05c y CA-05f
**Requisitos**: TR-mapa-008, TR-mapa-009
**ADR**: ADR-0009 D1, D4, D6, D9 (aprobado)
**Resumen del ADR**: relieve por trozo puro, por proyección sobre el eje del valle y perfil por bandas; la altura se cuantiza a `int32` al final.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: una fase por trozo no lee otros trozos.
- Prohibido: acumuladores de `double` entre hilos.
- Límite: parte de los 5 s de generación.

## Criterios de aceptación
- [x] CA-05a y CA-05b: la perpendicular recorre las formas en orden y hay `niveles_terraza` terrazas. — `Perpendicular_CrossesTheFormsInOrder`, `Perpendicular_HasAsManyTerraceLevelsAsTheData` (meandros, charca, ramblas y afloramientos llegan en 009, 010 y 013)
- [x] CA-05c y CA-05f: borde de cada escarpe y desnivel de cada terraza, ± 1 unidad en el centro de celda. — `ScarpTop_OfEachTerrace_IsAtItsHeight`, `Terrace_FallsAcrossByItsWidthTimesTheDrainageSlope`
- [x] Un trozo calculado solo es igual que dentro de la generación completa. — `Chunk_ComputedAlone_IsTheSameAsInTheWholeGeneration`

## Notas de implementación
- Las bandas se miden sobre el eje del valle, no sobre el cauce.

## Fuera de alcance
- Ramblas, meandros, charca (010 y 009) y ruido (011).

## Archivos
- src/Simulation/MapGeneration/ValleyProjection.cs
- src/Simulation/MapGeneration/ValleyProfile.cs
- src/Simulation/MapGeneration/ChunkRelief.cs
- src/Simulation/MapGeneration/ValleyForm.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- src/Simulation/MapGeneration/MapGenerationStep.cs
- tests/Simulation.Tests/MapGeneration/ValleyProfileTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test --filter FullyQualifiedName~ValleyProfileTests` → «Con error: 8, Superado: 0, Total: 8»: las firmas de `ChunkRelief` y `ReliefStep` lanzan `System.NotImplementedException`.
**Verde final** (lo rellena /dev-story): `dotnet test --filter FullyQualifiedName~ValleyProfileTests` → 8 pasan, 0 fallan; `dotnet format --verify-no-changes` y build sin warnings. Suite entera (`dotnet test TheGrass.sln`) al final de la sesión: 627 + 5367 pasan, 0 fallan; tras el refactor final, `MapGeneration` y `Architecture` → 820 pasan.

## Desviaciones y decisiones
- Las comprobaciones de perfil usan 20 de las 100 semillas, calculando solo los trozos que cruzan sus perpendiculares; las 100 completas son de la historia 019.
- Laderas: no hay parámetro de su altura ni de su pendiente. Suben a lo largo de `ancho_ladera_min_m` con una pendiente máxima igual a `tec_escarpe_objetivo_grados` (unos 26,6 m sobre la última terraza) y después hay meseta llana; el ruido llega en 011. [PREGUNTA: aplicada la recomendada]
- El paso del lecho seco a la llanura (0,5 m) sube con la pendiente objetivo del escarpe. [PREGUNTA: aplicada la recomendada]
- `tec_transicion_llanura_m` se toma a cada lado del vértice (de ancho 0 a ancho completo en 900 m). [PREGUNTA: aplicada la recomendada]
- Celdas de cauce: las que están a `max(ancho_cauce_m / 2, 0,75 celdas)` o menos de la polilínea del cauce (V14); su fondo es la cota del valle en la abscisa de la celda sobre el eje.
- El escarpe es una forma propia (`ValleyForm.Scarp`) con el nivel de su terraza.
- La proyección poda por bloques de 32 segmentos (cuerda y flecha), sin cambiar el resultado: el relieve completo bajó de 58 s a 14 s en Debug.
- `/soak-test` aplazado (no existe SimCli).

## Revisión de código
Fecha: 2026-12-11 · Autorrevisión (misma sesión) · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `ValleyProjection.cs`, `ValleyProfile.cs`, `ChunkRelief.cs`, `ValleyForm.cs`, `ValleyProfileTests.cs`
1. El tiempo del relieve no está medido en Release (14 s en Debug, un hilo) — Consecuencia: puede no caber en los 5 s de generación — Propuesta: deuda (disparador: historias 011, hilos, y 022, tiempo).
2. `ValleyProfileTests` tarda unos 40 s, casi todo en dos tests — Consecuencia: la suite se alarga para todas las sesiones — Propuesta: deuda (disparador: historia 019, que reúne las comprobaciones sobre semillas).

## Dependencias
- Depende de: historia 007
- Desbloquea: historias 009 y 010

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 3 de 3 · **Desviaciones**: soak aplazado (no existe SimCli); presupuesto de tiempo sin medir en Release · **Evidencias**: `ValleyProfileTests`; test `16c971f9` antes que feat `2b681c48`, refactor aparte `7ef4e726`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-353, TD-354

## Decisiones fuera del diseño
- Las de «Desviaciones y decisiones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
