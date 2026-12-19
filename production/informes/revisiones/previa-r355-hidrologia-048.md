# Revisión previa a integrar: sesion/r355-hidrologia-048

> **Estado**: borrador · **Fecha**: 2026-12-19 · **Revisor**: r364-previa-r355 (primera pasada, fb19f667) y r369-repaso-r355 (repaso, ce89fed2; solo lectura, Opus) · **Rama**: `sesion/r355-hidrologia-048` · **Historia**: `production/stories/hidrologia/historia-048-el-agua-ve-las-obras-guardadas.md` · **Origen**: S1 de `2026-12-19-hidrologia-revision-independiente.md`

## Filtro sin modelo
- Primera pasada: `tools/comprobar-premisas.ps1` sin hallazgos; batería rápida de la sesión en verde.
- Repaso: no se ha compilado ni pasado tests aquí. Se cita el Verde final de la ficha tras 62d4bcab (Simulation 8682/8682; lentas `Water` 38/38 y `Session` 30/30; premisas sin hallazgos; el rojo de `StepClockTests` es TD-520, fuera de la rama).

## Lo comprobado en la primera pasada (sin defecto, sigue valiendo)
Una sola emisión de lo pendiente, en orden de celda y sin duplicados (`WaterElevationEdits.From`); orden de la reconstrucción (`Effective` solo lee superficie y obstáculos); sin falsos positivos (el lecho montado es el mismo `BedOf` del solver); CA-H048-1/2/3 son pruebas reales; `IWaterSolver` sin cambios y la GPU recibe lo mismo; guardado sin cambios (`CurrentVersion` 4); sin reservas por paso. Detalle en el historial de este archivo (9bbe0092).

## Repaso de los arreglos (c13b2652, 62d4bcab, ce89fed2 y el merge cf09c717)
- **Merge de `main`:** no toca `src/Simulation/Water`, `Session` ni sus tests (`git diff --stat fb19f667 cf09c717` vacío en esas rutas). `main...rama` sigue siendo 3 archivos de producción.

### m1 — CERRADO
- `WaterProcessesTests.cs:155-184` (`FirstInputAfterALoad_JoinsTheLoadedEditsAndThoseOfPhaseOne`). Simula la carga con un lecho montado distinto de la rejilla y `RebuildDerived` (lo mismo que compara `NoteLoad`, `WaterProcesses.cs:57-72`). Celdas 26 (solo carga), 27 (solo fase 1) y 36 (en las dos). La concatenación llega a `From` como `[26, 36, 27, 36]`: el `Assert.Equal` exacto `[26, 27, 36]` exige orden y una sola 36, con la cota actual (`Floor + Metre`), no la de la carga. `Inputs[2]` vacío: no se reenvía.
- Cubre los tres casos: solo carga (26; además CA-H048-2 en `SessionContinuityTests`), solo fase 1 (27; además `CommandsOfPhaseOne_AreInTheWaterOfTheSameStep`, que ahora también pasa por `Take()`) y las dos (36).
- **Mutaciones creíbles:** «solo `resent`» pierde la 27 y «solo `changed`» la 26: los dos fallan el `Assert.Equal`. Los recuentos anotados (1 con error, 2 superados) cuadran con un filtro que coge este test y los dos casos de la teoría de m2. Que el test naciera en verde es correcto (es de caracterización) y está dicho en la ficha.

### m2 — CERRADO
- `WaterInputSources` pasa de record posicional a clase (`WaterProcesses.cs:20-40`). El parámetro `mountedBed` solo se usa en el inicializador de `LoadedBed`, y el de `LoadedBedEdits` solo en el del campo `_mountedBed`, así que el compilador no los guarda. La única referencia es `_mountedBed` (`:50`), y `SessionWater.Mount` no la guarda en ningún campo ni cierre (`SessionWater.cs:41-62`; el solver copia el lecho).
- **Se suelta en el primer `water.inputs`, ni antes ni después:** `Take()` (`:75-81`, suelta en `:77`) solo lo llama `EditsOf` (`:403`), dentro de `InputsProcess.Run`. Una carga sin pasos lo conserva, y dos cargas seguidas antes del primer paso también valen. `IsOf` solo se llama en el constructor (`:345`), con el lecho aún presente. Ningún paso posterior compara: solo `NoteLoad` lee el lecho.
- **Una partida sin carga** también lo suelta en el primer paso (`FirstInput_ReleasesTheMountedBed(false)`).
- **El test de GC es sólido:** la `WeakReference` se crea en un método `NoInlining`, `TestWorld` construye el solver con otro arreglo (`bed`) y la mutación «sin `_mountedBed = null`» hace fallar los dos casos.
- **Estado tras soltarlo:** una carga en un agua que ya ha dado pasos lanza `InvalidOperationException` (`:59-60`) en vez de comparar con un lecho perdido. Es coherente con el invariante de la primera pasada: cada carga monta una sesión nueva (`StateSectionSet.Restore`). Ningún test ni código de producción carga en un `TestWorld` o una sesión que ya haya dado pasos (`git grep` de `RebuildDerived(` y `.Load(`), y la rápida está en verde.
- **Cambio de tipo público:** sin efecto. Solo construyen `WaterInputSources` `SessionWater.cs:107` y `WaterProcessesTests.cs:620`, y nadie usa la igualdad de valor, `with` ni `MountedBed`.

### Determinismo y hash (CA-H048-3)
- En una partida sin obras, `NoteLoad` no encuentra celdas y `EditsOf` va por el mismo camino de antes (`resent` vacío). En una partida nueva, `Take()` devuelve `[]`. Soltar el lecho no entra en el hash ni en el guardado (`WaterSaving.cs:125` solo cambia la llamada). El hash no cambia.

### Hallazgos nuevos
- Ninguno.
- Observación descartada: el mensaje de `:60` («A load enters a water that has not stepped yet.») enuncia la precondición en indicativo; se entiende junto al resumen de la clase (`:45-46`). No cambia ningún comportamiento ni diagnóstico de usuario.
- En la ficha, «Decisiones propias» aún llama `MountedBed` al lecho, aunque la propiedad ya no existe: es solo el nombre del concepto y no es un defecto.

### Fuera de la rama (no cuenta)
- `StepClockTests.Frame_RunningClock_AllocatesNothingOverSixHundredFrames(5)`: registrada como TD-520 en `main` (e35c53e8).
- Pendiente de la principal, no es hallazgo (regla 3): el hash del día 1 con SimCli (`--seed 1 --days 1`) al integrar.

Veredicto: APROBADA
Hallazgos abiertos: 0
