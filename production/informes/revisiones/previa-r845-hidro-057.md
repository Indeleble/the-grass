# Revisión previa: sesion/r845-hidro-057 (hidrología 057, solo test)

> 2026-12-26 · sesión r846-previa-r845 · solo lectura · revisa `main...sesion/r845-hidro-057` (cabeza `a11134e3`) · sin `dotnet`, sin subagentes.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 0

## Repaso de la previa anterior
- **M1** (un reloj para cinco ventanas): cerrado. `BytesOfFrames` crea y calienta un reloj por ventana; cubierto por `BytesOfFrames_AReservationMadeOncePerGame_IsReported`.
- **m1** (los dos «observados»): cerrado en el código. La bomba usa `AllocationWindows` con instancia nueva por ventana; `SourceSelectionTests` usa `AllocationProbe` y conserva `CostQueries`.
- **m2** (línea en blanco): desaparece con la sección «Observados».
- **m3** (sin salto de línea final en `suite-de-regresion.md`): cerrado en `a11134e3`; el archivo termina en `\n`.
- **m4** (cifras de la ficha 057 atribuidas al arreglo actual): cerrado en `a11134e3`; la ficha dice ahora que las cifras son del reloj compartido.

## ¿Sigue detectando una reserva real?
Sí.
- Un fotograma que reserva en cada llamada da `600 × bytes` en cada ventana, así que el mínimo de las cinco lo muestra. La ficha lo verificó: con `GC.KeepAlive(new object())` puesto a propósito, los dos casos dieron `Expected: 0 Actual: 14400` (600 × 24).
- Una reserva única por reloj aparece en todas las ventanas, porque cada ventana crea su reloj (`AReservationMadeOncePerGame`).
- El ruido de otros hilos solo suma, así que el mínimo no lo tapa una reserva real que aparezca en todas las ventanas. Lo que solo aparece en alguna ventana sí se pierde; no es el caso de ninguna reserva por fotograma o por reloj.
- Riesgo que no se ha comprobado aquí: que el JIT no elimine `new object()` por escape. La ficha lo cubre con la medida 14400, así que no es hallazgo.

## Hallazgos abiertos

### m5 · menor · el test «reserva que no se repite» depende del contador compartido entre ventanas
`tests/Presentation.Tests/Time/StepClockTests.cs` (`BytesOfFrames_AReadingThatDoesNotRepeat_IsNotReported`, con `frames` capturada fuera de la lambda). `BytesOfFrames` no reinicia `frames` entre ventanas: la reserva cae en la ventana 1 y las siguientes salen a cero, y el test pasa porque `Smallest` devuelve el mínimo. Funciona, pero el comentario («bytes that show once and do not come back») no dice que el contador abarca las ventanas. Si alguien cambia `Smallest` para que pare en la primera lectura, el test fallará sin explicación.
**Escenario:** cambio futuro de `AllocationWindows.Smallest` → el test falla por una razón que el lector no ve.
**Arreglo:** aclarar en el comentario que `frames` cuenta a lo largo de las ventanas y que el test depende del mínimo de varias; o capturar el contador de forma explícita por ventana.

## Los demás tests con una sola medida
- **En los archivos que toca la rama:** ninguno queda con medida única. `StepClockTests.cs`: la única medida está en `BytesOfOneWindow`. `TerrainUploadPumpColourTests.cs`: las dos medidas están en `BytesOfASteadyFrame` y `BytesOfMixedFrames`, ambas dentro de `AllocationWindows`. `SourceSelectionTests.cs`: usa `AllocationProbe.SteadyStateBytes`.
- **Fuera de la rama:** unos 50 tests de otros archivos (`git grep GetAllocatedBytesForCurrentThread -- tests`) siguen con una sola medida. La rama no los introduce, no los toca y no hay fallo registrado para ellos. Quedan en la historia 058 de hidrología (`Lista`, en `main`, `3cc4bf5b`), que es el destino seguro. Lo acepto para esta rama. La 058 es M con más de 5 archivos: sale de esta rama, no se hace aquí, y no se da por deuda de la 057.
- **Tests de la rama sin confirmar bajo carga:** los dos «observados» (`SourceSelectionTests` y `TerrainUploadPumpColourTests.UploadFrame_WithMipmapFrames…`) se sacan de la lista sin una medida con carga después del cambio. Anotado como nota, no como hallazgo: la ficha no pide esa medida para ellos.

## Otras comprobaciones
- TDD en el historial: `4ae458b5` (test) va antes que `0b2bcfd2` (fix); `8375c5c4` (test) antes que `38f174bf` (fix); `b3d41d1a` cambia los dos tests observados sin fix separado, es un cambio de test.
- `using` y namespaces: `Support` coincide con `TheGrass.Presentation.Tests.Support`; todos los `using` nuevos se usan.
- `StepClockTests` deja de llevar `Slow`. La ficha no registra su duración; a juzgar por el código (unos 3.600 fotogramas por caso) parece rápido, pero no está medido.
- Sin cambios en `src/` ni en `data/`: no hay soak ni revisión de simulación.

## Para la principal (no es de la rama)
- `TD-520` (`production/informes/deuda-tecnica.md:526`) sigue en `Lista (historia 057)`: cerrarla al integrar.
- La ficha 057 tiene `/revisar-codigo` sin marcar; la revisión independiente de esta previa cuenta como esa revisión cuando se integre la rama.
- La tabla de la épica sigue con la 057 en `Lista`.
