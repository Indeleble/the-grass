# Historia 019: Conectividad por sectores y zonas

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/caminos-019-conectividad
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 8 (islas, tierra firme)
**Pruebas**: criterios de validación de ADR-0014
**Requisitos**: TR-cam-003, TR-cam-007
**ADR**: ADR-0014 — Rutas (aprobado), D5, D8
**Resumen del ADR**: conectividad incremental por sectores; zona de un sitio; «no hay ruta» sin buscar.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: «reconstruido = incremental»; identificadores de zona deterministas.
- Prohibido: recorrer la rejilla entera en un paso normal.
- Límite: presupuesto por paso de D8, en datos.

## Criterios de aceptación
- [ ] La zona de un sitio es la misma que la de otro si y solo si hay camino de pasos entre ellos (comprobado contra un llenado por fuerza bruta).
- [ ] Abrir o cerrar pasos actualiza solo los sectores tocados.
- [ ] La tierra firme es la zona más grande.

## Notas de implementación
- Detalle (tamaño de sector, presupuesto) en ADR-0014 D5 y D8 y en `prototypes/spike-rutas-c` y `-d` (se reescribe).

## Fuera de alcance
- Avisos de islas.

## Archivos
- src/Simulation/Roads/ConnectivitySectors.cs
- src/Simulation/Roads/ConnectivityZones.cs
- src/Simulation/Roads/RouteGridProcess.cs
- tests/Simulation.Tests/Roads/ConnectivityTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-016-rejilla-de-rutas.md
- Desbloquea: historia 020 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
