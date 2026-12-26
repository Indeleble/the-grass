# Revisión previa: sesion/r845-hidro-057 (hidrología 057, solo test)

> 2026-12-26 · sesión r846-previa-r845 · solo lectura · `main...sesion/r845-hidro-057` (4ae458b5..44dc240a) · sin `dotnet`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 2 (m1 y m2)

## Qué está bien
- Una reserva que ocurre en cada fotograma, o al menos una vez en cada ventana de 600, se sigue detectando: todas las ventanas dan bytes y la menor también. Lo cubre `BytesOfFrames_AFrameThatReservesMemory_IsReported`.
- Solo cambian tests y documentos; `test(...)` va antes que el arreglo. Salir de `Slow` y de la cuarentena es coherente.
- La evidencia (rojo, verde, reserva a propósito) es la de la ficha; aquí no se ha ejecutado nada.

## Hallazgos

### M1 · medio · una reserva real que no se repite ya no se ve
`tests/Presentation.Tests/Time/StepClockTests.cs`, `BytesOfFrames` / `BytesOfOneWindow`.
Las cinco ventanas usan el mismo `rig`, que sigue avanzando. Escenario: `StepClock` llena una lista o cola que se duplica en el fotograma 300 tras el calentamiento (crecimiento por partida, no por fotograma). La ventana 1 da bytes, la 2 da 0 y el test pasa; antes fallaba. La ficha lo llama «Límite», pero se puede quitar.
**Arreglo:** un `rig` recién calentado por ventana (`BytesOfFrames(stepsPerFrame, Action<ClockRig>)`). Lo que reserva el reloj se repite entonces en el mismo fotograma de cada ventana; el ruido del contador, no.
**Test antes:** una reserva en el fotograma N de cada `rig` (contador por `rig`) se notifica; hoy da 0. `AReadingThatDoesNotRepeat` sigue valiendo (una sola vez en todo el test).

### m1 · menor · quedan sin tratar los dos «observados» del archivo que la rama toca
`tests/suite-de-regresion.md` dice que la próxima sesión que compile Presentation o Simulation los etiqueta o arregla la causa. r845 compiló los dos y no lo hizo. Los dos tienen una sola medida y es solucionable ya:
- `SourceSelectionTests.Claim_FiveHundredSettlers_…` (≈ línea 436): usar `AllocationProbe.SteadyStateBytes`, que ya existe en `tests/Simulation.Tests/Support/` (menor de 3 intentos), sin perder las comprobaciones de `CostQueries`.
- `TerrainUploadPumpColourTests` (líneas 148 y 265): misma medida por ventanas. «`UploadFrame_WithMipmapFrames…`» casa con dos tests; el que mide reservas es el de 265. El de 148 mide un solo fotograma y está en el mismo archivo.
Con M1 en cuenta: en la bomba, estado nuevo por ventana. Después, quitar las dos filas. Si alguno no se arregla, etiqueta `Slow` y a la tabla.

### m2 · menor · formato de `suite-de-regresion.md`
Al borrar la fila se borró también la línea en blanco: «### Observados» queda pegado a la tabla. Reponerla (o se resuelve con m1).

## Los demás tests con una sola medida: otra historia
Hay `GetAllocatedBytesForCurrentThread` en unos 50 archivos de `tests/`; muchos miden una sola vez (p. ej. `CameraGesturesTests`, ya a la vista en su línea 379). No han fallado, la rama no los toca ni los empeora y migrarlos es un trabajo propio: **no** se arreglan aquí.
Destino propuesto para la principal (ficha `Lista`, antes de integrar esta rama para que no quede sin recoger): «las pruebas de reservas miden con la sonda estable»: inventariar las medidas únicas, sonda equivalente en `Presentation.Tests` (reutilizando la del reloj) y migración por carpetas. La causa de la ficha 057 (el contador se mueve con otros hilos reservando) les afecta a todas; el mecanismo interno sigue siendo inferencia.

## Para la principal (no es de la rama)
- TD-520 (`deuda-tecnica.md:526`) sigue `Abierta` y dice «la causa sigue sin conocerse»: cerrarla al integrar.
