# Historia 009: Limpieza del azar

> **Épica**: azar-determinista (`production/epics/azar-determinista.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/azar-determinista-009-limpieza-del-azar
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), determinismo
**Pruebas**: criterios de ADR-0005 (batería estadística y vectores dorados)
**Requisitos**: TR-determinismo-001, TR-determinismo-002
**ADR**: ADR-0005 — Azar por clave (estado: aprobado)
**Resumen del ADR**: fuente de azar por clave sin estado, con propósitos declarados una sola vez.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation, tests
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: ningún valor tirado cambia.
- Prohibido: cambiar los vectores dorados.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] TD-014: desde fuera de `Simulation` no se puede crear un `RollPurpose` saltándose el registro.
- [ ] TD-044: `RealDraws_WithoutIndex_AreTheFirstRoll` distingue la primera tirada de otra, con varias claves.
- [ ] TD-045: el comentario de la tabla dorada dice que un cambio en los bits de la clave exige ADR.
- [ ] TD-058, TD-059, TD-060: la batería mide los bits bajos, rechaza también la cola baja del ji cuadrado y barre la tercera palabra y pares diagonales.
- [ ] Los vectores dorados no cambian.

## Notas de implementación
- Origen: triaje de deuda del 2026-12-04. Si cerrar el constructor obliga a tocar más archivos, parar y consultar.

## Fuera de alcance
- TD-005 (coste de H): espera a la primera historia de vegetación.

## Archivos
- src/Simulation/Randomness/RollKey.cs
- src/Simulation/Randomness/RollPurposeRegistry.cs
- tests/Simulation.Tests/Randomness/KeyedRandomTests.cs
- tests/Simulation.Tests/Randomness/KeyedDistributionsTests.cs
- tests/Simulation.Tests/Randomness/StatisticalBattery.cs
- tests/Simulation.Tests/Randomness/KeyedRandomStatisticsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/azar-determinista/historia-008-azar-de-mods.md
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
