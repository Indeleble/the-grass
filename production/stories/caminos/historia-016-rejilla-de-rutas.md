# Historia 016: Rejilla de rutas derivada

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/caminos-016-rejilla-de-rutas
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 8
**Pruebas**: criterios de validación de ADR-0014
**Requisitos**: TR-cam-001, TR-cam-007
**ADR**: ADR-0014 — Rutas (aprobado), D3
**Resumen del ADR**: 7 bytes por celda, derivada (ni hash ni guardado); proceso `roads.route_grid` en fase 2 con tres listas de salida.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: «reconstruido = incremental»; listas en orden de celda.
- Prohibido: meterla en el hash.
- Límite: 28 MB a 4 km.

## Criterios de aceptación
- [ ] La rejilla se construye de terreno, red, entidades y bandas de agua, y la actualización incremental da lo mismo que reconstruirla.
- [ ] El paso publica los pasos que dejan de poder darse, los que vuelven y las celdas cambiadas.
- [ ] `RouteGridStep` y `DailyChangeStep` son estado.

## Notas de implementación
- Las bandas de agua llegan por un puerto (doble). Añadir `roads.route_grid` a la lista dorada de procesos.

## Fuera de alcance
- La búsqueda de rutas.

## Archivos
- src/Simulation/Roads/RouteGrid.cs
- src/Simulation/Roads/RouteGridProcess.cs
- src/Simulation/Roads/RouteGridChanges.cs
- tests/Simulation.Tests/Roads/RouteGridTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-010-confirmar-y-construir.md; historia-012-factor-de-velocidad.md; historia-013-transitabilidad-del-paso.md; production/stories/rejilla-del-terreno/historia-006-cambios-del-paso.md
- Desbloquea: historias 019 y 020 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
