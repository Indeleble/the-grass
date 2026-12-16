# Historia 026: Sección del canal profundo (C4, D5)

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r34-generacion
> **Versión del manifiesto**: 2026-12-12
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 2 y F4 (V19). La regla 2 ya recoge la sección y V19 está retirada (`production/informes/cambios-de-diseno/impacto-2026-12-12-canal-profundo.md`).
**Pruebas**: `pruebas.md` de generación, CA-07b, CA-12d, CA-12f y CA-27
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D2 y D9 (aprobado)
**Diagnóstico**: `production/informes/revisiones/diagnostico-generacion-garantias-2026-12-12.md`, sección D5
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinismo; la salida que cambia sube `GeneratorVersion`.
- Prohibido: relajar un criterio para que pase.

## Solución aplicada
`[PREGUNTA: aplicada la recomendada — pared de una celda y talud con la pendiente de cruce, la de la regla 2]`
- `BankSection` (en `ChunkRelief.cs`): pared de 0,9 · 2 m · tan(`pendiente_natural_max_grados`) y, desde una celda más allá, talud de 0,9 · tan(`pendiente_orilla_cruce_max_grados`). El mismo en la conexión de la charca.
- La banda protegida del lecho seco se ensancha al talud más la orilla llana.
- Con canal profundo, la boca de la rambla llega a la altura de la pared.
- V19 retirada.

## Criterios de aceptación
- [x] CA-27: con `profundidad_cauce_m` = 1 y `ancho_cauce_m` = 6 los datos se aceptan y se cumplen CA-12d y la función de garantías en las semillas de prueba (se quita el `Skip`). — `Guarantees_HoldWithADeepNarrowChannel`, `…BesideTheMouthsOfTheWadis`, `Load_ADeepNarrowChannel_IsAccepted` (ver reserva en Verde)
- [x] CA-07b y CA-12f se cumplen con el canal profundo.
- [x] Con los datos base el relieve no cambia; `GeneratorVersion` sube (5). — comprobado con los hashes de referencia y la versión 4; el cambio posterior del relieve base es de la 028

## Archivos
- src/Simulation/MapGeneration/ChunkRelief.cs, StartPond.cs, DryStreams.cs, MapFinishing.cs, GeneratedMap.cs
- src/Content/MapGenerationRules.cs
- tests/Simulation.Tests/MapGeneration/ValleyGuaranteeTests.cs, ValleyGuarantees.River.cs, ValleyHashTests.cs; Content/MapGenerationRulesTests.cs

## Fuera de alcance
- El agua asentada (021).

## Evidencias
**Tipo**: Lógica · **Exigido**: test antes que la implementación.

**Fallo inicial** (`dotnet test TheGrass.sln -c Release --filter "FullyQualifiedName~DeepNarrowChannel"`):
- `Load_ADeepNarrowChannel_IsAccepted`: rechazado por V19.
- `Guarantees_HoldWithADeepNarrowChannel`: `valle-1: CA-27 (6597): step of 10000` y `CA-12f (8775): steep earth`.

**Segundo fallo** (barrido): CA-12d en 17 semillas con canal profundo (`valle-3`, `6`, `23`…): el umbral de la boca quedaba bajo la cabeza de la pared. Test `BesideTheMouthsOfTheWadis` en `5a47c503`, arreglo en `648ef5e5`.

**Verde final**: batería completa PASS del 2026-12-16 sobre `b12ea44a` (8893 + 1439 tests, `production/informes/baterias/2026-12-16-bateria.md`); módulo `MapGeneration` sobre `a01461c3`: 181/181 (Debug, sin los `HundredSeeds_*`, que son `Explicit`). El detalle de la sesión original, abajo.

## Verde
- `dotnet test TheGrass.sln -c Release`: 1119 + 6887 superados, 0 omitidos; build y formato sin warnings.
- Barrido de 100 semillas (Release, 51 min, sobre `143dade6`): 7 de 8 pasan (datos base, pendientes 0,0002 y 0,005, drenaje, afloramientos, orillas, hash); el canal profundo fallaba solo CA-12d en 17 semillas. Tras `648ef5e5` esas 17 pasan. **No se ha repetido** sobre las otras 83. El arreglo no toca datos con el canal no profundo.
- **Pasada pendiente hecha** (sesión r49, 2026-12-12, sobre `sesion/r49-montaje`, Release): `HundredSeeds_MeetTheGuaranteesWithADeepNarrowChannel` pasa con las 100 semillas (incluidas las 83 sin verificar): 1 superado, 0 fallos, 838 s. Cierra la reserva de CA-27.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ChunkRelief, StartPond, DryStreams, MapFinishing, MapGenerationRules
1. `BankSection` vive en `ChunkRelief.cs` y lo usan también `DryStreams` y `MapFinishing` — Consecuencia: cuesta encontrar la sección del cauce — Propuesta: deuda (disparador: próximo cambio de la sección), a su propio archivo.
2. El talud de la conexión de la charca no entra en las piezas del remate, solo el del cauce — Consecuencia: con otros datos el drenaje podría retocarlo — Propuesta: deuda (disparador: CA-27 o CA-07b fallando junto a la charca).

Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ChunkRelief, StartPond, DryStreams, MapFinishing, GeneratedMap, MapGenerationRules y sus tests · Pasada del módulo: sin hallazgos nuevos; las sugerencias 1 y 2 siguen vigentes con su disparador (`MapFinishing.cs:43` mide solo la distancia al cauce).

## Dependencias
- Depende de: cambio de la especificación; historias 023 a 025
- Desbloquea: historia 019

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado (con sugerencias).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones aceptadas en bloque por el usuario el 2026-12-16; revision retroactiva APPROVED o APPROVED WITH SUGGESTIONS; CA-27 de la 019 resuelto por la 026 (verificado)
