# Épica: Guardado y carga (contrato y guardado mínimo)
> **Capa**: Base · **Estado**: Lista · **Historias**: 36 (16 hechas, 3 listas, 17 bloqueadas; contadas en las cabeceras el 2027-01-02) · **Manifiesto**: 2026-12-04c · **Orden**: 7
> **Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada; lo visible, historias 026 a 036) · **Módulo**: guardado (`TheGrass.Simulation`)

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

El estado de cada sistema (mapa-005, terra-009, agua-008, veg-006, rec-001, cult-005, ocio-005, ltrans-004, nec-006, trab-007, obras-006, cam-011, clima-005, avisos-004, riego-002, ciclo-006, zonas-006, alm-006, zonas-003, edif-007) se cierra en la épica de su sistema. TR-guardado-009 (027 y 028) y 011 (024) se cierran aquí: no se creó épica de Presentación aparte (2027-01-02).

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
| 015 | [Guardado mínimo a disco en SimCli](../stories/guardado-y-carga/historia-015-guardado-minimo-a-disco-en-simcli.md) | Integración | Bloqueada (022, 023) | 0012 |
| 016 | [Gancho de estado de mod](../stories/guardado-y-carga/historia-016-gancho-de-estado-de-mod.md) · vertical slice | Integración | Hecha | 0021, 0012 |
| 017 | [Carpeta de usuario propia y barrido de temporales al arrancar](../stories/guardado-y-carga/historia-017-carpeta-de-usuario-y-barrido-al-arrancar.md) · `Game` | Integración | Hecha | 0025, 0012 |
| 018 | [La cabecera y las secciones se validan enteras](../stories/guardado-y-carga/historia-018-cabecera-y-secciones-se-validan-enteras.md) · deuda (TD-372, 373, 403) | Lógica | Implementada | 0012 (antes o junto a la 015) |
| 019 | [Los fallos de mods se guardan con la partida](../stories/guardado-y-carga/historia-019-los-fallos-de-mods-se-guardan.md) · deuda (TD-445) | Integración | Bloqueada (cambia formato y hash: OK del usuario) | 0029, 0012 |
| 020 | [El hash sale de la misma copia que las secciones (AI-18)](../stories/guardado-y-carga/historia-020-el-hash-sale-de-la-misma-copia.md) | Lógica | Implementada | 0012 |
| 021 | [La cabecera dice si hay río y qué sistemas faltan](../stories/guardado-y-carga/historia-021-la-cabecera-dice-con-que-se-jugo.md) | Lógica | Implementada | 0012, 0029 |
| 022 | [La partida prepara su guardado](../stories/guardado-y-carga/historia-022-la-partida-prepara-su-guardado.md) | Integración | Bloqueada (020, 021, montaje 015) | 0012, 0029 |
| 023 | [La carga rehace y comprueba el valle (TD-440)](../stories/guardado-y-carga/historia-023-la-carga-rehace-y-comprueba-el-valle.md) | Integración | Bloqueada (022) | 0012, 0029 |
| 024 | [Escribir la partida en un archivo](../stories/guardado-y-carga/historia-024-escribir-la-partida-en-un-archivo.md) | Integración | Bloqueada (022) | 0012, 0025 |
| 025 | [Leer la lista de partidas](../stories/guardado-y-carga/historia-025-leer-la-lista-de-partidas.md) | Integración | Lista | 0012, 0025 |
| 026 | [Los parámetros del guardado, en `data/`](../stories/guardado-y-carga/historia-026-parametros-del-guardado-en-datos.md) | Datos | Bloqueada (permiso de carpeta) | 0007 |
| 027 | [Las reglas de guardar y sus textos](../stories/guardado-y-carga/historia-027-las-reglas-de-guardar.md) | Lógica | Bloqueada (026, permiso de carpeta) | 0011, 0027 |
| 028 | [Una partida cargada, lista para jugar (absorbe montaje 039)](../stories/guardado-y-carga/historia-028-una-partida-cargada-lista-para-jugar.md) | Integración | Bloqueada (023) | 0029, 0024, 0012 |
| 029 | [Cambiar de partida sin cerrar el juego](../stories/guardado-y-carga/historia-029-cambiar-de-partida-sin-cerrar-el-juego.md) | Integración | Bloqueada (028, montaje 049c, hidrología 046b, permiso de carpeta) | 0012, 0029, 0001 |
| 030 | [Guardar con Ctrl+S](../stories/guardado-y-carga/historia-030-guardar-con-ctrl-s.md) | UI | Bloqueada (024, 027, 028, permiso de carpeta) | 0012, 0025, 0027 |
| 031 | [El menú de pausa](../stories/guardado-y-carga/historia-031-menu-de-pausa.md) | UI | Bloqueada (030) | 0011, 0027 |
| 032 | [Guardar como…](../stories/guardado-y-carga/historia-032-guardar-como.md) | UI | Bloqueada (025, 031) | 0025, 0027 |
| 033 | [La lista de partidas y cargar una (TD-525)](../stories/guardado-y-carga/historia-033-lista-de-partidas-y-cargar.md) | UI | Bloqueada (025, 029, 031) | 0012, 0027 |
| 034 | [Preguntar antes de perder cambios o borrar](../stories/guardado-y-carga/historia-034-avisar-antes-de-perder-algo.md) | UI | Bloqueada (032, 033) | 0027 |
| 035 | [La cámara vuelve a su sitio](../stories/guardado-y-carga/historia-035-la-camara-vuelve-a-su-sitio.md) | Integración | Bloqueada (033) | 0012 |
| 036 | [El guardado automático](../stories/guardado-y-carga/historia-036-guardado-automatico.md) | Integración | Bloqueada (033) | 0012 |

