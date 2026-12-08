# Historia 010: Unión de caminos en un nodo, en forma canónica

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/dev-geometria-010
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), regla 1; `interfaz/herramientas-de-trazado` (aprobada), «Geometría de uniones robusta»
**Pruebas**: `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md`, matriz de uniones (T, X, Y, estrella, lateral, anchos distintos, CU-03, CU-04), invariante I9; criterios de ADR-0016 (validación 2)
**Requisitos**: TR-trazado-003
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D4
**Resumen del ADR**: plataforma con esquinas redondeadas y una tira por rama; todas las piezas comparten una lista de vértices `Mm2`; ramas en orden angular exacto desde el tramo de menor id, contornos antihorarios.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: uniones en forma canónica con lista de vértices compartida.
- Prohibido: huecos o solapes resueltos por tolerancia numérica; `float`.
- Límite: —

## Criterios de aceptación
- [ ] CA-GEO010-1: GIVEN T, X, Y, estrella, lateral y anchos distintos WHEN se construyen THEN la suma de áreas de las piezas = área del contorno, en enteros (I9).
- [ ] CA-GEO010-2: cada arista interior se usa dos veces en sentidos opuestos.
- [ ] CA-GEO010-3: las mismas ramas en cualquier orden dan las mismas piezas y vértices.
- [ ] CA-GEO010-4: menos de 2 ramas o un ancho ≤ 0 lanzan `ArgumentException` (confirmado por el usuario, 2026-12-05).
- [ ] Determinismo: hash de piezas igual en dos construcciones.
- [ ] Rendimiento: forma parte del fantasma (≤ 2 ms, se mide en la herramienta).

## Notas de implementación
- `union_radio_esquina_m` y `union_tangente_max_m` llegan tipados. El prototipo es referencia de casos, no código.

## Fuera de alcance
- Historia 011: compuestas, ids y límites. Historia 012: cota. Camino–acequia: historia 014.

## Archivos
- src/Simulation/Geometry/JunctionBuilder.cs
- src/Simulation/Geometry/JunctionPieces.cs
- src/Simulation/Geometry/SharedVertexList.cs
- tests/Simulation.Tests/Geometry/JunctionCatalog.cs
- tests/Simulation.Tests/Geometry/JunctionShapeTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometry/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
- `dotnet test TheGrass.sln --filter "FullyQualifiedName~JunctionShapeTests"`: **142 fallan, 0 pasan** (`System.NotImplementedException` en `JunctionBuilder.Build` y `FindNarrowAngle`; `AngleReason` vacío).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-002-predicados-exactos.md; production/stories/geometria-compartida/historia-005-muestreo-de-arcos.md
- Desbloquea: historias 011 y 012

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
