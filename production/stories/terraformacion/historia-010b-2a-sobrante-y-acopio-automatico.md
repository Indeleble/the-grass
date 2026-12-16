# Historia 010b-2a: Sobrante de las obras y acopio automático

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r103-tierra
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Origen**: partición de la historia 010b-2 (D54, `production/informes/decisiones-2026-12-12.md`), que venía de la 010b (D52).
**Condición previa**: reclamar `src/Simulation/World/Terraforming/`, `src/Simulation/Resources/` y sus carpetas de tests.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 4, 5 y 11
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-24i, CA-29a, CA-29b, CA-29c, CA-29d, CA-29f, CA-93g (la parte del corte), CA-94g
**Requisitos**: TR-terra-002
**ADR**: ADR-0006, ADR-0008 y ADR-0015 (estado: aprobado); ADR-0003 (estado: aprobado); ADR-0029 (estado: aprobado)
**Resumen del ADR**: el acopio es una entidad con huella y un sitio de recursos; la celda libre más cercana se busca en un índice espacial.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cercanía en línea recta y empate por identificador.
- Prohibido: perder tierra o piedra; dejarla en un acopio con agua.
- Límite: `stockpile_capacity_m3`.
**Comprobado en el código (2026-12-13)**: `ApplySegmentHandler.Apply` descarta los volúmenes que devuelve `editor.Apply`. Ningún código de producción construye aún `ApplySegmentHandler` (solo los tests): su parámetro nuevo no toca la raíz. La tierra pide los atributos `substrate`, `soil`, `organic_matter_pct` y `ph` (`data/resources/resources.jsonc`).

## Criterios de aceptación
- [x] CA-29a: sin acopio se crea uno automático en el punto libre más cercano al centro del tramo, fuera de la huella de todo encargo sin terminar (también el propio), de edificios, de caminos y del agua. — `Automatic_IsAtTheNearestCell…`
- [x] CA-24i: una celda con lámina de 49 mm es libre y una de 50 mm no; una con un montón con agua nunca lo es. — `Automatic_ACellIsFree…, Automatic_NeverOnAWetPile`
- [x] CA-29b, CA-29c: reparto por cercanía; empate por identificador; lo que no cabe, al siguiente o a un automático nuevo. — `Surplus_AtTheSameDistance…, Surplus_WhatDoesNotFit…, Surplus_WithNoOtherWithRoom…, Surplus_OverTheCapacity…`
- [x] CA-93g (corte) y CA-94g: el excedente salta los acopios con agua y los que están en la huella de un encargo sin terminar. — `Surplus_SkipsTheStockpileWithWater, …UnderAnUnfinishedOrder`
- [x] CA-29f: la tierra de la excavación de una acequia (doble de obras hidráulicas) nace como acopio junto al tramo. — `Ditch_ItsEarthIsBorn…`
- [x] CA-29d: el automático vacío y sin reservas desaparece; con una reserva pendiente, no; el del jugador se queda. — `Automatic_DisappearsOnce…` (la del jugador: `Emptied_ThePlayersStockpileStays`)
- [x] Al aplicar un tramo de corte, lo excavado queda en acopios, por sustrato y con suelo o sin él: la cantidad que entra es exactamente la que sale del terreno; la roca entra como piedra. — `Cut_WithoutAStockpile…, Cut_KeepsEarthWithSoil…, Cut_OfRock…, Fill_Leaves…`

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada]` Hasta la 011 los rellenos no retiran tierra de los acopios, así que **todo** lo cortado pasa por un acopio (lo comprometido también espera en él, regla 4).
- `[PREGUNTA: aplicada la recomendada]` El automático nace preparado: su preparación va en las horas del tramo que lo crea (las suma la 010b-2b).
- El reparto se hace antes de dar el encargo por terminado, para que su propia huella siga excluida.
- La celda libre se pide por `INearestFreeCell(origen, condición)`, con un doble en los tests sobre `Indexing/NearestSearch`; huella de encargos y lámina de agua son condiciones de producción. No espera a `recursos-y-materiales/historia-013`.
- Los valores de suelo de la tierra (`organic_matter_pct`, `ph`) llegan por otra interfaz inyectada, con doble: el sistema de suelo no existe.
- Lo excavado es una entrada de recursos y queda anotada en la auditoría (`IResourceAudit`).
- Las interfaces nuevas se declaran en `StockpileSurplus.cs`.

## Fuera de alcance
- Previsión de horas (010b-2b). Reservas y tierra comprometida (011). La parte de CA-93g sobre un encargo cancelado con tierra en camino (015). Afloramientos (013). Vaciar un acopio pisado (026).

## Archivos
- src/Simulation/World/Terraforming/StockpileSurplus.cs (nuevo: reparto y automático)
- src/Simulation/World/Terraforming/StockpilePlacement.cs
- src/Simulation/World/Terraforming/Stockpiles.cs
- src/Simulation/World/Terraforming/StockpileCommands.cs
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- src/Simulation/Resources/StorageSites.cs
- tests/Simulation.Tests/World/Terraforming/StockpileSurplusTests.cs

6 archivos de 6, sin contar el de test. Si no cabe, se para y se consulta.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~World.Terraforming"` con solo firmas: fallan los 15 casos de `StockpileSurplusTests` que esperan material en un acopio (`NotImplementedException`); los 209 anteriores pasan.
**Verde final** (lo rellena /dev-story): rápidas de la solución, 7095 + 1231 pasan antes del último arreglo, y `~Terraforming` 255 pasan después; lentas de `Resources`, 1 pasa; `dotnet format --verify-no-changes` limpio. Lentas de `World`, pasadas tras la 010b-2b: 1 pasa. SimCli no registra ni los acopios ni `apply_segment`: su hash no cambia (sin soak).

