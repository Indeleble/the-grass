# Revisión previa: r836-hidro-052 (`main...sesion/r836-hidro-052`, `a49faf83`)

> **Fecha**: 2026-12-26 · **Sesión**: r837 (solo lectura, sin `dotnet`, arnés ni subagentes) · **Pasada**: 1.ª
> **Historia**: hidrología 052, la lámina del solver de GPU a su clase (TD-487)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0

El refactor es correcto: no he encontrado ningún cambio de comportamiento. Los dos hallazgos son menores: un hueco del test nuevo y una línea de la ficha. Ninguno toca `src/`.

## Hallazgos
### H1 (menor): el caso `sheet-reads` no prueba que reiniciar olvide una petición pendiente
`tests/WaterGpu.Harness/ReadbackCases.cs`, final de `SheetReads`. Antes de `Clear()` se llama a `Request(3, finishedStep: 3)`, que copia al momento y ya deja `_requestedStep` en `null`. El `StepFinished(3)` posterior no puede copiar nada, haga lo que haga `Clear()`.
- **Escenario:** si alguien borra `_requestedStep = null` de `GpuWaterSheetReads.Clear` (`src/WaterGpu/GpuWaterSheetReads.cs`), el caso sigue en verde. En el juego, pedir la lámina de un paso sin acabar y cargar entregaría después, sin pedirla, la del paso del mismo número del estado nuevo. Ningún otro caso del arnés carga con una petición pendiente.
- **Tampoco se prueba** `finishedStep: null` (petición a mitad de paso), que es la decisión propia de la ficha.
- **Arreglo, solo en el test:** añadir `Request(4, finishedStep: null)`, comprobar que no entrega nada, `Clear()`, `StepFinished(4)` y comprobar que sigue sin haber lámina. Conservar el supuesto actual de la copia ya hecha. El código ya es correcto, así que nace en verde: anotar en la ficha que falla al quitar esa línea de `Clear()`.

### H2 (menor): la ficha aplaza TD-488 y TD-489 a la 054, pero no la pone en la serie
«Dependencias» de la 052 dice «Desbloquea: 053; obras-hidráulicas 011» y «Serie: 052 → 053 → 011 → 012a». La 054 toca el mismo archivo y espera a la 052.
- **Arreglo:** añadir la 054 a «Desbloquea» y a la serie: 052 → 054 → 053 → 011 → 012a.

## Equivalencia, comprobada leyendo el código
| Punto | Resultado |
|---|---|
| Pedir | `Request(paso, _pendingSubsteps == 0 ? _step : null)` copia en los mismos casos que `worldStep == _step && _pendingSubsteps == 0` |
| Acabar el paso | Después de `_summary.Record`, como antes; compara el mismo paso |
| Copiar | Mismo tamaño y mismo orden. `_buffers.Water` se lee al copiar, no al construir: necesario, porque el búfer alterna |
| Entregar y esperar | Mismas condiciones, mismo mensaje de error, y el paso copiado se olvida al descodificar |
| Fallo del solver | `ThrowIfFailed` sigue primero en las tres llamadas |
| Reiniciar | Se olvidan petición, copia y lecturas; el orden respecto a los resúmenes no cambia |
| Liberar y `ReadsOwed` | Mismo lugar en `Dispose`; `Owed` suma lo mismo (TD-514) |
| API pública | Sin cambios; la clase nueva es `internal` |

CA-H052-1 y CA-H052-3 se cumplen: 0 apariciones de los nombres retirados y 469 → 439 líneas, contadas. CA-H052-2 se apoya en la salida pegada en la ficha.

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama`: sin problemas. `validar-docs.ps1`: 0 errores. Árbol de la rama limpio.
- `comprobar-premisas.ps1`: sin hallazgos, pero por defecto solo mira `Simulation` y `ModApi`, que la rama no toca. No dice nada de `src/WaterGpu`.
- 2 archivos de producción. El test (`8ba3dbcf`) va antes que el refactor (`aa2d0cc7`).
- El fallo inicial es el `NotImplementedException` de la firma vacía, no una aserción; es lo que pedía el criterio de la ficha.
- **No he ejecutado tests ni el arnés.** Según la ficha: 9 casos del arnés pasan; rápidas 2492 y 9823 con 1 omitida, 0 fallan.

## Deuda
| Deuda | Respuesta | Destino |
|---|---|---|
| TD-487 | La paga esta rama | Cerrarla al integrar |
| TD-488 y TD-489 | **Pueden quedar para la 054.** Cambian comportamiento (orden de cotas y fuentes, validación previa) y piden cuatro casos nuevos, mientras que esta historia promete no cambiar nada. La 054 exige la 052 integrada, así que es el caso «rama sin integrar» de la norma | 054, `Lista`, 1 archivo, con criterios para las dos. **Debe ir la siguiente**, antes de la 053 y de la 011, que añade más trabajo a `BeginStep` |
| TD-485 | **Disparador cumplido**, y antes de esta rama: `SessionHost` monta `GpuWaterPort` y mueve el reloj en cada fotograma. `RenderThreadWaterSolver.Advance` sigue pasando el paso entero | 046b, `Lista`. El registro aún dice «Media / Abierta»: pasarlo a `Lista (historia 046b)` |
| TD-490 | **Disparador cumplido** por lo mismo. No se puede cerrar aquí: es una medida con la máquina en reposo | Solo está en la tanda C6 del triaje, **sin historia**. CA-HID046-8 mide agua honda, pero no exige el embalse de 30 m |

## Para la principal
- TD-490: escribir su historia de medida o añadir el embalse a CA-HID046-8 de la 046b.
- Registro de deuda: TD-487 cerrada, TD-485 a la 046b y TD-490 fuera de «Espera».
- Poner también la 054 en la serie de la ficha 053.
- Fila de la 052 en `production/epics/hidrologia.md`: cita el ADR 0012; la ficha, el 0001 y el 0029.
