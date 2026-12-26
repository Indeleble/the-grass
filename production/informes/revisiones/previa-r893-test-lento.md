# Revisión previa: r893-test-lento

Diff `main...sesion/r893-test-lento` (hasta `ccd0321b`, 3 commits, 2 archivos, solo tests). Sesión `r895-previa-r893`, solo lectura, 2026-12-27. **No se ha compilado ni ejecutado ningún test.** Líneas citadas de la rama.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (vía corta, 2026-12-27): `66189298` cierra los hallazgos 1 y 2 (comprobación de la semilla 2, comentario y dependencia de `TheGrass.sln`; 7 líneas). `SimCliProcessTests` 29/29 en Release según la sesión. Aprobada.

Los dos son menores, y son también la deuda contada. Caben en la vía corta. Lo principal, bajar de 1.080 a 360 pasos, es correcto.

## Hallazgos

### 1. Menor: la ejecución compartida de la semilla 2 no se comprueba, y sus dos tests pasan aunque falle
`SimCliProcessTests.cs:96` y `:145`. Los dos usos de `ThreeDaysOfSeedTwo` son `Assert.NotEqual` contra una ejecución de la semilla 1. Si SimCli falla con la semilla 2, su salida queda vacía: «lista con líneas» distinto de «lista vacía» se cumple, y los dos tests salen en verde sin haber comparado nada.
- Ya pasaba antes con dos procesos separados; ahora un solo fallo deja sin valor los dos tests a la vez.
- **Arreglo:** en `Run_ThreeDays_HashesTheSameWithOneSeedAndOtherwiseWithAnother`, `Assert.Equal((0, string.Empty), (other.ExitCode, other.Error));`. En `Run_AnotherSeed_PrintsAnotherSeedLine`, `Assert.Single` sobre las líneas `seed: ` de las dos ejecuciones antes de compararlas.

### 2. Menor: quedan dos restos del mecanismo anterior para compilar SimCli
Desde `ccd0321b` lo compila la referencia del `.csproj`, pero siguen:
- `SimCliProcessTests.cs:287`: «The solution builds SimCli before the tests». Ya no es la solución. **Arreglo:** decir que lo compila la referencia del proyecto de tests.
- `TheGrass.sln:23-25`: `ProjectDependencies` de `Simulation.Tests` hacia SimCli, añadida en `50d9b405` para esto mismo. Es redundante, no dañina. **Arreglo:** quitar la sección. `TheGrass.sln` no está en los reclamos de r893: hay que ampliarlos.

## Comprobado y correcto

**De 1.080 a 360 pasos**
- El test sigue cubriendo de 6:00 a 24:00, con mediodía y cierre del día. Conserva sus garantías: un hash por paso, primero y último, y que pedir el hash en cada paso no altera el estado (los dos hashes de la ejecución normal están entre los 360).
- La ejecución normal se hace con la misma copia de datos, así que la comparación es válida. `Count == 2` impide que el `Subset` pase con una lista vacía.
- **Cadencias:** la única por módulo de pasos es `SiteWaterProcess` (cada 15): pasa de 72 a 24 vueltas, y sin río ni obras no tenía trabajo tampoco antes. El cierre de día ocurre una vez, como antes. `SoilSubstepPlanner` se calcula con los pasos por día.
- **Lo que se pierde:** `--hash-each-step` ya no se prueba con el paso real de 60 s. Es aceptable: la opción no depende de la duración del paso (`Program.cs:100`). Con 60 s siguen los hashes de mediodía y medianoche y sus pasos 360, 1080, 1800 y 2520 (`Run_TwoDays`), dos procesos iguales (`Run_SameSeed`), tres días (`Run_ThreeDays`) y los puntos de hash en `InlineRunnerHashTests`.
- El comentario «180 s is the longest step» es cierto: las duraciones de servicio son 360, 1080 y 900 s y las horas del día caen en medias horas; su máximo común divisor es 180.
- Si `time.jsonc` cambia de formato, el `Replace` no hace nada, pero el test falla por el recuento (1.080 en vez de 360), no pasa en silencio.

**Copia de `data/`**
- Carpeta temporal con nombre único y borrada en `finally`, después de que terminen los procesos. Solo se lee el `data/` real, así que no interfiere con otros tests en paralelo.
- `WithDataCopy` sustituye a dos bloques iguales sin quitar aserciones en los dos tests que ya copiaban.

**Ejecución de tres días compartida**
- `Lazy` da un solo proceso, y el resultado es de solo lectura. La línea `seed: ` no depende de los días.
- `Run_ThreeDays` sigue lanzando dos procesos propios para la semilla 1: el determinismo no se compara con una ejecución compartida consigo misma.

**`Simulation.Tests.csproj`**
- Corrige un fallo real: `dotnet test tests/Simulation.Tests`, la forma que piden las reglas, podía usar un SimCli viejo o inexistente.
- `ReferenceOutputAssembly="false"` evita que los tests vean sus tipos. No hay ciclo: SimCli no referencia tests. Hereda la configuración, igual que la ruta que calcula `Run`.
- La restauración recorre también estas referencias (`NuGet.targets` del SDK 8.0.428), así que vale en un worktree limpio.
- Ningún test de arquitectura lee este `.csproj`.

**Deuda** (`comprobar-deuda.ps1`): solo CARPETA, TD-524 (esquemas de contenido); la rama no cumple su disparador.

## Sin verificar
- Que compile y pase, y la bajada de 176 s a 45 s: la cifra es la del mensaje de `3a720b19`; no hay medida propia.
