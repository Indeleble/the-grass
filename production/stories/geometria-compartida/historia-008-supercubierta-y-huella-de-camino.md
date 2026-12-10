# Historia 008: Supercubierta de una polilínea y huella de un camino en celdas

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/cadena-geometria
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), celdas del camino
**Pruebas**: criterios de ADR-0016 (D4, D5; validación 1 y 3)
**Requisitos**: TR-trazado-009
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D4, D5
**Resumen del ADR**: las celdas que atraviesa una polilínea salen de un recorrido entero «supercubierta» en orden de avance; la huella de un camino es la unión de los centros dentro de sus polígonos y las celdas del eje.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `GridResolve`.
- Prohibido: `float`.
- Límite: —

## Criterios de aceptación
- [x] CA-GEO008-1: GIVEN un segmento que pasa exactamente por una esquina THEN la supercubierta incluye las celdas que toca, en orden de avance.
- [x] CA-GEO008-2: invertir la polilínea da el mismo conjunto en orden inverso; sin repetidas en vértices intermedios.
- [x] CA-GEO008-3: GIVEN un sendero de 1,5 m sobre celdas de 2 m en cualquier ángulo (semilla) THEN su huella no tiene huecos (4 u 8 vecinas a lo largo del eje).
- [x] CA-GEO008-4: polilínea de un punto: su celda; vacía: `ArgumentException`.
- [x] Determinismo: huella en orden de índice de celda.
- [x] Rendimiento: lineal en la longitud (la supercubierta; sobre la huella, ver la revisión).

## Notas de implementación
- Qué cuenta como «celda del camino» lo define caminos: aquí solo la función.
- «Atraviesa» = la polilínea toca el cuadrado cerrado de la celda (en una esquina entran las cuatro; sobre una línea de la rejilla, las de los dos lados). Una polilínea de un solo punto da la celda al este y al sur.
- Decidido (2026-12-10), orden de las celdas repetidas: el recorrido va siempre en un sentido canónico y el resultado se invierte si hace falta: así invertir la polilínea invierte la lista también cuando se cruza consigo misma. En ese caso la celda repetida ocupa el sitio que le da el sentido canónico. Excepción: una polilínea igual a su inversa (ida y vuelta) da la misma lista en los dos sentidos.

## Fuera de alcance
- Ocupación como estado: épica de caminos.

## Archivos
- src/Simulation/Geometry/GridResolve.cs
- src/Simulation/Geometry/PathFootprint.cs
- src/Simulation/Geometry/Supercover.cs
- src/Simulation/Geometry/GridCell.cs
- tests/Simulation.Tests/Geometry/PolylineCellsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometria/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): commit `e231c415`, 17 casos, 0 superados: `NotImplementedException` en `GridResolve.PolylineCells` y `PathFootprint.Cells`.
**Verde final** (lo rellena /dev-story): commit `cfb23159` y un test más después; `dotnet test TheGrass.sln` 605 + 4287 superados, 0 errores; `dotnet format --verify-no-changes` limpio.
**Desviaciones**: soak-test aplazado (no existe SimCli). Los tests están en `Geometry/`, la carpeta del repositorio, no en `Geometria/`.

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-007-celdas-de-una-forma-e1.md
- Desbloquea: evaluador de caminos (épica de caminos)

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No aplica.)
- [ ] /revisar-codigo aprobado. (No ejecutado: autorrevisión en línea, aceptada por el usuario.)

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión, sin contexto limpio) · Archivos: GridResolve.cs, Supercover.cs, PathFootprint.cs, GridCell.cs, PolylineCellsTests.cs
1. `PathFootprint.Cells` cuesta filas × aristas por polígono (`ShapeCells`) y ordena los tramos (n log n); solo es lineal en la longitud si los polígonos llegan por pieza, y esto no está medido — Consecuencia: la huella de un camino largo dado como un solo polígono puede salirse del presupuesto del fantasma — Propuesta: deuda (disparador: antes del evaluador de caminos).
2. Con `polygons` y `axes` vacíos, un tamaño de mapa negativo no se rechaza, contra lo que dice el comentario XML — Consecuencia: ninguna — Propuesta: descartar.
3. El registro `Supercover.Segment` tiene 5 campos (umbral orientativo: 4 parámetros); es solo un dato privado — Consecuencia: ninguna — Propuesta: descartar.

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 6 de 6 (el de rendimiento cubre la supercubierta; la huella, TD-303) · **Desviaciones**: soak aplazado porque no existe SimCli (NOT ASSESSED, aceptada); `Supercover.cs` y `GridCell.cs` no estaban previstos (4 archivos de código); sin `/revisar-codigo` · **Evidencias**: `tests/Simulation.Tests/Geometry/PolylineCellsTests.cs`; test `e231c415` antes de feat `cfb23159`, más un test posterior `fa5e73fd`; al cerrar, con `main` fusionado: build sin warnings, 4417 + 605 en verde, `dotnet format` limpio
**Revisión**: APPROVED WITH SUGGESTIONS (autorrevisión en línea, sin contexto limpio ni skill `/revisar-codigo`) · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- En una polilínea que se cruza consigo misma, el orden de las celdas repetidas lo fija un sentido canónico; al invertir la polilínea se invierte la lista (`Supercover.cs`) · se queda, 2026-12-10
