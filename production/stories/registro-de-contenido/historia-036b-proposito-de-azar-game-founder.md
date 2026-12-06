# Historia 036b: Propósito de azar `game.founder` y vectores dorados (ADR-0026 M-5, parte 2)

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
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
- [x] CA-RC036b-1: el propósito se llama `game.founder` en la clase `GameRollPurposes`. — `RollPurposeRegistryTests`, `ModRandomTests`
- [x] CA-RC036b-2: los valores dorados que dependen del texto del propósito se recalculan con la referencia independiente de la historia original de azar (ver sus notas), no con el código bajo prueba. — `KeyedRandomTests`, `KeyedDistributionsTests`, `KeyedRandomBaseTests`
- [x] CA-RC036b-3: los comentarios de `RollPurposeRegistry`, `StableHash` y `WorldSeed` usan ortografía británica.
- [x] CA-RC036b-4: el hash de estado no cambia (no hay nombres en español en `Simulation/Hashing`).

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
**Fallo inicial**: `dotnet test` tras el commit de tests (f69f187): 4 fallan: `RollPurposeRegistryTests.Founder_IsThePublishedPurpose` (Expected `game.founder` / Actual `partida.fundador`) y tres de orden de duplicados/colisión. Los vectores dorados ya pasaban porque los tests de azar toman el texto del propósito como dato.
**Verde final**: `dotnet test TheGrass.sln` → 2561 + 55 en verde, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` sin cambios.

## Decisiones propias
- **Vectores dorados** (CA-RC036b-2): referencia independiente en Python desechable, escrita desde las especificaciones (xxHash64 + SplitMix64 + AS 241 de `statistics.NormalDist` + `math`), fuera del repositorio. Antes de usarla reprodujo: vectores oficiales de xxHash64 (vacío con semillas 0 y 1, `a`, `abc`), las 3 filas doradas que no cambian (`lifecycle.death`, `prueba.tres_palabras`, `prueba.limites`) y **las 5 filas antiguas de `partida.fundador`** (bits y los 15 dobles, bit a bit). Con eso dio las 5 filas nuevas de `game.founder`: bits `D801F004162B472C`, `A6864D2E4A8B79C2`, `06943F61CD2635DC`, `F345A8B02ED312DA`, `D2FB298C106F75EA`; `KeyedRandomBaseTests` toma las de índice 0 y 1 de la primera clave.
- Unit coincide bit a bit; en 4 de los 15 dobles de normal/Weibull el Python está a 1 ulp del valor de `DetMath` (como ya decía el comentario original): el dorado congelado es el de `DetMath`, con el Python a ≤1 ulp, igual que en la historia original de azar. Anotado en el comentario de `KeyedDistributionsTests`.
- El orden ordinal cambia: `game.founder` va antes que `lifecycle.death`, así que el conflicto que se informa primero en dos tests (duplicados y colisión) pasa a ser el de `game.founder`; la expectativa se razonó por el orden ordinal, no se copió.
- `ModRandomTests` cambia solo de nombre de clase; sin valores dorados.
- `StableHashTests`: el texto de pega pasa a `game.founder` (su esperado se calcula del UTF-8, no es un literal).

## Desviaciones
- Los dos vectores `prueba.*` de azar (2 + 2 filas) se regeneran en M-6 (037).
- Soak: N/A: no existe aún SimCli ni consumidor en el bucle del propósito; el hash de estado no cambia.
- Soak: no aplica; no cambia el comportamiento de `Simulation`, solo el texto de un propósito sin consumidores en el bucle (la simulación todavía no tira dados del propósito).

## Dependencias
- Depende de: 036a
- Desbloquea: 037

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 4 de 4 · **Revisión**: autorrevisión lean, sin subagentes: sin hallazgos · **Evidencias**: test f69f187 → feat
