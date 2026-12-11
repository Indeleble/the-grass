# Historia 006: Alzado «seguir el terreno»

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/caminos-006-seguir-el-terreno
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 3 y F2
**Pruebas**: `pruebas.md` (en borrador), CA-11, CA-12, CA-13a, CA-13b, CA-36b
**Requisitos**: TR-cam-008
**ADR**: ADR-0016 (aprobado); ADR-0008 (aprobado), D2; ADR-0004
**Resumen del ADR**: alturas en 0,1 mm; muestreo del eje con la geometría compartida; derivados en `double` solo con operaciones exactas.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ITerrainReader`.
- Prohibido: trascendentes en decisiones (la pendiente se compara con una tangente dorada o con `DetMath`).
- Límite: coste proporcional al largo.

## Criterios de aceptación
- [ ] El perfil se muestrea cada separación mínima / 4 y se suaviza sobre `longitud_suavizado_m`.
- [ ] CA-12 y CA-36b: a 15,00° construible, a 15,01° no.
- [ ] CA-11 y CA-13a: el ajuste lateral y longitudinal no pasa de `ajuste_terreno_max_m` (2,74 m sí, 2,76 m no).
- [ ] CA-13b: un nodo impuesto a +0,50 m es construible y a +0,75 m no.

## Notas de implementación
- La parte no construible se marca por partes del tramo, con motivo.

## Fuera de alcance
- 007: rasante fija. Los encargos de terraformación.

## Archivos
- src/Simulation/Roads/TerrainFollowingProfile.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- tests/Simulation.Tests/Roads/TerrainFollowingProfileTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-004-evaluador-nodos-cruces-y-solapes.md; production/stories/geometria-compartida/historia-005-muestreo-de-arcos.md; production/stories/rejilla-del-terreno/historia-003-capas-densas-y-lectura.md
- Desbloquea: historia 010 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
