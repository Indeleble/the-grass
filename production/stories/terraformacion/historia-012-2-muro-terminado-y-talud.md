# Historia 012-2: Muro terminado, apoyo y talud sobre el muro

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 012-1; permisos de la historia 001)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-012-2-muro-terminado-y-talud
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9; F5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-48, CA-51
**Requisitos**: TR-terra-002
**ADR**: ADR-0008 (estado: aprobado), D4 y D9; ADR-0006 (estado: aprobado)
**Resumen del ADR**: el muro terminado sube la cota efectiva de sus celdas, que es la que ve el agua; la subida se escribe a través de `ITerrainEditor`.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la rejilla solo cambia por `ITerrainEditor`; motivos con ID estable.
- Prohibido: deterioro (fuera del MVP).
- Límite: `max_wall_height_m`.

## Criterios de aceptación
- [ ] CA-48: apoyo de muro: casos (a)–(e), con `wall_without_support` y sus excepciones.
- [ ] CA-51: el exceso sobre la altura máxima lleva talud dentro del área en un relleno.

## Notas de implementación
- Parte 2 de 3 de la antigua 012 (D61, 2026-12-13).
- D62 (2026-12-13): un muro terminado cuenta como terreno en sus casillas **hasta su coronación**, por segmento, y **nunca baja la cota**: subida = máximo(0, coronación − superficie), con `TerrainEdit.ObstacleRise`. Si cambia la superficie de una celda con muro, la subida se vuelve a calcular.
- CA-48, excepción «de su lote o de un encargo del mismo camino»: no hay lotes (019) ni encargos de camino (014a). Aquí se prueba la del propio encargo; las otras, cuando existan.
- `[PREGUNTA]` El modo de validación (`ValidationModeExecutor.cs`) no emite tramos `Wall`. Los criterios se prueban enviando `ApplySegmentCommand`; si el modo debe terminar muros, ese archivo es el séptimo y se para y se consulta.

## Fuera de alcance
- Material del muro (012-3); demolición (012b); cancelación (015).

## Archivos
- src/Simulation/World/Terraforming/WallSupport.cs (nuevo)
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs
- src/Simulation/World/Terraforming/TargetSurface.cs
- src/Simulation/World/Terraforming/Batters.cs
- tests/Simulation.Tests/World/Terraforming/WallSupportTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-012-1-muro-en-el-encargo.md
- Desbloquea: historia 012-3 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
