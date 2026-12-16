# Historia 016b-1: Estado del escalón abierto

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r184-escalones (cadena 016b-1, 016b-2)
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-15

## Contexto
Parte de la historia 016b (ver [índice](historia-016b-cablear-los-cierres.md)): el estado, sin cablear la cancelación.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 12 y regla 14
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-56, CA-76a, CA-76b
**Requisitos**: TR-terra-008, TR-terra-002
**ADR**: ADR-0008 (estado: aprobado); ADR-0006 (estado: aprobado)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el estado entra en el hash canónico.

## Criterios de aceptación
- [ ] CA-56: el escalón abierto es estado de `WorkOrders` (borde y causa), entra en el hash y solo se añade a un encargo en Cerrando.
- [ ] CA-76a: si otra obra cubre una parte de las celdas del escalón, este sigue en las demás; si cubre todas, deja de existir.
- [ ] CA-76b: la consulta da la causa vigente (la calcula quien consulta) sin cambiar el estado ni el hash.
- [ ] El hash de la partida cambia (columna nueva en `WorkOrders`): dicho en el informe; la línea base del soak no se renueva (D18).

## Archivos
- src/Simulation/World/Terraforming/WorkOrders.cs
- src/Simulation/World/Terraforming/OpenSteps.cs
- src/Simulation/World/Terraforming/ClosingBatters.cs (`OpenStep` pasa a público con celdas ordenadas)
- tests/Simulation.Tests/World/Terraforming/OpenStepsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `df6ed227`, 6 de 6 en `OpenStepsTests` fallan con `NotImplementedException` (esqueleto).
**Verde final**: `0f9f7e30`, 6 de 6 en verde y 606 rápidas de Terraforming en verde.

## Revisión de código
Fecha: 2026-12-15 · Veredicto: APPROVED · Archivos: WorkOrders.cs, OpenSteps.cs, ClosingBatters.cs, OpenStepsTests.cs. Sin sugerencias: el estado se escribe en el hash en orden de filas vivas y `TryGetOpenStepAt` no cambia nada.

## Dependencias
- Depende de: 016a.
- Desbloquea: 016b-2.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash de `WorkOrders` cambia por la columna nueva; no se renueva la línea base, D18.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
