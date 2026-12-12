# Historia 020: Rescate del colono sin salida

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/caminos-020-rescate
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 8 (rescate)
**Pruebas**: `pruebas.md` (en borrador), CA-53a, CA-53b, CA-53e, CA-53f, CA-53g, CA-53h, CA-53i, CA-53n
**Requisitos**: TR-cam-003
**ADR**: ADR-0014 (aprobado); ADR-0002 (aprobado)
**Resumen del ADR**: `roads.rescue` corre al final de la fase 2 y emite una orden que se aplica en la fase 1 siguiente.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: desempate por índice de celda.
- Prohibido: mover al colono en el mismo paso.
- Límite: radio `radio_rescate_max_m`.

## Criterios de aceptación
- [ ] CA-53a y CA-53i: al sitio con salida más cercano de la zona de su destino.
- [ ] CA-53b: con salidas no hay rescate.
- [ ] CA-53f y CA-53g: radio inclusivo; nunca dentro de una pasarela.
- [ ] CA-53n: una orden hacia un sitio que se cierra se descarta.
- [ ] CA-53e: con dos sitios a la misma distancia va al de menor índice de celda (ADR-0014, ya aprobado).
- [ ] CA-53h: el rescate no suma travesía al uso del día.

## Notas de implementación
- Posiciones y destinos de colonos por un puerto (doble de colonos).
- `RescueCommand.cs` declara el comando y su `Register`; `roads.rescue` declara su `ProcessDeclaration` (final de la fase 2). Los dos registros reales son de ADR-0029.

## Fuera de alcance
- El aviso y el reintento diario con aviso (CA-53c, d).

## Archivos
- src/Simulation/Roads/RescueProcess.cs
- src/Simulation/Roads/RescueCommand.cs
- src/Simulation/Roads/RescueCodec.cs
- src/Simulation/Roads/ISettlerPositions.cs
- tests/Simulation.Tests/Roads/RescueTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-019-conectividad-por-sectores.md; historia-014-uso-y-senderos.md (CA-53h)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
