# Historia 007: Celdas de una forma (E1) por tramos de fila

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-geometria-007
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md` (estado: aprobado), resolución a celdas
**Pruebas**: `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas-extension.md`, CE-43 (parte de celdas); criterios de ADR-0016 (D5)
**Requisitos**: TR-trazado-009
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D5; ADR-0008 (D1, aprobado)
**Resumen del ADR**: una celda entra si su centro (2000·x + 1000, 2000·y + 1000) está dentro, con borde semiabierto; la salida son tramos de fila ordenados.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: formas a celdas solo con `GridResolve`.
- Prohibido: reimplementar la resolución fuera.
- Límite: —

## Criterios de aceptación
- [ ] CE-43 (parte de dominio): GIVEN un triángulo con un vértice en una celda THEN las celdas son las que tienen el centro dentro; una forma sin ninguna celda da una lista vacía.
- [ ] CA-GEO007-1: GIVEN un centro justo en un borde izquierdo o superior THEN entra; en uno derecho o inferior, no.
- [ ] CA-GEO007-2: GIVEN formas adyacentes al azar (semilla) que comparten bordes THEN ninguna celda está en dos ni falta ninguna de la unión.
- [ ] CA-GEO007-3: la salida va ordenada por (fila, x inicial) sin solapes; forma menor que una celda sin centros dentro: lista vacía.
- [ ] CA-GEO007-4: menos de 3 vértices lanza `ArgumentException`; lo que cae fuera del mapa se recorta (confirmado por el usuario, 2026-12-05).
- [ ] Determinismo: mismo polígono desde cualquier vértice inicial y sentido, mismas celdas.
- [ ] Rendimiento: lineal en filas por aristas.

## Notas de implementación
- La celda de 2 m es la de ADR-0008 D1; constante de rejilla compartida, no literal repetido.
- La selección de caras o celdas de los casos de pruebas-extension que dependan de acequias queda fuera.

## Fuera de alcance
- Historia 008: celdas de una polilínea. Historia 014: caras.

## Archivos
- src/Simulation/Geometry/GridResolve.cs
- src/Simulation/Geometry/CellRowRun.cs
- tests/Simulation.Tests/Geometry/ShapeCellsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometry/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~ShapeCellsTests`, con `GridResolve.ShapeCells` solo firmada. Fallan los tests nuevos por la razón esperada:
- `Triangle_WithAVertexInsideACell_...`, `CentreOnAWestOrNorthEdge_...`, `Runs_...`: `System.NotImplementedException : The method or operation is not implemented.`
- `NegativeMapSize_Throws`: `Expected: typeof(System.ArgumentOutOfRangeException)  Actual: typeof(System.NotImplementedException)`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-002-predicados-exactos.md
- Desbloquea: historia 008; comandos de zona

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
