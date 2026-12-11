# Historia 016: Taludes de cierre y escalón abierto

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/terraformacion-016-cierres-y-escalon-abierto
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 12
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-05d, CA-21b a CA-21f, CA-41, CA-41b, CA-52, CA-56
**Requisitos**: TR-terra-008, TR-terra-002
**ADR**: ADR-0008 (estado: aprobado); ADR-0006 (estado: aprobado)
**Resumen del ADR**: el escalón abierto es un objeto del mundo con su causa y su borde.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: primero los cierres que cortan, después los que rellenan, por identificador de borde.
- Prohibido: un cierre que espere tierra.
- Límite: Cerrando siempre termina.

## Criterios de aceptación
- [ ] CA-21b a CA-21f: cierres según el lado alto, la roca y el muro.
- [ ] CA-41, CA-41b: cada causa de escalón abierto, y reserva entera al encargar.
- [ ] CA-52, CA-05d: huella de Cerrando y terminación.
- [ ] CA-56: consulta con causa vigente; desaparece cuando una obra quita el desnivel.

## Notas de implementación
- La causa «bajo agua» usa la interfaz de agua; la real es la historia 017.

## Fuera de alcance
- Absorción de bordes por ediciones de camino (caminos).

## Archivos
- src/Simulation/World/Terraforming/ClosingBatters.cs
- src/Simulation/World/Terraforming/OpenSteps.cs
- src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs
- tests/Simulation.Tests/World/Terraforming/ClosingBatterTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-015-cancelar.md y production/stories/terraformacion/historia-013-roca-y-paredes.md
- Desbloquea: historias 022 y 023 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
