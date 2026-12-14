# Historia 010b-1: El plano listo para confirmar

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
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
- [ ] La franja de un tramo lleva la rampa `junction_ramp_m` entre la plataforma de la unión y el perfil: en un terreno curvo no queda escalón al borde de la plataforma (ADR-0016 D4).
- [ ] Si la consulta de movimientos de tierra rechaza un tramo, el plano no es construible y el motivo llega a ese tramo con la razón de terraformación (con un doble de `IRoadEarthworksReader`).
- [ ] Si el plano parte un tramo existente y eso deja mal (solape) una unión vecina que no se fusiona con la nueva, el motivo llega a un tramo del plano.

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
- tests/Simulation.Tests/Roads/RoadPlanReadyTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna sin hacer. La production/stories/caminos/historia-010a-plano-con-cotas-y-costes.md está implementada (sin cerrar).
- Desbloquea: production/stories/caminos/historia-010b-3-construir-el-plano.md
- Puede ir a la vez que la 010b-2 (no comparten archivos).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
