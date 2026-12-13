# Épica: Tablas de entidades
> **Capa**: Base · **Estado**: Lista · **Historias**: 17 (14 hechas, 2 implementadas sin cerrar, 1 bloqueadas; contadas en las cabeceras el 2026-12-13) · **Manifiesto**: 2026-12-07 · **Orden**: 8
> **Especificación**: transversal; requisitos de colonos, vegetación, edificios, almacenamiento, cultivos y procesos (aprobadas) · **Módulo**: almacenamiento de entidades (`TheGrass.Simulation`)

## Visión general
Mecanismo común de tablas propias: columna `Id` creciente en `long`, columnas anchas y estrechas, tablas de clave natural, bajas con marca y compactación en orden, recorrido por fila, bloques fijos para el paralelismo, índices derivados y exportación canónica. Las tablas concretas las crea cada sistema.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0006 | Tablas propias, sin ECS | aprobado |
| ADR-0002 D6, D11 | Particiones y hash | aprobado |
| ADR-0012 D1 | Exportar e importar desde la primera historia | aprobado |
| ADR-0015 D1–D3, D8, D9 | Índice por trozo, índices por clave, tabla de reservas y memoria de trabajo | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-determinismo-005 (orden de colecciones) | Colecciones de orden estable | ✅ ADR-0006 D6, D7 |
| TR-colonos-001 | Cientos de colonos individuales viables | ✅ ADR-0006 |

TR-veg-001, trab-004, atrib-003, ciclo-003, alm-001, cult-001, proc-001 y rec-001 usan este mecanismo y se cierran en la épica de su sistema.

## Bloqueos
- **Sin bloqueos por ADR ([ADR-0015](../../docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md), aprobado el 2026-12-07):** los mecanismos de índices están en la 011 (hecha) y las reservas en la 017, que espera a la 009. La asignación (clases y montículo) es de la épica de trabajo, sin crear.
- `src/Simulation/Indexing/` y `tests/Simulation.Tests/Indexing/`: permiso del usuario concedido el 2026-12-07.
- ADR-0021 (aprobado) no bloquea: un mod no escribe tablas ni adjunta columnas; la 012 fija las reglas de los lectores.

## Historias
| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | [Tabla e identidad](../stories/entidades/historia-001-tabla-e-identidad.md) · M | Lógica | Hecha | 0006 |
| 002 | [Bajas y compactación](../stories/entidades/historia-002-bajas-y-compactacion.md) · S | Lógica | Hecha | 0006 |
| 003 | [Columnas adjuntas](../stories/entidades/historia-003-columnas-adjuntas.md) · M | Lógica | Hecha | 0006 |
| 004 | [Tablas hijas](../stories/entidades/historia-004-tabla-hija.md) · S | Lógica | Hecha | 0006 |
| 005 | [Tablas de clave natural](../stories/entidades/historia-005-tabla-de-clave-natural.md) · S | Lógica | Hecha | 0006 |
| 006 | [Índices derivados](../stories/entidades/historia-006-indices-derivados.md) · S | Lógica | Hecha | 0006 |
| 007 | [Bloques en paralelo](../stories/entidades/historia-007-bloques-en-paralelo.md) · M | Lógica | Hecha | 0006, 0002 |
| 008 | [Exportación canónica](../stories/entidades/historia-008-exportacion-canonica.md) · M | Lógica | Hecha | 0006, 0002, 0012 |
| 009 | [Importación y continuidad](../stories/entidades/historia-009-importacion-y-continuidad.md) · M | Integración | Implementada | 0006, 0012 |
| 010 | [Escala y soak](../stories/entidades/historia-010-escala-y-soak.md) · M | Integración | Implementada | 0006 |
| 011 | [Índice por trozo, índice por clave y memoria de trabajo](../stories/entidades/historia-011-indices-espaciales-y-reservas.md) · M | Lógica | Hecha | 0015, 0006 |
| 012 | [Mods y tablas: reglas de los lectores](../stories/entidades/historia-012-tablas-y-mods.md) · S | Lógica | Hecha | 0021, 0006 |
| 013 | [Robustez de las tablas](../stories/entidades/historia-013-robustez-de-las-tablas.md) · S · deuda, antes de la 005 | Lógica | Hecha | 0006 |
| 014 | [Lectura protegida de las tablas hijas](../stories/entidades/historia-014-lectura-protegida-de-tablas-hijas.md) · S · deuda, antes de que otro sistema lea una tabla hija | Lógica | Hecha | 0006 |
| 015 | [Medición pendiente de las tablas](../stories/entidades/historia-015-deuda-de-medicion-de-las-tablas.md) · S · deuda | Lógica | Hecha | 0006 |
| 016 | [Coste de la compactación](../stories/entidades/historia-016-coste-de-la-compactacion.md) · M · deuda | Lógica | Hecha | 0006 |
| 017 | [Tabla de reservas](../stories/entidades/historia-017-tabla-de-reservas.md) · M | Lógica | Bloqueada (009) | 0015, 0006, 0012 |

La 013, la 005 y la 008 están hechas (2026-12-05).

Notas de la división (2026-12-03):
- La 009 espera al lector canónico (comandos 013) y al contrato `ISavableState` (`production/stories/guardado-y-carga/historia-002-contrato-isavablestate.md`).
- El test de arquitectura «sin ECS» (criterio 9 de ADR-0006) ya está en numeros-exactos 006.
- Carpetas nuevas `src/Simulation/Entities/` y `tests/Simulation.Tests/Entities/`: permiso del usuario concedido el 2026-12-04.
- Las decisiones `[PREGUNTA: aplicada la recomendada …]` están en cada historia. Revisión del qa-tester: **NOT ASSESSED** (sesión sin subagentes).

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Criterios de validación de ADR-0006 verificados (reconstruido = incremental, 1 frente a N hilos)
- /soak-test sin regresiones
