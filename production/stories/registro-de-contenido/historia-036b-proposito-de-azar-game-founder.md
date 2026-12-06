# Historia 036b: Propósito de azar `game.founder` y vectores dorados (ADR-0026 M-5, parte 2)

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/migracion-ingles
> **Versión del manifiesto**: 2026-12-06
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), el fundador sale de un propósito de azar
**Pruebas**: criterios de ADR-0026 (3) y ADR-0005
**Requisitos**: TR-idioma-001, TR-determinismo-002
**ADR**: ADR-0026 (estado: aprobado); ADR-0005 (estado: aprobado)
**Resumen del ADR**: R5: `partida.fundador` → `game.founder`, `PartidaRollPurposes` → `GameRollPurposes`; comentarios `initialized`/`normalized`/`normalizes` → ortografía británica.
**Versión del ADR**: 2026-12-06
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el hash del propósito sale de su texto; vectores dorados con referencia independiente.
- Prohibido: copiar valores dorados del código bajo prueba; un tipo o espacio de nombres `Game` fuera de `src/Game` (un nombre que empiece por `Game` sí vale).
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-RC036b-1: el propósito se llama `game.founder` en la clase `GameRollPurposes`. — `RollPurposeRegistryTests`, `ModRandomTests`
- [ ] CA-RC036b-2: los valores dorados que dependen del texto del propósito se recalculan con la referencia independiente de la historia original de azar (ver sus notas), no con el código bajo prueba. — `KeyedRandomTests`, `KeyedDistributionsTests`, `KeyedRandomBaseTests`
- [ ] CA-RC036b-3: los comentarios de `RollPurposeRegistry`, `StableHash` y `WorldSeed` usan ortografía británica.
- [ ] CA-RC036b-4: el hash de estado no cambia (no hay nombres en español en `Simulation/Hashing`).

## Notas de implementación
- Mismo mundo imposible entre antes y después para las tiradas de fundadores: aceptado (ADR-0026, «Determinismo y mods»).
- El informe muestra cómo se calcularon los vectores.

## Archivos
- src/Simulation/Randomness/RollPurposeRegistry.cs
- src/Simulation/Randomness/StableHash.cs (comentario)
- src/Simulation/Randomness/WorldSeed.cs (comentario)
- tests/Simulation.Tests/Randomness/ (RollPurposeRegistryTests, KeyedRandomTests, KeyedDistributionsTests, KeyedRandomBaseTests, ModRandomTests)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Decisiones propias
(se rellenan al implementar)

## Desviaciones
- Soak: no aplica; no cambia el comportamiento de `Simulation`, solo el texto de un propósito sin consumidores en el bucle (la simulación todavía no tira dados del propósito).

## Dependencias
- Depende de: 036a
- Desbloquea: 037

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
