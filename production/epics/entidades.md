# Épica: Tablas de entidades
> **Capa**: Base · **Estado**: Lista · **Historias**: sin crear — `/create-stories entidades` · **Manifiesto**: 2026-12-03c · **Orden**: 8
> **Especificación**: transversal; requisitos de colonos, vegetación, edificios, almacenamiento, cultivos y procesos (aprobadas) · **Módulo**: almacenamiento de entidades (`TheGrass.Simulation`)

## Visión general
Mecanismo común de tablas propias: columna `Id` creciente en `long`, columnas anchas y estrechas, tablas de clave natural, bajas con marca y compactación en orden, recorrido por fila, bloques fijos para el paralelismo, índices derivados y exportación canónica. Las tablas concretas las crea cada sistema.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0006 | Tablas propias, sin ECS | aprobado |
| ADR-0002 D6, D11 | Particiones y hash | aprobado |
| ADR-0012 D1 | Exportar e importar desde la primera historia | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-determinismo-005 (orden de colecciones) | Colecciones de orden estable | ✅ ADR-0006 D6, D7 |
| TR-colonos-001 | Cientos de colonos individuales viables | ✅ ADR-0006 |

TR-veg-001, trab-004, atrib-003, ciclo-003, alm-001, cult-001, proc-001 y rec-001 usan este mecanismo y se cierran en la épica de su sistema.

## Bloqueos
- **Bloqueado (ADR-0015, sin escribir):** índices espaciales sobre las tablas (parte de TR-veg-001) e índices de reservas y asignación.
- **Bloqueado (ADR-0021, sin escribir):** mods que cambian puestos u otras tablas.

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Criterios de validación de ADR-0006 verificados (reconstruido = incremental, 1 frente a N hilos)
- /soak-test sin regresiones
