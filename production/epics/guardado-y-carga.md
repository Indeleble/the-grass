# Épica: Guardado y carga (contrato y guardado mínimo)
> **Capa**: Base · **Estado**: Lista · **Historias**: 18 (11 hechas, 5 implementadas sin cerrar, 2 listas; contadas en las cabeceras el 2026-12-13, y la 018 de deuda añadida el 2026-12-21) · **Manifiesto**: 2026-12-04c · **Orden**: 7
> **Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada; lo visible va en una épica de Presentación) · **Módulo**: guardado (`TheGrass.Simulation`)

## Visión general
Contrato `ISavableState` (exportar, importar, reconstruir) con test de ida y vuelta, copia en la frontera de paso, formato de cabecera y secciones en bloques verificados sobre un `Stream`, carga que construye un mundo nuevo, IDs ausentes y registro de mods. En el MVP: guardado mínimo en **modo congelado**, parada aceptada (~0,5 s a 4 km) con «Guardando…» antes, y formato sin compatibilidad hasta el vertical slice (nota de ADR-0012 del 2026-12-03). G-2, compresión y parada ≤ 50 ms: vertical slice.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0012 | Contrato de estado, archivo, carga y presupuestos | aprobado |
| ADR-0002 D7, D11 | Hilo, cola del agua y hash | aprobado |
| ADR-0003 D11 | Códecs de comandos | aprobado |
| ADR-0006 D8 | Exportación en orden de id | aprobado |
| ADR-0007 | Hash de `data/` e IDs de texto | aprobado |
| ADR-0021 D4, D8, D9 | ID y versión de mod, gancho `mod:<id>` y huella de contenido | aprobado |

**Formato del MVP** (decisión del usuario, 2026-12-03; nota de ADR-0012 en curso; `docs/30-investigacion/analisis-huecos-guardado-partida.md`, corte B): cabecera, secciones e índice completos (D3, D4, D7), sin compresión ni filtro F (D8, vertical slice); marco fijo de cabecera; `metadatos` con su marco y xxHash64; posiciones absolutas en el índice. Sin el presupuesto de tamaño de archivo hasta el vertical slice.

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-guardado-001 | Semilla más ediciones, mods y hash de `data/` | ✅ ADR-0012 |
| TR-guardado-002 | Frontera de paso con todo para el mismo hash | ✅ ADR-0012 D1, D2 |
| TR-guardado-003 | Política de ID ausente | ✅ ADR-0012 D11 |
| TR-guardado-004 | Tamaño y tiempos | ✅ ADR-0012 |
| TR-guardado-005 | Partida Terminada con su resumen | ✅ ADR-0012 D4 |
| TR-tiempo-014 | Calendario y cola guardados | ✅ ADR-0012 D3, D4, D10 |
| TR-guardado-006 | Guardado mínimo del MVP; qué parte del formato se adelanta | ✅ decidido por el usuario (nota de ADR-0012 en curso) |
| TR-guardado-007 | Carpeta, nombre de archivo y limpieza de temporales | ✅ ADR-0025 (aprobado el 2026-12-06) |
| TR-guardado-008 | Verificación del bloque `metadatos` y su versión | ✅ decidido por el usuario (marco y xxHash64) |
| TR-guardado-010 | Distinguir versión antigua, dañado y más nueva | ✅ decidido por el usuario (marco fijo) |
| TR-guardado-012 | Recarga de datos y mods de código al cargar | ✅ datos (ADR-0012); mods de código, ADR-0021 (vertical slice) |
| TR-mods-006 (parte de estado) | Estado de un mod en el guardado | ✅ ADR-0021 D9 (vertical slice) |

El estado de cada sistema (mapa-005, terra-009, agua-008, veg-006, rec-001, cult-005, ocio-005, ltrans-004, nec-006, trab-007, obras-006, cam-011, clima-005, avisos-004, riego-002, ciclo-006, zonas-006, alm-006, zonas-003, edif-007) se cierra en la épica de su sistema. TR-guardado-009 y 011 son de la épica de Presentación del guardado.

