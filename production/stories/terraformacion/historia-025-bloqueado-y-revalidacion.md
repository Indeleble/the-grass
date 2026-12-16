# Historia 025: Bloqueado y revalidación

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/terraformacion-025-bloqueado
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), «Estados y transiciones» (Bloqueado) y regla 12
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-65a, CA-65b, CA-65c, CA-65d, CA-65e, CA-65f, CA-65g, CA-65h, CA-65i, CA-65j
**Requisitos**: TR-terra-002, TR-terra-006
**ADR**: ADR-0003 (estado: aprobado); ADR-0006 (estado: aprobado); ADR-0008 (estado: aprobado)
**Resumen del ADR**: el estado del encargo es de terraformación; se revalida con la misma validación que al confirmar.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: revalidar solo los encargos con huella en las celdas cambiadas.
- Prohibido: recorrer todos los encargos en cada paso.
- Límite: proporcional a los encargos tocados.

## Criterios de aceptación
- [ ] CA-65a y CA-65d: un encargo que deja de ser construible (resto de un camino partido, talud que ya no aterriza tras una obra ajena), sin empezar o en obra, pasa a Bloqueado, guarda el estado del que venía y lleva su marca (el aviso es de la épica de avisos).
- [ ] CA-65b, CA-65e y CA-65f: se revalida cada vez que termina o se cancela (tras Cerrando) un encargo con huella en sus celdas; si ya es construible vuelve al estado del que venía en ese paso; si no, sigue Bloqueado.
- [ ] CA-65g: una pasarela sin empezar cuyo terreno bajo el tablero sube por encima de él queda Bloqueada (105,01 m sí, 104,99 m no).
- [ ] CA-65h y CA-65i: Bloqueado, obras no asigna colonos a sus tramos y lo reservado se mantiene; al volver, sus tramos se recalculan con el terreno actual y lo sobrante vuelve a su origen.
- [ ] CA-65c: cancelar un Bloqueado sin empezar lo deja Cancelado sin nada; empezado, pasa a Cerrando con sus cierres.
- [ ] CA-65j: el mismo comportamiento si lo bloquea un comando de un mod.

## Notas de implementación
- La pasarela y el camino partido llegan por los puertos de la 014a y la 014b (dobles en los tests).
- Obras es un doble que da trabajo y lee si un tramo puede recibir colonos.

## Fuera de alcance
- El aviso (épica de avisos) y la marca en la vista (render).

## Archivos
- src/Simulation/World/Terraforming/BlockedWorkOrders.cs
- src/Simulation/World/Terraforming/WorkOrders.cs
- src/Simulation/World/Terraforming/Segments.cs
- src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs
- tests/Simulation.Tests/World/Terraforming/BlockedWorkOrderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-016-cierres-y-escalon-abierto.md, production/stories/terraformacion/historia-014a-encargos-de-un-camino.md y las historias 014b-3 y 014b-4 (la 014b es ahora un índice partido en 014b-1 a 014b-4; la 025 se hace cargo de la revalidación de CA-50e, [PREGUNTA: aplicada la recomendada; ver el informe de r199])
- Desbloquea: historia 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