## Dependencias
- Depende de: production/stories/terraformacion/historia-010b-1-acopios-del-jugador.md (implementada), production/stories/terraformacion/historia-008-aplicar-tramo-en-validacion.md (implementada) y production/stories/terraformacion/historia-009-balance-de-tierra.md (implementada)
- Desbloquea: historia 010b-2b y las historias 011, 013, 024 y 026 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Desviaciones y decisiones propias
- `[PREGUNTA: aplicada la recomendada]` El automático ocupa una sola celda (como la 010b-1: la huella según la capacidad queda para arquitectura).
- `[PREGUNTA: aplicada la recomendada]` Caminos y montones con agua los dice una interfaz aparte, `IAutomaticStockpileGround`, porque en esas celdas el jugador sí puede colocar un acopio.
- `[PREGUNTA: aplicada la recomendada]` Sin ninguna celda libre en el mapa, el reparto lanza una excepción: no se pierde material en silencio.
- `[PREGUNTA: aplicada la recomendada]` El sistema de suelo dará `organic_matter_pct` y `ph` por `IExcavatedSoil`, preguntado por sustrato tras excavar.
- El doble de `INearestFreeCell` recorre todas las celdas; no usa `Indexing/NearestSearch`, que busca entidades y no celdas.
- `ApplySegmentHandler` recibe 5 parámetros: el test de arquitectura solo deja los accesos de escritura en manejadores.
- Fuera de la lista: `SurplusDoubles.cs` y un ajuste del espía de `ApplySegmentTests.cs` (tests).

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `StockpileSurplus.cs`, `StockpilePlacement.cs`, `Stockpiles.cs`, `StockpileCommands.cs`, `ApplySegmentHandler.cs`, `StorageSites.cs`, tests. Revisión de la propia sesión.
1. Un corte que no mueve nada dividía por cero en el reparto — Consecuencia: la partida caía al terminar el tramo — Propuesta: arreglado (commit `fix(terraformacion-010b-2a)`, con su test antes).
2. Un automático cuyo contenido reservado sale por comandos de recursos no se retira solo (CA-29d) — Consecuencia: queda un acopio vacío en el mapa y su celda cerrada — Propuesta: deuda (disparador: historia de transporte, o la primera que consuma una reserva de un acopio; la misma que el punto 2 de la 010b-1).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
