# Épica: Bucle de pasos, tiempo, hash y SimCli
> **Capa**: Base · **Estado**: Lista · **Historias**: 30 (17 hechas, 9 implementadas sin cerrar, 1 en curso, 3 listas; contadas en las cabeceras el 2026-12-13, y las 029 y 030 de deuda añadidas el 2026-12-21) · **Manifiesto**: 2026-12-07 · **Orden**: 5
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
| ADR-0021 | Anfitrión de mods en la fase 4, aislamiento y presupuesto de operaciones | aprobado |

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
- Sin bloqueos por ADR-0021 (aprobado): el anfitrión y los mods de prueba van en el MVP (023 y 024); el presupuesto de operaciones, en el vertical slice (025).
- **No bloquea, pero queda sin medir** (ADR-0014 y 0015 aprobados el 2026-12-07, con reparto provisional del paso): coste por paso con rutas y asignación reales.
- **Permiso del usuario:** `tools/SimCli`, `src/Presentation` y `tests/Presentation.Tests` son nuevos.

## Historias
| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | [Escritor canónico y hash por sistema](../stories/bucle-y-hash/historia-001-escritor-canonico-y-hash.md) · M | Lógica | Hecha | 0002, 0004 |
| 002 | [Reloj y calendario en enteros](../stories/bucle-y-hash/historia-002-reloj-y-calendario.md) · M | Lógica | Hecha | 0002, 0004 |
| 003 | [Días naturales y factor de calendario](../stories/bucle-y-hash/historia-003-dias-naturales-y-factor.md) · S | Lógica | Hecha | 0002, 0004 |
| 004 | [Datos de tiempo del mundo](../stories/bucle-y-hash/historia-004-datos-de-tiempo-del-mundo.md) · M | Datos | Hecha | 0002, 0007 |
| 005 | [Descriptores y orden de procesos](../stories/bucle-y-hash/historia-005-orden-de-procesos.md) · M | Lógica | Hecha | 0002 |
| 006 | [Fases del paso](../stories/bucle-y-hash/historia-006-fases-del-paso.md) · M | Integración | Hecha | 0002, 0003 |
| 007 | [Anuncios y fase del reloj](../stories/bucle-y-hash/historia-007-anuncios-y-fase-del-reloj.md) · S | Lógica | Hecha | 0002 |
| 008 | [Suscriptores externos](../stories/bucle-y-hash/historia-008-suscriptores-externos.md) · S | Integración | Hecha | 0002, 0003 |
| 009 | [Pasos diarios y diferidos](../stories/bucle-y-hash/historia-009-pasos-diarios-y-diferidos.md) · M | Lógica | Hecha | 0002 |
| 010 | [Particiones fijas](../stories/bucle-y-hash/historia-010-particiones-fijas.md) · M | Lógica | Hecha | 0002, 0004 |
| 011 | [Hash del mundo y ejecutor en línea](../stories/bucle-y-hash/historia-011-hash-del-mundo-y-ejecutor-en-linea.md) · M | Integración | Hecha | 0002 |
| 012 | [`tools/SimCli` mínimo](../stories/bucle-y-hash/historia-012-simcli.md) · M | Integración | Hecha | 0002, 0007, 0009, 0011 |
| 013 | [Ejecutor en hilo propio](../stories/bucle-y-hash/historia-013-ejecutor-en-hilo-propio.md) · M | Integración | Hecha | 0002 |
| 014 | [Duraciones reales y franjas](../stories/bucle-y-hash/historia-014-duraciones-reales-y-franjas.md) · M | Lógica | Hecha | 0002, 0011 |
| 015 | [Validación de franjas y velocidades](../stories/bucle-y-hash/historia-015-validacion-de-franjas-y-velocidades.md) · M | Datos | Hecha | 0002, 0007, 0011 |
| 016 | [Estados, pausa y velocidades](../stories/bucle-y-hash/historia-016-estados-pausa-y-velocidades.md) · M | Lógica | Hecha | 0002 |
| 017 | [Reloj de pasos, tope y atraso](../stories/bucle-y-hash/historia-017-reloj-de-pasos-y-tope.md) · L | Integración | Hecha | 0002 |
| 018 | [Pausa automática y enfriamiento](../stories/bucle-y-hash/historia-018-pausa-automatica.md) · M | Lógica | Hecha | 0002, 0022 |
| 019 | [Guarda contra el reflejo](../stories/bucle-y-hash/historia-019-guarda-contra-el-reflejo.md) · M | Lógica | Hecha | 0002 |
| 020 | [Velocidad real](../stories/bucle-y-hash/historia-020-velocidad-real.md) · M | Lógica | Hecha | 0002 |
| 021 | [Tramos largos e interpolación](../stories/bucle-y-hash/historia-021-tramos-largos-e-interpolacion.md) · M | Lógica | Hecha | 0002 |
| 022 | [La velocidad no cambia el resultado](../stories/bucle-y-hash/historia-022-la-velocidad-no-cambia-el-resultado.md) · M | Integración | Hecha | 0002 |
| 023 | [Anfitrión de mods: contratos y fase 4](../stories/bucle-y-hash/historia-023-suscriptores-de-mod.md) · M | Integración | Hecha | 0021, 0002 |
| 024 | [Mods de prueba y `fallo_de_mod`](../stories/bucle-y-hash/historia-024-mods-de-prueba-y-fallo.md) · M | Integración | Hecha | 0021 |
| 025 | [Presupuesto de operaciones y observador](../stories/bucle-y-hash/historia-025-presupuesto-de-operaciones.md) · M · vertical slice | Integración | Lista | 0021 |
| 026 | [Deuda del orden de procesos](../stories/bucle-y-hash/historia-026-deuda-del-orden-de-procesos.md) · S · deuda, antes de la 006 | Lógica | Hecha | 0002 |
| 027 | [Deuda del calendario](../stories/bucle-y-hash/historia-027-deuda-del-calendario.md) · S · deuda, antes de la 004 | Lógica | Hecha | 0002, 0004 |
| 028 | [Lista dorada con rutas e índices](../stories/bucle-y-hash/historia-028-lista-dorada-con-rutas-e-indices.md) · S | Lógica | Hecha | 0002, 0014, 0015 |
| 029 | [Ningún sistema con estado queda fuera del hash](../stories/bucle-y-hash/historia-029-ningun-sistema-con-estado-queda-fuera-del-hash.md) · M · deuda (TD-331) | Lógica | Lista | 0002, 0004 |
| 030 | [La semilla y el paso del mundo entran en el hash](../stories/bucle-y-hash/historia-030-semilla-y-paso-del-mundo-en-el-hash.md) · M · deuda (TD-332; cambia el hash del día 1: exige OK del usuario) | Lógica | Lista | 0002, 0004, 029 |

