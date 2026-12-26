# Revisión previa: r836-hidro-052 (`main...sesion/r836-hidro-052`, `64d25b63`)

> **Fecha**: 2026-12-26 · **Sesión**: r837 (solo lectura, sin `dotnet`, arnés ni subagentes) · **Pasada**: 2.ª (la 1.ª, sobre `a49faf83`)
> **Historia**: hidrología 052, la lámina del solver de GPU a su clase (TD-487)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

El refactor no cambia ningún comportamiento (tabla de abajo) y los dos hallazgos de la 1.ª pasada están corregidos. Desde entonces `src/` no ha cambiado: solo el caso del arnés (`6b71f001`) y la ficha (`64d25b63`).

## Hallazgos de la 1.ª pasada
| Id | Hallazgo (menor) | Estado |
|---|---|---|
| H1 | `sheet-reads` no probaba que reiniciar olvide una petición pendiente, ni la petición a mitad de paso | **Cerrado.** `tests/WaterGpu.Harness/ReadbackCases.cs:201-215`: `Request(4, finishedStep: null)` no entrega, `Clear()`, `StepFinished(4)` y sigue sin lámina. La ficha pega el fallo al quitar `_requestedStep = null` de `Clear()` |
| H2 | La 054 no estaba en la serie de la ficha 052 | **Cerrado.** «Desbloquea» la nombra; serie 052 → 054 → 053 → 011 → 012a |

## Equivalencia, comprobada leyendo el código
| Punto | Resultado |
|---|---|
| Pedir | `Request(paso, _pendingSubsteps == 0 ? _step : null)` copia en los mismos casos que antes |
| Acabar el paso | Después de `_summary.Record`, como antes; compara el mismo paso |
| Copiar | Mismo tamaño y orden. `_buffers.Water` se lee al copiar, no al construir: necesario, porque el búfer alterna |
| Entregar y esperar | Mismas condiciones y mismo mensaje; el paso copiado se olvida al descodificar |
| Fallo del solver | `ThrowIfFailed` sigue primero en las tres llamadas |
| Reiniciar | Se olvidan petición, copia y lecturas; el orden respecto a los resúmenes no cambia |
| Liberar y `ReadsOwed` | Mismo lugar en `Dispose`; `Owed` suma lo mismo (TD-514) |
| API pública | Sin cambios; la clase nueva es `internal` |

CA-H052-1 y CA-H052-3 se cumplen (469 → 439 líneas). CA-H052-2 se apoya en la salida pegada en la ficha.

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama`: sin problemas. `validar-docs.ps1`: 0 errores, 0 avisos.
- `main` no ha cambiado `src/WaterGpu`, el arnés ni las fichas de hidrología desde que salió la rama.
- `comprobar-premisas.ps1` (1.ª pasada): sin hallazgos, pero por defecto solo mira `Simulation` y `ModApi`, que la rama no toca.
- 2 archivos de producción. El test (`8ba3dbcf`) va antes que el refactor (`aa2d0cc7`).
- **No he ejecutado tests ni el arnés.** Según la ficha: 9 casos del arnés pasan, y `sheet-reads`, `sheet` y `late-readback` tras H1; rápidas 2492 y 9823 con 1 omitida, 0 fallan (anteriores a H1, que solo toca el arnés).

## Deuda
| Deuda | Respuesta | Destino |
|---|---|---|
| TD-487 | La paga esta rama | Cerrarla al integrar |
| TD-488 y TD-489 | **Sí, pueden quedar para la 054.** Cambian comportamiento (orden de cotas y fuentes, validación previa) y piden casos nuevos; la 052 promete no cambiar nada. La 054 exige la 052 integrada: es el caso «rama sin integrar» | 054, `Lista`. **Debe ir la siguiente**, antes de la 053 y de la 011, que añade trabajo a `BeginStep` |
| TD-485 | **Disparador cumplido**, ya antes de esta rama: `SessionHost` monta `GpuWaterPort` y mueve el reloj en cada fotograma, y el paso sigue yendo entero | 046b, `Lista`. El registro dice «Media / Abierta»: pasarlo a `Lista (historia 046b)` |
| TD-490 | **Disparador cumplido** por lo mismo. No se puede cerrar aquí: es una medida con la máquina en reposo | Solo está en la tanda C6 del triaje, **sin historia**: la principal debe darle destino al integrar |

Queda apuntado, y no se puede resolver en esta rama: TD-488 y TD-489 (esperan a que la 052 esté integrada), TD-485 (046b, fuera de estos archivos) y TD-490 (medida en reposo).

## Para la principal
- TD-490: escribir su historia de medida o añadir el embalse de 30 m a CA-HID046-8 de la 046b, que hoy no lo exige.
- Registro de deuda: TD-487 cerrada, TD-485 a la 046b y TD-490 fuera de «Espera».
- Ficha 053: su línea «Serie» omite la 054 (la de «Depende de» sí la nombra). Su contrato de `RequestSheet` en GPU vive ahora en `GpuWaterSheetReads.cs`, como prevé su lista de archivos.
- Fila de la 052 en `production/epics/hidrologia.md`: cita el ADR 0012; la ficha, el 0001 y el 0029.
- `GpuWaterSolver.cs` se queda en 439 líneas. No es hallazgo (CA-H052-3 no pide mínimo, con su `[PREGUNTA]` aplicada); extraer los resúmenes sería otra historia, si el usuario la quiere.
