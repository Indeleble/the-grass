# Historia 008: Aplicar tramos al terreno (modo de validación)

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/terraformacion-008-aplicar-tramo-en-validacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 2, 3, 6 y 11
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-01, CA-03, CA-04, CA-08a, CA-08b, CA-08c, CA-09, CA-30a, CA-77, CA-89
**Requisitos**: TR-terra-006, TR-terra-010
**ADR**: ADR-0008 (estado: aprobado), D3, D5 y D7; ADR-0002 (estado: aprobado), fases del paso; ADR-0029 — raíz de composición (**sin escribir**)
**Resumen del ADR**: un tramo terminado es un comando de la etapa de terreno que excava o rellena con `ITerrainEditor`.
**Versión del ADR**: ver cabecera del ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el tramo cambia entero o nada; celdas en orden canónico.
- Prohibido: escribir la rejilla fuera del comando.
- Límite: el presupuesto de la fase 1 de ADR-0002 (se mide con /perf-profile; no es criterio de esta historia).

## Criterios de aceptación
- [ ] CA-01, CA-04: al terminar, cada celda está a la objetivo y nunca hay una altura intermedia.
- [ ] CA-08a, CA-08b, CA-08c, CA-09: columna de estratos y capa fértil como dice la regla 6.
- [ ] CA-03: sin confirmar no cambia el hash.
- [ ] CA-30a: dos ejecuciones, mismo hash.
- [ ] CA-77: tres tramos que terminan en el mismo paso se aplican por identificador en las 6 órdenes de llegada, con el mismo hash.
- [ ] CA-89: un tramo cuyo trabajo se completa en el paso k cambia la altura en la fase 1 del paso k + 1, y el agua de la fase 2 de ese paso ya la ve (espía de hidrología).

## Notas de implementación
- `ApplySegment.cs` declara el comando del tramo terminado y su `Register`; el códec va aparte. `ValidationModeExecutor` es una etapa de la fase 1: declara su etapa, y registrarla en el bucle real (SimCli y juego) es de ADR-0029.

## Fuera de alcance
- Colonos y obras; balance de tierra (009).

## Archivos
- src/Simulation/World/Terraforming/ApplySegment.cs
- src/Simulation/World/Terraforming/ApplySegmentCodec.cs
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- src/Simulation/World/Terraforming/ValidationModeExecutor.cs
- tests/Simulation.Tests/World/Terraforming/ApplySegmentTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit con rejilla y comandos reales, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-007-confirmar-y-validez.md y production/stories/rejilla-del-terreno/historia-005-excavar-y-rellenar.md
- Desbloquea: historias 009, 013, 014a y 017 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
