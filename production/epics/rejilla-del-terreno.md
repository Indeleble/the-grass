# Épica: Rejilla del terreno
> **Capa**: Núcleo · **Estado**: Lista · **Historias**: 13 (11 hechas, 2 implementadas sin cerrar; contadas en las cabeceras el 2026-12-13)
> **Especificación**: no tiene propia; la gobiernan `docs/40-decisiones/adr-0008-rejilla-del-terreno.md` y `docs/20-arquitectura/rejilla-del-terreno.md` · **Módulo**: Terreno (`TerrainGrid`, en `src/Simulation`)
> **Manifiesto de control**: 2026-12-08b · Creada el 2026-12-10 por orden del usuario, sin informe de puerta de fase propio.

## Visión general
La rejilla única de 2 m que leen y escriben el terreno, el agua y casi todos los sistemas del mundo: alturas enteras, trozos de 16 × 16 celdas, columna de estratos, capas por celda, aplicación de ediciones en la fase 1 del paso, publicación de las celdas cambiadas y estado exportable (semilla más trozos editados).

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0008 | Rejilla de 2 m, alturas `int32`, trozos comunes, un único dueño, capas dispersas, guardado por trozos editados | aprobado |
| ADR-0004 | Números exactos: sin `float` en el estado | aprobado |
| ADR-0012 | Formato y contrato de guardado | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-mapa-001 | Rejilla compartida agua/terreno, resolución vertical, mapa de 4 a 8 km | ✅ ADR-0008 D1, D2 |
| TR-mapa-011 | Memoria de las capas por celda con presupuesto | ✅ ADR-0008 D9 |
| TR-mapa-005 | Guardado del mapa: semilla más ediciones | ✅ ADR-0008 D10, ADR-0012 |
| TR-terra-005 | Rango y precisión de la altura | ✅ ADR-0008 D2 |
| TR-terra-003 | Volumen exacto de tierra | ✅ ADR-0008 D2 |
| TR-terra-002 | Entidades sobre la rejilla con guardado e invalidación | ✅ ADR-0008 D6 |
| TR-terra-006 | Invalidación al cambiar un tramo | ✅ ADR-0008 D7 |
| TR-terra-010 | Columna de estratos compartida con suelo y minería | ✅ ADR-0008 D3 |

## Historias
| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | Forma de la rejilla e índices | Lógica | Hecha | ADR-0008 |
| 002 | Parámetro del lado del trozo | Datos | Hecha | ADR-0007, ADR-0008 |
| 003 | Capas densas y lectura por trozo | Lógica | Hecha | ADR-0008 |
| 004 | Columna de estratos | Lógica | Hecha | ADR-0008 |
| 005 | Excavar y rellenar con volumen exacto | Lógica | Hecha | ADR-0008, ADR-0003, ADR-0004 |
| 006 | Cambios del paso y versiones por trozo | Integración | Hecha | ADR-0008, ADR-0002 |
| 007 | Subidas de cota y cota efectiva | Lógica | Hecha | ADR-0008 |
| 008 | Canales por cara, ocupación y bloqueo | Lógica | Hecha | ADR-0008, ADR-0020 |
| 009 | Huellas de entidades e índice por trozo | Lógica | Hecha | ADR-0008, ADR-0006, ADR-0015 |
| 010 | Hash de la rejilla | Lógica | Hecha | ADR-0008, ADR-0002 |
| 011 | Guardado por trozos editados | Integración | Hecha | ADR-0012, ADR-0008 |
| 012 | [Las versiones por trozo se guardan](../stories/rejilla-del-terreno/historia-012-versiones-por-trozo-en-el-guardado.md) | Integración | Hecha | ADR-0008, ADR-0012 |
| 013 | [El cierre al paso de los montones se restaura al cargar (S1 de la retro de núcleo; opción B; cierra TD-390)](../stories/rejilla-del-terreno/historia-013-la-ocupacion-no-derivada-entra-en-hash-y-guardado.md) | Lógica | Hecha | ADR-0008, ADR-0012 |
| 014 | [Las subidas de cota se aplican por lotes](../stories/rejilla-del-terreno/historia-014-las-subidas-de-cota-por-lotes.md) | Lógica | Implementada | ADR-0008 |

## Dependencias
- Bucle de pasos, comandos, registro de contenido, guardado y entidades (Base). Desbloquea geometria-compartida 015, recursos 013, generación del mapa y render del terreno.

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done.
- Criterios de validación de ADR-0008 verificados con test.
- /soak-test sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
