# Historia 012b-2: Ejecutar la demolición de un muro

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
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
**Fallo inicial** (lo rellena /dev-story): 6 de 21 tests en rojo: el muro no se retira, no entra material y la celda conserva su subida.
**Verde final** (lo rellena /dev-story): `World.Terraforming`, `Resources` y `Architecture` 1220/1220; formato sin cambios. Sin soak (cierre-sin-soak).

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ApplySegmentHandler, ValidationModeExecutor, Walls, StockpileSurplus, WallDemolition
1. Se puede confirmar un segundo muro sobre la celda de uno terminado (comportamiento anterior a esta historia); con dos secciones de igual celda y coronación, el tramo de demolición (que se identifica por ambas) puede retirar la del otro muro — Consecuencia: se quita un muro que el jugador no pidió y, si el material difiere, entra el que no es — Propuesta: deuda (disparador: decidir si un segundo muro en la misma celda es válido)
2. La previsión de horas de preparación de acopios automáticos solo cuenta los cortes, no el material del muro — Consecuencia: un acopio nuevo para ese material no suma trabajo — Propuesta: deuda (disparador: historia de obras)

## Dependencias
- Depende de: production/stories/terraformacion/historia-012b-1-pedir-la-demolicion.md (**sin hacer**)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
