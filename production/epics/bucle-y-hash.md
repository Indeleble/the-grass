# Épica: Bucle de pasos, tiempo, hash y SimCli
> **Capa**: Base · **Estado**: Lista · **Historias**: sin crear — `/create-stories bucle-y-hash` · **Manifiesto**: 2026-12-03c · **Orden**: 5
> **Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobada) · **Módulo**: tiempo (bucle) (`TheGrass.Simulation`, `tools/SimCli`)

## Visión general
Paso de 60 s y calendario en enteros, fases fijas, descriptores de proceso con orden topológico, pasos diarios y diferidos, particiones fijas, ejecutor en línea y en hilo propio, contrato de hash (`IHashableState`) y `tools/SimCli`. El planificador de velocidades y pausa vive en `Presentation` (ADR-0002 D8). Se parte en varias historias: reloj, ordenador topológico, ejecutor, hash.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0002 | Bucle, fases, orden, hilos y hash | aprobado |
| ADR-0004 | Tiempo exacto y reducciones en orden fijo | aprobado |
| ADR-0003 | Fase 1 de comandos | aprobado |
| ADR-0001 | Alcance del hash por solver (nota) y subfases del agua | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-tiempo-001 | Paso fijo, mismo resultado a cualquier velocidad | ✅ ADR-0002 D1 |
| TR-tiempo-004 | Paso diario pesado | ✅ ADR-0002 D6, D7 |
| TR-tiempo-005 | Tasas de varios días naturales | ✅ ADR-0002 D5 |
| TR-tiempo-006 | Quién ejecuta los pasos y la pausa | ✅ ADR-0002 D8 |
| TR-tiempo-008 | Orden de la fase 3 | ✅ ADR-0002 D4 |
| TR-tiempo-010 | Latencia acotada en todas las velocidades | ✅ ADR-0002 D9 |
| TR-tiempo-011 | Modo adaptativo sin escribir la simulación | ✅ ADR-0002 D8 |
| TR-tiempo-012 | Seis fases y garantía de escritura propia | ✅ ADR-0002 D2, D3 |
| TR-tiempo-013 | Orden parcial, desempate estable y error de ciclo | ✅ ADR-0002 D4 |
| TR-tiempo-015 | Pausa y velocidades; franjas a 1x | ✅ ADR-0002 D8 |
| TR-tiempo-016 (mecanismo) | Interpolación entre pasos | ✅ ADR-0002 D7, D9 |
| TR-determinismo-005 (particiones) | Mismo resultado con 1 y N hilos | ✅ ADR-0002 D6 |
| TR-determinismo-006 | Hash por tiempo de mundo | ✅ ADR-0002 D11 |

Los órdenes concretos y costes de cada sistema (suelo-003, veg-003, veg-005, trab-003, ciclo-005, ocio-004, ltrans-006, obras-005, edif-004, zonas-007, nec-001, clima-004, agua-021, camara-005, recur-003) se cierran en la épica de su sistema. La fase 6 (avisos, ADR-0022) es de la épica de avisos del Núcleo; aquí solo el hueco.

## Bloqueos
- **Bloqueado (ADR-0021, sin escribir):** suscriptores de mod en la fase 4 a través de `ModApi` (la fase y su orden por ID sí se construyen, con suscriptores falsos).
- **No bloquea, pero queda sin medir hasta SP-6 y ADR-0014/0015:** coste por paso con rutas y asignación reales.
- **Permiso del usuario:** `tools/SimCli`, `src/Presentation` y `tests/Presentation.Tests` son nuevos.

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Casos de `partida/tiempo/pruebas.md` que tocan este módulo verificados; criterios de ADR-0002
- Doble ejecución, 1 frente a N hilos y en línea frente a hilo propio con el mismo hash
- /soak-test sin regresiones
