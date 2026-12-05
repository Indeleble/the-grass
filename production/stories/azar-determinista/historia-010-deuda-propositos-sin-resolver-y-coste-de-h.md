# Historia 010: Propósitos sin resolver y coste de H

> **Épica**: azar-determinista (`production/epics/azar-determinista.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-azar-010
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), determinismo
**Pruebas**: criterios de ADR-0005 (vectores dorados)
**Requisitos**: TR-determinismo-001, TR-determinismo-002
**ADR**: ADR-0005 — Azar por clave (estado: aprobado)
**Resumen del ADR**: azar por clave sin estado, con propósitos declarados una vez; muchas tiradas de un sujeto cuestan una sola H.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: ningún valor tirado cambia.
- Prohibido: cambiar los vectores dorados.
- Límite: medir y anotar el coste de 10⁷ tiradas antes y después.

## Criterios de aceptación
- [ ] TD-110: tirar con `default(RollPurpose)` (hash 0) lanza excepción en vez de dar valores.
- [ ] TD-005: un llamante puede obtener la base de una clave una vez y sacar de ella varias tiradas, con los mismos valores que hoy.
- [ ] Los vectores dorados no cambian.
- [ ] Rendimiento: coste anotado de 10⁷ tiradas, con y sin base reutilizada, y del control del hash 0.

## Notas de implementación
- Origen: revisiones de azar-determinista 002 y 009; adelantada el 2026-12-05 (decisión del usuario: centrarse en la deuda).

## Fuera de alcance
- El esquema de ADR-0005 (documento aprobado).

## Archivos
- src/Simulation/Randomness/KeyedRandom.cs
- src/Simulation/Randomness/RollKey.cs
- tests/Simulation.Tests/Randomness/KeyedRandomTests.cs
- tests/Simulation.Tests/Randomness/KeyedRandomBaseTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Randomness/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~KeyedRandomBaseTests|FullyQualifiedName~UnresolvedPurpose" --logger "console;verbosity=minimal"` (solo firmas: `RollBase` y `BaseOf`):
- `KeyedRandomTests.{Bits,Below,Chance,Unit}_OfAnUnresolvedPurpose_Throws`: `Assert.Throws() Failure: No exception was thrown · Expected: typeof(System.ArgumentException)`.
- `KeyedRandomBaseTests.BaseOf_*` y `OneBase_*`: `System.NotImplementedException` en `KeyedRandom.BaseOf`.
- `KeyedRandomBaseTests.DefaultBase_*_Throws`: `Expected: typeof(System.InvalidOperationException) · Actual: typeof(System.NotImplementedException)`.
- `Con error: 23, Superado: 0, Total: 23`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/azar-determinista/historia-009-limpieza-del-azar.md
- Desbloquea: la primera historia que tire azar desde un sistema

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