### Guardar y cargar en el juego: orden (decisión del usuario, 2027-01-01; AI-07 y AI-18)
Después de hidrología 046b y antes de sistemas nuevos.
1. **Base, sin nada visible:** 018 → 020 → 021 → montaje 015 → 022 → 023 → 015 (SimCli: guarda, carga y compara el hash). La 025 puede ir en paralelo.
2. **Lo mínimo para el jugador:** 024, 026 y 027 → 028 → montaje 049a y 049c → 029 → 030 (Ctrl+S) → 031 (menú) → 033 (cargar). Con la 033 ya se guarda y se carga.
3. **Lo que lo completa:** 032 (poner nombre) → 034 (avisar antes de perder cambios) → 035 (cámara) → 036 (automático). La 032 puede ir antes de la 033.

La 019 no hace falta para esto: espera a los avisos o al primer mod de código.

| Pendiente, sin historia | Espera a |
|---|---|
| «Opciones», «Guardar y salir al menú» y «Salir al menú» en el menú de pausa (reglas 1, 12 y 18; CA-14 y parte de CA-01) | El menú principal y el de opciones, que aún no tienen épica |
| «Guardar y crear» y los diálogos de partida terminada (reglas 19 y 22; CA-22, CA-24 y CA-43) | Las pantallas de creación y de final |
| Apagar el guardado automático desde el juego (regla 15; CA-17) | El menú de opciones |

Sin historia (vertical slice o de otra épica): compresión Deflate, 4 hilos y filtro F (D8); guardado en segundo plano G-2 y parada ≤ 50 ms; presupuestos completos de TR-guardado-004 con partida real (validación 6 a 8 de ADR-0012); instantánea del terreno y cambio de generador (D6, validación 9, épica del terreno); lectura del agua al guardar en el hilo principal (épica del agua); lectores de versiones anteriores y guardados de muestra (validación 11); recarga de mods de código (cargador, vertical slice).

## Bloqueos
- **Permiso del usuario** para tres carpetas nuevas: `data/game/saves/` (026), `src/Presentation/Saves/` (027) y `src/Game/Saves/` (029 y 030).
- La 009 se desbloqueó el 2026-12-06 al aprobarse ADR-0025 (TR-guardado-007 resuelto). La carpeta de usuario y el barrido al arrancar los hizo la 017.
- La nota de ADR-0012 con el formato del MVP está en curso: si cambia al aprobarse, se revisan 006 a 008 y 010 a 015.

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Casos de `partida/guardado/pruebas.md` que tocan este módulo y criterios de ADR-0012 verificados (continuidad: N pasos = N/2 + guardar + cargar + N/2)
- /soak-test sin regresiones

## Decisiones del usuario (2027-01-02)
- El menú de pausa sale primero con lo que funciona: Continuar, Guardar, Guardar como, Cargar y Salir del juego.
- Permiso para crear `data/game/saves/`, `src/Presentation/Saves/` y `src/Game/Saves/`.
