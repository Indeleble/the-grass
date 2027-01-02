# Historia 031: Cancelar a medias la edición de un muro

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 029 y 030-2b)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisión D89.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 9b y 12
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-111
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0004 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-111: con 3 de 10 segmentos subidos, al cancelar quedan 3 a la altura nueva y 7 a la antigua; la reserva que no salió sigue en su acopio de origen y la que iba en camino acaba en el acopio más cercano (regla 12, I2); el balance de piedra cuadra.
- [ ] Un segmento cancelado no deja en el muro nada de la altura pedida: se puede volver a editar.
- [ ] La cancelación es la misma para todas las ediciones; la 032-2, la 033 y la 034-3 añaden su caso (CA-122) como test.

## Archivos
- src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs
- src/Simulation/World/Terraforming/CommittedEarth.cs
- src/Simulation/World/Terraforming/Walls.cs
- tests/Simulation.Tests/World/Terraforming/CancelWorkOrderTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-029-cancelar-deja-los-muros.md, production/stories/terraformacion/historia-030-2b-terminar-la-subida.md
- Desbloquea: 032-2, 033, 034-3 (su CA-122)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
