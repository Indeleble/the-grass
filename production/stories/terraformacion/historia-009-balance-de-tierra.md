# Historia 009: Volúmenes y balance de tierra (F1, F2)

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-009-balance-de-tierra
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 4 y 7; F1 y F2
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-02c, CA-02d, CA-06 (el balance)
**Requisitos**: TR-terra-003
**ADR**: ADR-0004 (estado: aprobado); ADR-0008 (estado: aprobado), D3
**Resumen del ADR**: volúmenes enteros por sustrato y marca «con suelo», sin error acumulado.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: lo excavado conserva sustrato y suelo.
- Prohibido: coma flotante en volúmenes.
- Límite: ni se crea ni se pierde tierra.

## Criterios de aceptación
- [ ] CA-02c: el volumen cortado es exactamente la suma de F1; CA-02d: dentro de 50 m³ del valor analítico.
- [ ] CA-06: corte 300 y relleno 250 dejan 50; 250 y 250, nada; 249,9 piden 0,1.
- [ ] La roca sale como piedra y no cuenta como tierra.

## Fuera de alcance
- Dónde se guarda el excedente (010) y las reservas (011).
- CA-50b (tierra entre encargos del mismo camino): va en la 014a, que es donde nace el grupo del camino.

## Archivos
- src/Simulation/World/Terraforming/SegmentVolumes.cs
- src/Simulation/World/Terraforming/EarthBalance.cs
- tests/Simulation.Tests/World/Terraforming/EarthBalanceTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-002-trabajo-y-material.md y production/stories/terraformacion/historia-008-aplicar-tramo-en-validacion.md
- Desbloquea: historias 011 y 014a de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