## Historias
| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | [Lector canónico: rechazos](../stories/guardado-y-carga/historia-001-lector-canonico.md) | Lógica | Hecha | 0012, 0002 |
| 002 | [Contrato ISavableState](../stories/guardado-y-carga/historia-002-contrato-isavablestate.md) | Lógica | Hecha | 0012 |
| 003 | [IDs de contenido y ausentes](../stories/guardado-y-carga/historia-003-ids-de-contenido-y-ausentes.md) | Lógica | Hecha | 0012, 0007 |
| 004 | [Continuidad en memoria](../stories/guardado-y-carga/historia-004-continuidad-en-memoria.md) | Integración | Hecha | 0012, 0002, 0003 |
| 005 | [Carga que construye un mundo nuevo](../stories/guardado-y-carga/historia-005-carga-que-construye-un-mundo-nuevo.md) | Integración | Hecha | 0012 |
| 006 | [Cabecera](../stories/guardado-y-carga/historia-006-cabecera.md) | Lógica | Hecha | 0012, 0021 |
| 007 | [Secciones, índice y pie](../stories/guardado-y-carga/historia-007-secciones-indice-y-pie.md) | Lógica | Hecha | 0012 |
| 008 | [Bloques verificados](../stories/guardado-y-carga/historia-008-bloques-verificados.md) | Lógica | Hecha | 0012 |
| 009 | [Temporal y renombrado](../stories/guardado-y-carga/historia-009-escritura-en-temporal-y-renombrado.md) | Integración | Hecha | 0012, 0025 |
| 010 | [Corrupción en archivo](../stories/guardado-y-carga/historia-010-corrupcion-en-archivo.md) | Integración | Hecha | 0012 |
| 011 | [Bloque metadatos](../stories/guardado-y-carga/historia-011-bloque-de-metadatos.md) | Lógica | Hecha | 0012 |
| 012 | [Versiones](../stories/guardado-y-carga/historia-012-versiones-y-migracion.md) | Lógica | Hecha | 0012 |
| 013 | [Marca de partida Terminada](../stories/guardado-y-carga/historia-013-marca-de-partida-terminada.md) | Integración | Hecha | 0012 |
| 014 | [Mods y datos al cargar](../stories/guardado-y-carga/historia-014-mods-y-datos-al-cargar.md) | Integración | Hecha | 0012, 0021 |
| 015 | [Guardado mínimo a disco en SimCli](../stories/guardado-y-carga/historia-015-guardado-minimo-a-disco-en-simcli.md) | Integración | Lista | 0012 |
| 016 | [Gancho de estado de mod](../stories/guardado-y-carga/historia-016-gancho-de-estado-de-mod.md) · vertical slice | Integración | Hecha | 0021, 0012 |
| 017 | [Carpeta de usuario propia y barrido de temporales al arrancar](../stories/guardado-y-carga/historia-017-carpeta-de-usuario-y-barrido-al-arrancar.md) · `Game` | Integración | Hecha | 0025, 0012 |
| 018 | [La cabecera y las secciones se validan enteras](../stories/guardado-y-carga/historia-018-cabecera-y-secciones-se-validan-enteras.md) · deuda (TD-372, 373, 403) | Lógica | Lista | 0012 (antes o junto a la 015) |
| 019 | [Los fallos de mods se guardan con la partida](../stories/guardado-y-carga/historia-019-los-fallos-de-mods-se-guardan.md) · deuda (TD-445) | Integración | Bloqueada (cambia formato y hash: OK del usuario) | 0029, 0012 |

Sin historia (vertical slice o de otra épica): compresión Deflate, 4 hilos y filtro F (D8); guardado en segundo plano G-2 y parada ≤ 50 ms; presupuestos completos de TR-guardado-004 con partida real (validación 6 a 8 de ADR-0012); instantánea del terreno y cambio de generador (D6, validación 9, épica del terreno); lectura del agua al guardar en el hilo principal (épica del agua); lectores de versiones anteriores y guardados de muestra (validación 11); recarga de mods de código (cargador, vertical slice).

## Bloqueos
- Sin bloqueos. La 009 se desbloqueó el 2026-12-06 al aprobarse ADR-0025 (TR-guardado-007 resuelto). Falta crear la historia de `Game` para la carpeta de usuario propia en `project.godot` y el barrido de temporales al arrancar.
- La nota de ADR-0012 con el formato del MVP está en curso: si cambia al aprobarse, se revisan 006 a 008 y 010 a 015.

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Casos de `partida/guardado/pruebas.md` que tocan este módulo y criterios de ADR-0012 verificados (continuidad: N pasos = N/2 + guardar + cargar + N/2)
- /soak-test sin regresiones
