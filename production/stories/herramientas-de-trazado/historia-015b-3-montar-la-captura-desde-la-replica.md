# Historia 015b-3: Montar la captura desde la réplica y declarar la región

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r284-herramientas-015b-3
> **Sesión**: Opus (lectores compartidos con la simulación)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: parte 3 de 3 de la [015b](historia-015b-montar-la-captura-y-poner-precio.md).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 4 y 5
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D7 (copia de los trozos que toca el plano más un margen, reutilizados por versión); ADR-0010 (aprobado) D4 y D8.
**Versión del ADR**: ADR-0016 2026-12-02; ADR-0010 2026-12-01
**Ensamblado**: Presentation · **APIs de Godot**: Ninguna

## Criterios de aceptación
- [x] CA-H015b-2: la captura se monta en el hilo principal con los trozos de relieve, columna, ocupación y bloqueo por canal que toca el plano más el margen, reutiliza los de la captura anterior cuya versión no cambió, toma por referencia la red y los encargos, muros y acopios publicados, y lleva el paso de la publicación de la que sale. — CaptureBuilderTests
- [x] CA-H015b-3: la herramienta declara en `ViewInterest.ToolRegionChunks` los trozos del plano más el margen; sin herramienta abierta, la región queda vacía. — CaptureBuilderTests
- [x] CA-H015b-5: un trozo o un objeto publicado que el plano necesita y aún no ha llegado da error de consulta (validez desconocida), no una evaluación con datos que faltan. — CaptureBuilderTests
- [x] CA-H015b-6 (deuda de la revisión de 014b): GIVEN la región [3], después [] y otra vez [3] antes de la siguiente publicación THEN la captura sigue teniendo la columna, la ocupación y el bloqueo del trozo 3 (la vista los conserva) y no se queda sin coste. — CaptureBuilderTests

## Archivos
Producción: 2, con tope de 5.
- src/Presentation/Tools/CaptureBuilder.cs (nuevo: monta la captura y declara la región)
- src/Presentation/Tools/RegionMirror.cs (nuevo: réplica de columna, ocupación y bloqueo de la región)
- tests/Presentation.Tests/Tools/CaptureBuilderTests.cs (nuevo; no cuenta)

## Fuera de alcance
Lectores y tasación (015a y 015b-2); enganchar la captura a la escena (018b-1); la medida del objetivo de 100 ms (018b-2, en el valle).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~CaptureBuilderTests"` — 8 tests con firmas vacías: «Con error: 8, Superado: 0» por `System.NotImplementedException : The method or operation is not implemented.` en `CaptureBuilder.Declare/Close/Build` (Declare_ThePlanChunks_AddsTheMarginAndKeepsTheRestOfTheInterest, Build_WithEverythingArrived_HoldsTheChunks…, Build_AChunkThePlanNeedsThatHasNotArrived…, Build_TheRegionClosedAndReopened…, etc.). Aserción esperada una vez con cuerpo: p. ej. `Assert.Equal(AroundThePlan, declared.ToolRegionChunks)`.
**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"` — Presentation 1632 y Simulation 8582 (con `ArchitectureTests` en verde tras la lista cerrada) · build sin warnings · `dotnet format --verify-no-changes` OK · `tools/comprobar-premisas.ps1` sin hallazgos. Hash de estado sin cambio (nada montado en la raíz); sin SimCli ni soak.

## Dependencias
- Depende de: 015b-2, 022 y [render 029](../render-del-terreno-y-camara/historia-029-viewmirror-tolera-capas-que-no-replica.md) (las capas de región llegan en la misma publicación que lee el `ViewMirror` del valle); 012 y 014b (hechas). Los tests no esperan a 024; la partida real, sí.
- Desbloquea: 016, 018b-1 y 021b-2.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Archivos reales
Producción: 2 (`src/Presentation/Tools/CaptureBuilder.cs`, `src/Presentation/Tools/RegionMirror.cs`). Tests: `tests/Presentation.Tests/Tools/CaptureBuilderTests.cs` y `tests/Simulation.Tests/ArchitectureTests.cs` (lista cerrada `MountsTheCapture`).

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] `ArchitectureTests.Presentation_ReadsNoWorkingStateOfTheSimulation` impedía a Presentation nombrar `GridShape`, `TerrainChunk`, `ColumnFill` y `TerrainViewLayers`, que la API de 015a (`WorldCapture`, `CapturedChunk`) y las capas publicadas exigen. Se añade la lista cerrada `MountsTheCapture` (valores e ids, uno a uno, como `DrivesTheRunner`) en lugar de una fachada en Preview. La principal debe confirmarlo.
- [PREGUNTA: aplicada la recomendada] La réplica no olvida trozos: al salir un trozo de la región sus datos quedan, para CA-H015b-6. Riesgo: si el trozo cambia mientras está fuera y vuelve a declararse antes de la siguiente publicación, la captura lo ve con el valor viejo hasta que el simulador lo reenvía; no se detecta sin un aviso del simulador.
- `CaptureBuilder` no llama a `SetInterest`: `Declare/Close` devuelven el `ViewInterest` con la región puesta para que lo combine quien posee el interés del valle (`NeedsFullSnapshot` lo fija `ValleyTerrainFeed`); el enganche es 018b-1.
- Margen (`marginChunks`) y profundidad de rellenos (`fillDepths`) son parámetros del constructor: quien monte el builder los lee de `data/`; sin literales en el código.
- La réplica de región lleva su propio `ViewMirror` con su relieve (duplica 4 B por celda); depende de que el valle pida la instantánea completa (render 029).
- Sin caché de `CapturedChunk.Column` (sugerencia de 015a): no se lee en caliente aquí; sin medir no se toca. Test de cruce `AutomaticsFor`/`StockpileSurplus` (sugerencia de 015b-2): queda como propuesta, necesita montones preparados que este archivo de test no monta.

## Revisión de código
Una pasada tras el filtro (`comprobar-premisas` limpio, batería rápida en verde). Veredicto: aprobado.
- Arquitectura: C# puro de Presentation, sin Godot; solo nombra los tipos de la lista cerrada. Sin valores de diseño en el código.
- Determinismo y hilo: se monta en el hilo principal; las capturas son copias inmutables y los objetos publicados se toman por referencia (no agrupados, siguen vivos tras `Release`).
- Cumple CA-H015b-2, 3, 5 y 6 (tests con la réplica alimentada por publicaciones reales de `PublisherRegistry`).
- Sugerencias (no bloquean): (1) `RegionMirror.Copy` copia dos veces cada capa (`ToArray` y la copia del constructor de `CapturedChunk`); medir antes de cambiar. (2) Propagar a 018b-1 el riesgo de datos viejos al reabrir la región. (3) Test de cruce de montones automáticos, pendiente.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria.md (commit c0f6c8e2), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2026-12-19, aprobado por el usuario: bateria completa PASS (22,9 min, 2026-12-19-bateria.md); 017a y 027b quedan Implementada (sin capturas / rueda no probada).
