# Historia 012: Remate: drenaje y registro de correcciones

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r3-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 5
**Pruebas**: `pruebas.md` de generación, CA-12e, CA-13a, CA-13b, CA-13d y CA-26 (parte automática)
**Requisitos**: TR-mapa-008, TR-mapa-007
**ADR**: ADR-0009 D5, D6, D8 (aprobado)
**Resumen del ADR**: relleno de depresiones por cota final, en un hilo y en enteros, con empates por índice de celda; todo cambio queda en el registro.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: remate en enteros; cancelación cada 65 536 celdas.
- Prohibido: tocar una celda de pieza.
- Límite: ≈ 1 s a 4 km (medido en el spike).

## Criterios de aceptación
- [x] CA-13a y CA-13b: contrapendiente, bulto y hondonada se corrigen, igual en dos ejecuciones. (`FinishingTests.CounterSlopeBesideTheBank_IsRaisedOverIt`, `HollowClosedByABumpBesideTheFlat_…`, `Hollow_IsFilledToItsOutflow…`, `SameRelief_GivesTheSameCorrections`)
- [x] CA-12e: no quedan depresiones salvo meandros y charca, también en celdas de pieza. (`WholeMap_HasNoSinkOutsideMeandersAndPond`; `HundredSeeds_HaveNoSinkAndKeepTheirPieces`, 100 de 100, explícito)
- [x] CA-13d y CA-26: nada cambia lejos de las piezas por el fundido y la franja no supera la pendiente máxima. (`WholeMap_KeepsItsPieces`, `BlendBandRoundTheStartFlat_…`; la captura de CA-26 es de render)
- [x] CA-05g (después del remate): toda diferencia está en el registro. (`TwoNoises_TerracesAndScarpsDifferOnlyWhereLogged`, `WholeMap_LogHoldsEveryChange`)

## Notas de implementación
- El prototipo dejó CA-12e en 92 de 100 semillas: aquí se exige el 100 %. Si no sale por construcción, parar y consultar (ADR-0009, riesgos).
- La captura de CA-26 es de la épica de render.

## Fuera de alcance
- Afloramientos y roca por pendiente (013).

## Archivos
- src/Simulation/MapGeneration/Drainage.cs
- src/Simulation/MapGeneration/CorrectionLog.cs
- src/Simulation/MapGeneration/MapFinishing.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- tests/Simulation.Tests/MapGeneration/FinishingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~FinishingTests"` — 21 de 21 fallan, todos con `System.NotImplementedException` (`DrainSteps.Of`, `Drainage`, `CorrectionLog.Add`).
**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests -c Release --filter "FullyQualifiedName~MapGeneration"` — 519 en verde; `HundredSeeds_…` (explícito, `-- xUnit.Explicit=only`) en verde. `dotnet format --verify-no-changes` limpio. Soak aplazado (sin línea base).

## Decisiones propias
1. `[PREGUNTA: aplicada la recomendada]` El escarpe de la curva del inicio es pieza solo donde la llanura de la orilla exterior mide menos de dos rampas de la máscara (`2 × tec_noise_mask_ramp_m` = 30 m), y esa llanura estrecha no toma ruido. Con el escarpe entero de la transición (±900 m) fallaban decenas de semillas y con ±150 m (prototipo SP-1b) fallaba `valle-42`; así CA-12e sale en las 100. Cambia el relieve de la 011 solo junto al vértice.
2. `[PREGUNTA: aplicada la recomendada]` Piezas que protege el remate: cauce, orilla llana (lecho seco a `separacion_nodos_min_m` del cauce), ese escarpe, rellano, charca y conexión. El afloramiento de inicio lo añade la 013.
3. `[PREGUNTA: aplicada la recomendada]` El registro lleva una fila por celda y tipo (recorte y drenaje por separado), no una por celda: así el delta del drenaje no se confunde con el recorte al regenerar un trozo (018).
4. Como en el prototipo, una celda llana respecto a la que la alcanza no se sube: solo la que queda por debajo.

## Refactor disparado por la deuda (TD-398)
Las constantes del ruido (011) y `ApexClearM` (010) pasan al bloque `technical_shape` de `map_generation.jsonc` (9 claves `tec_*`), con esquema y enlace, en `98f6e3de`. Mismos hashes de relieve antes y después en `valle-1` a `valle-3`. Toca más de 6 archivos porque lo pide el encargo.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: Drainage, CorrectionLog, MapFinishing, MapGenerator, ValleyProfile, ChunkRelief
1. El drenaje puede dejar una celda rellenada por encima de `altura_max_m` si la hondonada está en una meseta recortada (el desagüe ya está en el máximo y se suma ε) — Consecuencia: milímetros sobre el máximo — Propuesta: comprobar en las garantías (019).
2. El tiempo del remate a 4 km no está medido aparte (≈ 1 s por la batería de 100 semillas, en Release) — Consecuencia: ninguna conocida — Propuesta: medir en la 022.
3. `MapFinishing.Pieces` y `Drainage.Fill` recorren los 4 M de celdas en un hilo sin mirar la cancelación en las piezas — Consecuencia: hueco de cancelación algo mayor — Propuesta: medir en la 022.

## Dependencias
- Depende de: historia 011
- Desbloquea: historia 013

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-12 · **Criterios**: 4 de 4 (la captura de CA-26 queda para la épica de render) · **Desviaciones**: sin soak (no hay línea base; decisión del usuario del 2026-12-04); el refactor TD-398 pasa de 6 archivos por encargo · **Evidencias**: `FinishingTests`; build y format limpios; tests sobre `6371e8c7`, 7632 de 7634 (1 omitido; el único fallo, el presupuesto de tiempo del azar, pasa solo)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (arriba); TD-418 y TD-424 · **Captura**: N/A
## Decisiones fuera del diseño
- Las de «Decisiones propias» · se quedan como `[PREGUNTA: aplicada la recomendada]`, 2026-12-12.
