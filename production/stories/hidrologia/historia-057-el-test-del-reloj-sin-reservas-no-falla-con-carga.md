# Historia 057: El test de reservas del reloj no falla con la máquina cargada

> **Épica**: hidrologia · **Estado**: Hecha (2026-12-26) · **Capa**: Presentación · **Tipo**: Lógica (test) · **Estimación**: S
> **Rama**: sesion/r845-hidro-057 · **Última actualización**: 2026-12-26

## Contexto
TD-520. `StepClockTests.Frame_RunningClock_AllocatesNothingOverSixHundredFrames` ha fallado con otra sesión compilando, en los casos `5` y `(2,5)`, y pasa aislado. Desde la 054 está en cuarentena (`tests/suite-de-regresion.md`) con la etiqueta `Slow`. La causa no se conoce; la hipótesis es una reserva del JIT o del arnés bajo carga.

## Criterios de aceptación
- [x] Se reproduce el fallo (máquina cargada o repetición) y se anota qué reserva la memoria; si no se reproduce en un intento acotado, se anota así. (Reproducido; no reserva nadie: ver «Causa».)
- [x] El test mide solo las reservas del código del reloj (calentamiento suficiente u otra forma estable) y sigue fallando si el fotograma reserva memoria (se comprueba con una reserva puesta a propósito). (`BytesOfFrames_AFrameThatReservesMemory_IsReported`, `BytesOfFrames_AReadingThatDoesNotRepeat_IsNotReported`.)
- [x] Sale de la cuarentena y de la etiqueta `Slow`.

## Causa
Reproducido con una sonda temporal (no está en el repositorio): tantos hilos como núcleos reservando memoria mientras se miden fotogramas.
- Aparecen lecturas sueltas de 2416 a 8024 bytes (8024 es el valor del fallo del 2026-12-22), en fotogramas al azar.
- Control: el mismo ruido midiendo un bucle gestionado que **no reserva nada** da los mismos valores (2672, 6792, 7056, 7848 bytes). Con `SpinWait` o sin ruido no apareció ninguna.
- Inferencia, no comprobada: las lecturas sueltas vienen de `GC.GetAllocatedBytesForCurrentThread` cuando otros hilos reservan (contexto de asignación y GC), no de `StepClock` ni del JIT. Lo medido es que aparecen también en un bucle que no reserva.
- Arreglo: la menor de hasta 5 ventanas de 600 fotogramas, parando en la primera limpia; cada ventana usa un reloj nuevo y recién calentado. Con ruido, 1474 medidas: una sola ventana dio bytes en 124; la menor de cinco, en 0. Esas cifras son de la versión con un solo reloj compartido por las cinco ventanas, anterior a «cada ventana usa un reloj nuevo»; con el reloj nuevo no se han repetido.
- Previa r846 (M1): como cada ventana empieza de cero, una reserva que se hace una vez por partida aparece en todas (`BytesOfFrames_AReservationMadeOncePerGame_IsReported`).
- Previa r846 (m1): los dos tests «observados» de `tests/suite-de-regresion.md` miden igual (la bomba, con `AllocationWindows`; `SourceSelectionTests`, con `AllocationProbe`).

## Archivos
- tests/Presentation.Tests/Time/StepClockTests.cs
- tests/Presentation.Tests/Support/AllocationWindows.cs
- tests/Presentation.Tests/View/TerrainUploadPumpColourTests.cs
- tests/Simulation.Tests/Settlers/Needs/SourceSelectionTests.cs
- tests/suite-de-regresion.md

## Fuera de alcance
Cambiar `StepClock` salvo que el fallo demuestre que reserva memoria. (No se ha cambiado.)

## Evidencias
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~StepClockTests"`, con la medida de una sola ventana):
```
BytesOfFrames_AReadingThatDoesNotRepeat_IsNotReported [FAIL]
  Assert.Equal() Failure: Values differ  Expected: 0  Actual: 24
Con error: 1, Superado: 14, Total: 15
```
**Reserva a propósito** (temporal, `_sink = new object()` en el fotograma del test real, rehecha tras H2 de la previa r846): los dos casos fallan, `Expected: 0  Actual: 14400` (600 × 24); al quitarla, 16 de 16 en verde (solo `StepClockTests`).

**Fallo inicial de M1** (mismo filtro, con un solo reloj para las cinco ventanas):
```
BytesOfFrames_AReservationMadeOncePerGame_IsReported [FAIL]
  Assert.True() Failure  Expected: True  Actual: False
Con error: 1, Superado: 15, Total: 16
```

**Verde final**:
- `dotnet build TheGrass.sln`: 0 advertencias, 0 errores. `dotnet format --verify-no-changes`: sin cambios.
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 2495 superados; Simulation 9927 superados, 1 omitido; 0 fallos.
- Sin cambios en simulación ni en `data/`: no hay soak ni lentas que pasar.

**Deuda:** TD-520 pagada. TD-148, TD-279, TD-326 y TD-470 salen como CARPETA por `SourceSelectionTests.cs`; ningún disparador se cumple (solo cambia cómo se miden las reservas).

## Revisión de código
2026-12-26, la propia sesión (la revisión independiente previa a integrar sigue pendiente). Filtro sin modelo: `comprobar-premisas.ps1` sin hallazgos; batería rápida en verde.
- Arquitectura y determinismo: solo código de test; sin Godot, sin tiempo real ni azar nuevos.
- Valores: el 5 (ventanas) es un valor técnico del test, no de diseño.
- `using`: añadidos solo los de `Support`; todos en uso.
- TDD: `test(hidrologia-057)` 4ae458b5 antes de `fix(hidrologia-057)` 0b2bcfd2; para M1, 8375c5c4 antes de 38f174bf.
- Hallazgos: ninguno abierto. Veredicto: APROBADA (autorrevisión). M1, m1, m2, H1 y H2 de la previa r846 corregidos; falta su repaso.

## Definición de hecho
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio
