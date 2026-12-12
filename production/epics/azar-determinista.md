# Épica: Azar determinista por clave
> **Capa**: Base · **Estado**: Hecha (soak pendiente hasta que exista SimCli) · **Historias**: 10 (10 hechas; contadas en las cabeceras el 2026-12-12) · **Manifiesto**: 2026-12-04c · **Orden**: 2
> **Especificación**: transversal; requisitos de `colonos/atributos-y-habilidades`, `colonos/ciclo-de-vida`, `ecologia/vegetacion`, `mundo/clima` y `partida/inicio-y-fin` (aprobadas) · **Módulo**: azar (`TheGrass.Simulation`)

## Visión general
Fuente única de azar, inmutable e inyectada, sin estado: xxHash64 propio sobre una clave de forma fija e índice con SplitMix64, `Chance` en enteros, elección ponderada en orden fijo, propósitos declarados una sola vez y vectores dorados. La semilla llega a `Simulation` ya normalizada (nota de ADR-0005 del 2026-12-03).

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0005 | Azar por clave sin estado (A-3) | aprobado |
| ADR-0004 | Distribuciones reales sobre `DetMath` | aprobado |
| ADR-0009 D7 | La capa de entrada normaliza la semilla a NFC | aprobado |
| ADR-0021 D1, D7 | `ModApi` define `IModRandom`; `Simulation` la implementa sobre `KeyedRandom` | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-determinismo-001 | Mundo determinista por semilla, RNG inyectado | ✅ ADR-0005 |
| TR-determinismo-002 | H(semilla, entidad, día, propósito, índice) estable | ✅ ADR-0005 |
| TR-mods-006 (parte de azar) | Azar de mod derivado de la semilla | ✅ ADR-0005, ADR-0021 D7 |

TR-atrib-002, ciclo-001, veg-004, clima-001 y partida-003 usan esta fuente: sus propósitos y tiradas se cierran en la épica de su sistema.

## Bloqueos
Sin bloqueos. ADR-0021 (aprobado) deja el servicio de azar en `IModRandom` (historia 008); el gancho de guardado del mod va en guardado-y-carga 016 (vertical slice). La 008 está hecha (carpeta `src/Simulation/Mods/` permitida por el usuario, 2026-12-05) y desbloquea, por su parte, la 009 de esta épica, bucle-y-hash 023 y numeros-exactos 017.

## Historias
| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | [xxHash64 y hash estable de textos](../stories/azar-determinista/historia-001-hash-estable.md) · S | Lógica | Hecha | 0005, 0009 |
| 002 | [`KeyedRandom`: clave e índice](../stories/azar-determinista/historia-002-azar-por-clave.md) · M | Lógica | Hecha | 0005 |
| 003 | [`Below` y `Chance`](../stories/azar-determinista/historia-003-below-y-chance.md) · S | Lógica | Hecha | 0005, 0004 |
| 004 | [Elección ponderada y rechazo](../stories/azar-determinista/historia-004-eleccion-ponderada-y-rechazo.md) · S | Lógica | Hecha | 0005, 0004 |
| 005 | [Propósitos declarados una sola vez](../stories/azar-determinista/historia-005-registro-de-propositos.md) · S | Lógica | Hecha | 0005 |
| 006 | [Batería estadística](../stories/azar-determinista/historia-006-bateria-estadistica.md) · S | Lógica | Hecha | 0005 |
| 007 | [Tiradas reales por clave](../stories/azar-determinista/historia-007-reales-por-clave.md) · S | Lógica | Hecha | 0005, 0004 |
| 008 | [`IModRandom` y su adaptador](../stories/azar-determinista/historia-008-azar-de-mods.md) · S | Integración | Hecha | 0021, 0005 |
| 009 | [Limpieza del azar](../stories/azar-determinista/historia-009-limpieza-del-azar.md) · S · deuda, tras la 008 | Lógica | Hecha | 0005 |
| 010 | [Propósitos sin resolver y coste de H](../stories/azar-determinista/historia-010-deuda-propositos-sin-resolver-y-coste-de-h.md) · S · deuda | Lógica | Hecha | 0005 |

Notas de la división (2026-12-03):
- Carpetas nuevas `src/Simulation/Randomness/` y `tests/Simulation.Tests/Randomness/`: permiso del usuario concedido el 2026-12-04.
- El test de arquitectura (ADR-0005, criterio 8) está en numeros-exactos 006. El criterio 5 (clima) va en la épica de clima y el 9 (hash de SimCli) en la del bucle.
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: Chance con numerador mayor que el denominador y Below(0) lanzan excepción; ADR-0005 no lo dice]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: la forma <sistema>.<propósito>[@n] se valida en el registro de propósitos]`
- Revisión del qa-tester: **NOT ASSESSED** (sesión sin subagentes).

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Criterios de validación de ADR-0005 verificados con test (vectores dorados, batería estadística si la pide)
- /soak-test sin regresiones si la épica toca la simulación
