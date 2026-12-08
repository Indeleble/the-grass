# Historia 011: Uniones compuestas, identificadores estables y límites como causas

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-geometria-011
> **Versión del manifiesto**: 2026-12-08a
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), regla 1
**Pruebas**: `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md`, CU-07, CU-08; criterios de ADR-0016 (validación 2)
**Requisitos**: TR-trazado-003
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D4 y nota del 2026-12-03 (ids `long`)
**Resumen del ADR**: uniones a menos de `union_distancia_min_m` se funden (menor id, nodos conservados); la pieza se identifica por nodo o tramo; ángulo mínimo, ramas máximas y razón de anchos se comprueban en enteros y dan causas estables.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: límites de `data/` en enteros; ids `long`.
- Prohibido: decidir con ángulos de trascendentes.
- Límite: `union_ramas_max`.

## Criterios de aceptación
- [ ] CU-07: dos T a 3 m en lados opuestos, ramas de 4 m, se fusionan en una compuesta de 4 ramas; a 10 m con ramas de 1,5 m quedan separadas; una T y una X a 2 m, compuesta de 5 ramas; dos nodos a menos de `separacion_nodos_min_m` sin enganche dan la causa `separacion_nodos`.
- [ ] CU-08: unión junto a una curva: se aplican los límites con la tangente en el nodo.
- [ ] CA-GEO011-3: reconstruir da los mismos identificadores de pieza; en un plano sin confirmar son provisionales por posición.
- [ ] CA-GEO011-4: exactamente en el límite (ángulo, ramas) se admite; un paso más allá da su causa con parámetros enteros.
- [ ] Determinismo: mismo resultado en cualquier orden de entrada.
- [ ] Rendimiento: sin presupuesto propio.

## Notas de implementación
- Los códigos de causa son los de la especificación; no se inventan.

## Fuera de alcance
- `union_sobre_cruce` y pasarelas: evaluador de caminos.

## Archivos
- src/Simulation/Geometry/JunctionBuilder.cs
- src/Simulation/Geometry/CompoundJunction.cs
- src/Simulation/Geometry/JunctionLimits.cs
- tests/Simulation.Tests/Geometry/CompoundJunctionTests.cs
- tests/Simulation.Tests/Geometry/JunctionShapeTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometry/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~CompoundJunctionTests|FullyQualifiedName~JunctionShapeTests"`
- Tests de `CompoundJunction` y `JunctionLimits`: `System.NotImplementedException` (solo firmas).
- TD-210, `Build_RoadAtAnAngleOnATightCurve_PartitionsOrSaysOverlap`: `r=9989 curve=3000 side=4000 at 51, 10342: The edges ... cross.`
- TD-210, `Build_AnyCurvedJunction_NeverThrowsNorOverlaps`: `The edges ... cross.`
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-010-union-de-un-nodo.md
- Desbloquea: evaluador de caminos

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
