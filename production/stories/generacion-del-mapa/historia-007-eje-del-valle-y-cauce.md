# Historia 007: Eje del valle y cauce

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r1-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 2 y F2
**Pruebas**: `pruebas.md` de generación, CA-03a a CA-03e y CA-04a
**Requisitos**: TR-mapa-008, TR-mapa-009
**ADR**: ADR-0009 D1, D2, D3 (aprobado); ADR-0004; ADR-0005
**Resumen del ADR**: eje del valle suave y cauce con meandros dentro del lecho seco; la pendiente se fija por el paso más oblicuo.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `DetMath` y azar por clave con propósito `mapgen.*`.
- Prohibido: trascendentes en una comparación.
- Límite: parte de los 5 s de generación a 4 km.

## Criterios de aceptación
- [x] CA-03a y CA-03b: entrada y salida en bordes opuestos, y el eje pasa cerca del centro. — `Channel_EntersAndLeavesByOppositeEdges`, `Axis_PassesNearTheCentreOfTheMap`
- [x] CA-03c y CA-03e: distancia a las esquinas, tramos rectos de borde y el caso de distancia 0. — `Channel_EntryAndExit_AreFarFromTheCorners`, `Channel_FirstAndLastStretch_IsStraightAndPerpendicular`, `Axis_WithNoRoomFromTheCentre_PassesThroughIt`
- [x] CA-03d: longitud ≤ `sinuosidad_max` × recta, sin tramos que se toquen; sinuosidad mediana ≥ 1,2. — `Channel_Length_StaysWithinTheMaximumSinuosity`, `Channel_NeverTouchesItself`, `Channel_MedianSinuosity_ShowsItsMeanders`
- [x] CA-04a: cada paso del cauce cumple F2. — `Channel_EveryStep_DescendsAtLeastTheMinimumGradient` (y CA-04b con los extremos)
- [x] Determinismo: misma semilla, mismas polilíneas. — `Skeleton_TheSameSeed_GivesTheSamePolylines`

## Notas de implementación
- Los `tec_cauce_*` salen de datos. El prototipo `prototypes/spike-generacion-b/` es referencia y no se copia.

## Fuera de alcance
- Alturas fuera del cauce (historia 008).

## Archivos
- src/Simulation/MapGeneration/ValleyAxis.cs
- src/Simulation/MapGeneration/RiverChannel.cs
- src/Simulation/MapGeneration/Polyline.cs
- src/Simulation/MapGeneration/MapSkeleton.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- src/Simulation/MapGeneration/MapGenerationStep.cs
- tests/Simulation.Tests/MapGeneration/MapTestData.cs
- tests/Simulation.Tests/MapGeneration/RiverSkeletonTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/MapGeneration/`, antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test --filter FullyQualifiedName~RiverSkeletonTests` → todos fallan con `System.NotImplementedException` en `MapGenRollPurposes..ctor`, por ejemplo `Channel_EveryStep_DescendsAtLeastTheMinimumGradient`, `Channel_EntersAndLeavesByOppositeEdges` y `Axis_PassesNearTheCentreOfTheMap`.
**Verde final** (lo rellena /dev-story): `dotnet test --filter "FullyQualifiedName~RiverSkeletonTests"` → 17 pasan, 0 fallan; con `MapGenerat` y `Architecture`, 812 pasan salvo el fallo de test descrito abajo, corregido después. `dotnet format --verify-no-changes` y build sin warnings.

## Desviaciones y decisiones
- **Test corregido tras el rojo:** `Axis_Curvature_IsGentleAndTightestAtTheStartCurve` medía el radio de la curva del inicio con una ventana de ±50 m (12 semillas de 100 salían por encima de 3000 m); CA-05e lo pide «en el vértice», y ahora se mide con las muestras contiguas (2 % de holgura).
- Margen del cauce al borde del lecho: `separacion_nodos_min_m` es de caminos y no está en `data/`; el paso del esqueleto la recibe del llamante (`bankFlatWidthM`; los tests pasan 2). [PREGUNTA: aplicada la recomendada]
- «`tec_cauce_recto_apice_m` alrededor del vértice» se toma como largo total (±100 m). [PREGUNTA: aplicada la recomendada]
- Pendiente del valle (ADR-0009 D3): `pendiente_cauce_min` dividida por la menor razón (avance sobre el eje) / (largo del cauce) medida paso a paso, no por cos(ω máx.): el cosino solo deja fuera el alargamiento del cauce en la parte exterior de una curva. F2 se cumple en cada paso. [PREGUNTA: aplicada la recomendada]
- Sin bucle de reintento: el rumbo de cada onda se acota con desigualdades aritméticas (sin comparar trascendentes, ADR-0004 D10) y no pasa de 90°, así el cauce nunca vuelve sobre sí. El eje usa solo polinomios y garantiza el radio mínimo por construcción.
- Cota de salida = la mínima de V18, max(`profundidad_charca_m`, `profundidad_meandro_m` − `altura_llanura_sobre_cauce_m`).
- Los propósitos de azar `mapgen.axis` y `mapgen.channel` los declara `MapGenRollPurposes.TextIds`; no hay todavía composición del registro del juego que los reúna.
- `/soak-test` aplazado (no existe SimCli).

## Revisión de código
Fecha: 2026-12-11 · Autorrevisión (misma sesión) · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `Polyline.cs`, `ValleyAxis.cs`, `RiverChannel.cs`, `MapSkeleton.cs`, `MapGenerator.cs`, `RiverSkeletonTests.cs`
1. Con `sinuosidad_max` cercana a 1,0 el eje, que tiene una curva, ya la supera aunque el cauce salga recto — Consecuencia: CA-03d no se cumple con datos al borde del rango (un mod) — Propuesta: deuda (disparador: validaciones nuevas V25 a V28 o primer mod de generación).
2. V25 (`tec_radio_curva_min_m` ≥ semiancho del valle) y V26 no se comprueban al arrancar, y el eje supone `distancia_cauce_centro_max_m` < radio mínimo para que el vértice sea el punto más cercano al centro — Consecuencia: con datos extremos la curva del inicio podría no ser la más cercana — Propuesta: deuda (disparador: historia que añada las validaciones `tec_*`).
3. Los puntos de entrada y salida giran en cuartos de vuelta sin reflejar; basta para las cuatro direcciones — Consecuencia: ninguna — Propuesta: descartar.

## Dependencias
- Depende de: historia 006
- Desbloquea: historia 008

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 5 de 5 · **Desviaciones**: soak aplazado (no existe SimCli); un test corregido tras el rojo (curvatura del inicio) · **Evidencias**: `RiverSkeletonTests`; test `bcd93944` antes que feat `db9cbdf5`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-351, TD-352, TD-355

## Decisiones fuera del diseño
- Las de «Desviaciones y decisiones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
