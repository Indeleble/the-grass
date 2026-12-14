# Historia 012b-2: Ejecutar la demolición de un muro

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-012b-2-ejecutar-la-demolicion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 5 y 9 (demoler)
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-94a, CA-05b
**Requisitos**: TR-terra-002
**ADR**: ADR-0003 (estado: aprobado); ADR-0006 (estado: aprobado); ADR-0008 (estado: aprobado), D4
**Resumen del ADR**: el muro es una entidad que deja de existir al terminar su demolición.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la rejilla solo cambia por sus órdenes de edición.
- Prohibido: constantes de balance en el código.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-94a: al terminar el encargo de demoler un muro de piedra de 10 m y 1,5 m con el lado bajo rellenado, el muro deja de existir y su material va al acopio, con el trabajo de F3.
- [ ] Demoler por segmentos de muro: cada segmento es un tramo y el muro desaparece cuando no le queda ninguno.

## Notas de implementación
- Parte de la 012b (D73 del usuario).
- **No se toca el terreno** (D74): la zanja se queda. Solo se quita la subida de obstáculo de la celda del muro retirado (o se deja la de los muros que queden en ella).
- `ValidationModeExecutor.cs` sirve el tipo de tramo de demolición y `ApplySegmentHandler.cs` lo ejecuta.
- `Walls.cs` retira segmentos, y el muro cuando no le queda ninguno (hoy solo se añaden).
- `StockpileSurplus.cs` deja en el acopio el material de un muro (`Deposit` solo admite volúmenes excavados).
- **La piedra reservada por el muro construido no se duplica.** El tramo de muro terminado conserva su reserva y ese material sigue en su almacén (nada lo consume sin obras). Al demoler se libera la reserva y solo entra en el acopio la parte del material que no estaba reservada. Vale igual para la madera.
- [PREGUNTA: aplicada la recomendada] La parte reservada se libera donde está, sin moverla a un acopio. Con obras, que consumirán la reserva, entra todo el material en el acopio.

## Fuera de alcance
- Retirar muros sin lados al cancelar (015).
- Consumir el material de un muro al construirlo (obras).

## Archivos
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- src/Simulation/World/Terraforming/ValidationModeExecutor.cs
- src/Simulation/World/Terraforming/Walls.cs
- src/Simulation/World/Terraforming/StockpileSurplus.cs
- src/Simulation/World/Terraforming/WallDemolition.cs
- tests/Simulation.Tests/World/Terraforming/WallDemolitionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-012b-1-pedir-la-demolicion.md (**sin hacer**)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
