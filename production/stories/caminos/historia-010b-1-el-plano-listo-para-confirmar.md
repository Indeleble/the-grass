# Historia 010b-1: El plano listo para confirmar

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/caminos-010b-1-el-plano-listo-para-confirmar
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Origen**: decisiones D72 y D77; pendientes 2 y 4 de la revisión de la 010a y punto 1 de la revisión de la 005.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 6
**Pruebas**: `pruebas.md` (en borrador); ningún CA propio: prepara CA-96 (terraformación), CA-64 y CA-70 de la 010b-3
**Requisitos**: TR-cam-008, TR-trazado-010
**ADR**: ADR-0016 (aprobado), D4, D7 y D8
**Resumen del ADR**: el evaluador es puro; la franja lleva rampa hasta la plataforma y los motivos son estables.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: motivos con código estable en inglés.
- Prohibido: que el evaluador escriba en el estado.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] La franja de un tramo lleva la rampa `junction_ramp_m` entre la plataforma de la unión y el perfil: en un terreno curvo no queda escalón al borde de la plataforma (ADR-0016 D4).
- [x] Si la consulta de movimientos de tierra rechaza un tramo, el plano no es construible y el motivo llega a ese tramo con la razón de terraformación (con un doble de `IRoadEarthworksReader`).
- [x] Si el plano parte un tramo existente y eso deja mal (solape) una unión vecina que no se fusiona con la nueva, el motivo llega a un tramo del plano.

## Notas de implementación
- El código del motivo nuevo va al glosario (lo apunta la sesión principal).
- El área de los cruces contada dos veces en la superficie (revisión de la 010a, punto 1) queda como deuda: necesita el área de la unión y no bloquea construir.
- `RoadPlanEvaluator.cs` ya pasa de 300 líneas: si crece, se parte en el archivo de margen.
- Son 5 archivos, con margen de 1.

## Fuera de alcance
- La red como lector (010b-2) y `roads.build` (010b-3).

## Archivos
- src/Simulation/Roads/RoadPlanSurface.cs
- src/Simulation/Roads/RoadPlanJunctions.cs
- src/Simulation/Roads/TerrainFollowingProfile.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Roads/RoadPlanReasons.cs
- src/Simulation/Roads/RoadPlanRamps.cs (nuevo, el archivo de margen)
- tests/Simulation.Tests/Roads/RoadPlanReadyTests.cs
- tests/Simulation.Tests/Roads/RoadTestWorld.cs (los tramos de prueba que acaban en el mismo punto comparten nodo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): 3 de 3 en rojo (escalón de 305,9 mm al borde de la plataforma; las otras dos, `Buildable` en vez de `NotBuildable`). La del criterio 3 se volvió a comprobar en rojo con el doble de red corregido.
**Verde final** (lo rellena /dev-story): pruebas rápidas en verde (Simulation 7542, Presentation 1303); compilación sin warnings y `dotnet format` sin cambios. Caminos no tiene pruebas lentas. Sin soak (decisión 2026-12-04).

## Dependencias
- Depende de: ninguna sin hacer. La production/stories/caminos/historia-010a-plano-con-cotas-y-costes.md está implementada (sin cerrar).
- Desbloquea: production/stories/caminos/historia-010b-3-construir-el-plano.md
- Puede ir a la vez que la 010b-2 (no comparten archivos).

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `RoadPlanRamps`, `RoadPlanJunctions`, `RoadPlanEvaluator`, `RoadPlanSurface`
1. La pendiente de la rampa no se comprueba contra el máximo del tipo (la especificación no lo pide) — Consecuencia: en terreno muy curvo un plano construible puede tener una rampa más empinada que su tipo — Propuesta: deuda (disparador: la primera vez que se vea en la partida).
2. La consulta a terraformación va sin las celdas de los nodos y con un grupo provisional — Consecuencia: unir un plano a un nodo de un camino en obra puede dar `earthworks_rejected` por solape de encargos — Propuesta: deuda (disparador: 010b-3, al crear encargos).
3. `RoadPlanJunctions` pasa de 300 líneas — Consecuencia: cuesta más de mantener — Propuesta: deuda (disparador: la próxima historia que la amplíe).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