Notas de la división (2026-12-03):
- La numeración no es el orden estricto: la 001 va pronto (la esperan comandos 012 y 013); la 011 espera a comandos 013.
- Permiso del usuario, concedido el 2026-12-04: `src/Simulation/Hashing/` y `tests/Simulation.Tests/Hashing/`.
- Permiso del usuario, concedido el 2026-12-04: `src/Simulation/Time/` y `tests/Simulation.Tests/Time/`.
- Permiso del usuario, concedido el 2026-12-04: `src/Simulation/Loop/` y `tests/Simulation.Tests/Loop/`.
- Permiso del usuario, no concedido: `data/partida/tiempo/`, `tools/SimCli`, `src/Presentation`, `tests/Presentation.Tests`, `src/Simulation/Mods/` y `tests/TestMods/`.
- Sin historia: asentamiento (CA-03, CA-04, CA-04b: estado-de-la-partida), guardado del calendario (CA-36 a CA-38: guardado-y-carga), capturas e interfaz (CA-14, CA-60), coste por fotograma en Game (criterios 7 y 8 de ADR-0002) y hash entre equipos (criterio 9).
- Las decisiones `[PREGUNTA: aplicada la recomendada …]` están en cada historia. Revisión del qa-tester: **NOT ASSESSED** (sesión sin subagentes).

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Casos de `partida/tiempo/pruebas.md` que tocan este módulo verificados; criterios de ADR-0002
- Doble ejecución, 1 frente a N hilos y en línea frente a hilo propio con el mismo hash
- /soak-test sin regresiones
