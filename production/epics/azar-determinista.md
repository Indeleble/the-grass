# Épica: Azar determinista por clave
> **Capa**: Base · **Estado**: Lista · **Historias**: sin crear — `/create-stories azar-determinista` · **Manifiesto**: 2026-12-03c · **Orden**: 2
> **Especificación**: transversal; requisitos de `colonos/atributos-y-habilidades`, `colonos/ciclo-de-vida`, `ecologia/vegetacion`, `mundo/clima` y `partida/inicio-y-fin` (aprobadas) · **Módulo**: azar (`TheGrass.Simulation`)

## Visión general
Fuente única de azar, inmutable e inyectada, sin estado: xxHash64 propio sobre una clave de forma fija e índice con SplitMix64, `Chance` en enteros, elección ponderada en orden fijo, propósitos declarados una sola vez y vectores dorados. La semilla llega a `Simulation` ya normalizada (nota de ADR-0005 del 2026-12-03).

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0005 | Azar por clave sin estado (A-3) | aprobado |
| ADR-0004 | Distribuciones reales sobre `DetMath` | aprobado |
| ADR-0009 D7 | La capa de entrada normaliza la semilla a NFC | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-determinismo-001 | Mundo determinista por semilla, RNG inyectado | ✅ ADR-0005 |
| TR-determinismo-002 | H(semilla, entidad, día, propósito, índice) estable | ✅ ADR-0005 |
| TR-mods-006 (parte de azar) | Azar de mod derivado de la semilla | ✅ ADR-0005 (parcial: la superficie, ADR-0021) |

TR-atrib-002, ciclo-001, veg-004, clima-001 y partida-003 usan esta fuente: sus propósitos y tiradas se cierran en la épica de su sistema.

## Bloqueos
- **Bloqueado (ADR-0021, sin escribir):** el servicio de azar en `ModApi` y su gancho (TR-mods-006).

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Criterios de validación de ADR-0005 verificados con test (vectores dorados, batería estadística si la pide)
- /soak-test sin regresiones si la épica toca la simulación
