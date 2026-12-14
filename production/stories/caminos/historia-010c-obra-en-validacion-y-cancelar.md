# Historia 010c: Obra en modo de validación y cancelar

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Bloqueada (espera a la 010b-3)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/caminos-010c-obra-en-validacion-y-cancelar
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Origen**: decisión D72; tercera parte de la 010.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 6 y «Estados y transiciones»
**Pruebas**: `pruebas.md` (en borrador), CA-21, CA-22, CA-54
**Requisitos**: TR-cam-008
**ADR**: ADR-0003 (aprobado); ADR-0016 (aprobado); ADR-0029 (la raíz la monta montaje 019)
**Resumen del ADR**: la cancelación es un comando atómico.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: comando con códec; IDs en inglés.
- Prohibido: deshacer lo hecho al cancelar.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] CA-21: en modo de validación, en cada tramo su encargo de terraformación termina antes que la superficie.
- [ ] CA-22: se retiran las plantas fuera de la huella de la terraformación y suman `horas_retirar_planta` (la planta deja su producto por un puerto: doble mientras no haya vegetación).
- [ ] CA-54: cancelar un plano sin empezar no deja nada; empezado, lo hecho se queda (con un tramo de terraformación terminado como doble de «empezado»).

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada]` Sin `construccion/obras`, la obra es instantánea (modo de validación del ciclo 7).
- Un tramo espera a los anteriores de su camino cuyas celdas comparte: su encargo puede nacer Terminado (revisión de terraformación 014a-1, punto 3).
- `roads.cancel` se declara en `BuildRoadCommands.cs` y su códec en `BuildRoadCodecs.cs`; cancela el encargo por el puerto (014c).
- El puerto de plantas se declara en `RoadWorkProgress.cs`; `RoadFootprints.cs` implementa `IRoadFootprintReader` sobre la red.

## Fuera de alcance
- Editar (011). Obras con colonos. Montaje en la partida (montaje 019).

## Archivos
- src/Simulation/Roads/CancelRoadHandler.cs
- src/Simulation/Roads/BuildRoadCommands.cs
- src/Simulation/Roads/BuildRoadCodecs.cs
- src/Simulation/Roads/RoadWorkProgress.cs (nuevo)
- src/Simulation/Roads/RoadFootprints.cs (nuevo)
- src/Simulation/Roads/RoadNetwork.cs
- tests/Simulation.Tests/Roads/RoadWorkTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-010b-3-construir-el-plano.md (sin hacer; con ella, 010b-1 y 010b-2, sin hacer). Terraformación 014c (`production/stories/terraformacion/historia-014c-cancelar-y-leer-el-encargo-de-un-camino.md`) está implementada (sin cerrar)
- Desbloquea: production/stories/caminos/historia-010d-pasarela-al-construir.md; historia 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
