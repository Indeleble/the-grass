# Épica: Guardado y carga (contrato y guardado mínimo)
> **Capa**: Base · **Estado**: Lista · **Historias**: sin crear — `/create-stories guardado-y-carga` · **Manifiesto**: 2026-12-03c · **Orden**: 7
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

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-guardado-001 | Semilla más ediciones, mods y hash de `data/` | ✅ ADR-0012 |
| TR-guardado-002 | Frontera de paso con todo para el mismo hash | ✅ ADR-0012 D1, D2 |
| TR-guardado-003 | Política de ID ausente | ✅ ADR-0012 D11 |
| TR-guardado-004 | Tamaño y tiempos | ✅ ADR-0012 |
| TR-guardado-005 | Partida Terminada con su resumen | ✅ ADR-0012 D4 |
| TR-tiempo-014 | Calendario y cola guardados | ✅ ADR-0012 D3, D4, D10 |
| TR-guardado-006 | Guardado mínimo del MVP; qué parte del formato se adelanta | ✅ parcial (modo, parada y compatibilidad decididos); `[PREGUNTA]` el formato |
| TR-guardado-007 | Carpeta, nombre de archivo y limpieza de temporales | ✅ parcial (temporal y renombrado); ❌ el resto, sin ADR |
| TR-guardado-008 | Verificación del bloque `metadatos` y su versión | ❌ sin ADR aprobado |
| TR-guardado-010 | Distinguir versión antigua, dañado y más nueva | ✅ parcial; ❌ reconocer la versión antigua no admitida |
| TR-guardado-012 | Recarga de datos y mods de código al cargar | ✅ parcial (datos); ❌ mods de código (ADR-0021) |

El estado de cada sistema (mapa-005, terra-009, agua-008, veg-006, rec-001, cult-005, ocio-005, ltrans-004, nec-006, trab-007, obras-006, cam-011, clima-005, avisos-004, riego-002, ciclo-006, zonas-006, alm-006, zonas-003, edif-007) se cierra en la épica de su sistema. TR-guardado-009 y 011 son de la épica de Presentación del guardado.

## Bloqueos
- **Bloqueado (ADR-0021, sin escribir):** gancho de guardado y huella de contenido por mod, recarga de mods de código (TR-guardado-012).
- `[PREGUNTA: aplicada la recomendada: crear la épica y aceptar el hueco; el resto de TR-guardado-006, 007, 008 y 010 se decide en su historia, sin ADR nuevo]`

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Casos de `partida/guardado/pruebas.md` que tocan este módulo y criterios de ADR-0012 verificados (continuidad: N pasos = N/2 + guardar + cargar + N/2)
- /soak-test sin regresiones
