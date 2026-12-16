# Historia 029: Cauce sin celdas salientes (CA-12d en `valle-94`)

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r25-generacion
> **Versión del manifiesto**: 2026-12-12
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), reglas 2 y 7
**Pruebas**: `pruebas.md` de generación, CA-12a a CA-12d
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D9 (aprobado)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Prohibido: relajar un criterio para que pase.

## Diagnóstico (diente de rejilla, no orilla mala)
En `valle-94`, s = 3268 m: la celda (1441, 1667) queda 13 mm fuera del radio del cauce (1,513 m frente a 1,5) y la (1443, 1667), saliente, 17 mm dentro (1,483). El terreno de la orilla es llano. El rayo perpendicular entra en la saliente por 1,6 mm en x y 0,25 mm en z, y mide el escalón del cauce. La semilla tiene 8 salientes en 3863 celdas de cauce.

## Criterios de aceptación
- [x] CA-12d se cumple en `valle-94` sin cambiar el criterio ni la comprobación.
- [x] Toda celda del cauce tiene al menos dos vecinas ortogonales de cauce (el borde del mapa cuenta).
- [x] La boca de cada rambla usa el mismo predicado (`ChunkRelief.IsInChannel`).

## Archivos
- src/Simulation/MapGeneration/ChunkRelief.cs, DryStreams.cs
- tests/Simulation.Tests/MapGeneration/StaticWaterMapTests.cs, ValleySeeds.cs

## Evidencias
**Fallo inicial**: `Channel_HasNoToothOfOneCell` (dientes en (2403, 2811) y otros) y `valle-94: CA-12d (1): steep bank at (1442, 1666)`.

**Verde final**: batería completa PASS del 2026-12-16 sobre `b12ea44a` (8893 + 1439 tests, `production/informes/baterias/2026-12-16-bateria.md`); módulo `MapGeneration` sobre `a01461c3`: 181/181 (Debug, sin los `HundredSeeds_*`, que son `Explicit`).

## Decisiones propias
1. Se corrige en el generador (el cauce pierde sus celdas salientes) y no en la comprobación. Cambia el conjunto de celdas del cauce, que hidrología usa. `[PREGUNTA: aplicada la recomendada]`

## Dependencias
- Depende de: historia 023
- Desbloquea: historias 015 y 019

## Verde
`dotnet test TheGrass.sln -c Release`: 1119 + 6761 superados, 2 omitidos; build y formato sin warnings. El barrido de 100 semillas no da ningún fallo de CA-12a a CA-12d con datos base ni con las pendientes extremas.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario (sin vista todavía).
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED · Archivos: ChunkRelief, DryStreams, StaticWaterMapTests

Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ChunkRelief, DryStreams, StaticWaterMapTests, ValleySeeds · Pasada del módulo.
1. `ChunkRelief.IsInChannel` cuenta como vecinas las celdas dentro del radio antes de podar (`src/Simulation/MapGeneration/ChunkRelief.cs:99-108`), en una sola pasada: si una de las dos vecinas de una celda es a su vez un diente, la celda se queda con una. El test del invariante solo recorre `valle-1` (`tests/Simulation.Tests/MapGeneration/StaticWaterMapTests.cs:48`). No se ha reproducido — Consecuencia: «toda celda del cauce tiene al menos dos vecinas de cauce» no está garantizado por construcción y podría volver un CA-12d como el de `valle-94` — Propuesta: deuda (disparador: un CA-12d nuevo en el barrido o cambio del ancho de cauce), comprobar el invariante sobre las 100 semillas.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones aceptadas en bloque por el usuario el 2026-12-16; revision retroactiva APPROVED o APPROVED WITH SUGGESTIONS; CA-27 de la 019 resuelto por la 026 (verificado)
