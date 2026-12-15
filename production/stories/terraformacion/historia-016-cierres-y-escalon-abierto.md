# Historia 016: Taludes de cierre y escalón abierto

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Partida (2026-12-15): índice de [016a](historia-016a-calculo-de-cierres.md), [016b](historia-016b-cablear-los-cierres.md) y [016c](historia-016c-cierre-sobre-un-acopio.md); los criterios de abajo se reparten entre ellas
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/terraformacion-016-cierres-y-escalon-abierto
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 12
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-05d, CA-21b a CA-21f, CA-41, CA-41b, CA-52, CA-56, CA-74, CA-75, CA-76a, CA-76b, CA-76c, CA-93e, CA-93i, CA-94h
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
- [ ] CA-74 y CA-75: los cierres se calculan por identificador de borde, el corte antes que el relleno que espera su tierra, y con las reservas ya devueltas.
- [ ] CA-76a, CA-76b y CA-76c: un escalón cubierto en parte sigue en el resto; la causa consultada es la vigente sin cambiar el estado; 25,00° no es desnivel vertical y 25,01° sí.
- [ ] CA-93e y CA-93i: el borde que se puede cerrar recibe su talud de cierre; con 70 mm de agua en una celda que cortaría, el cierre queda como escalón abierto bajo agua (69 mm, se cierra).
- [ ] CA-94h: un cierre que pisaría un acopio con contenido se encarga con su tramo de vaciado; con agua, queda escalón abierto.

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
- Depende de: production/stories/terraformacion/historia-015-cancelar.md, production/stories/terraformacion/historia-013-roca-y-paredes.md y production/stories/terraformacion/historia-026-vaciar-lo-pisado.md (CA-94h)
- Desbloquea: historias 022, 023 y 025 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
