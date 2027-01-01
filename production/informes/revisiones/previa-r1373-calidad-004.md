# Revisión previa: r1373-calidad-004 (calidad-de-codigo 004)

Revisión independiente, solo lectura, sesión `r1374-revision-004`, 2027-01-01. Diff `main...sesion/r1373-calidad-004`.

Commit revisado: af4b7ebc28c2526f86328630b3d0ed9f3fb53007
Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 1

## Hallazgos

**H1 (medio). Una alerta con texto escrito a mano pasa si empieza por el catálogo.** `tests/Presentation.Tests/Architecture/SourceLiteralScanner.cs:117` (`CatalogueText`) y `:72`. La expresión regular solo mira el principio del argumento, y `Alerts` no llama a `HasHandWrittenText`. Dan 0 hallazgos:
- `OS.Alert(catalogue.Text(new("ui.menu.start")) + " Broken");`
- `OS.Alert(catalogue.Text(new("ui.menu.start")) + detail);`
- `OS.Alert(catalogue.Text(key) ?? "Broken");`

Incumple CA-H004-5 y la decisión propia «solo pasa si cada argumento sale del catálogo». Es la forma que P2 hace probable (frase traducida más detalle técnico en inglés). Arreglo: exigir que la llamada al catálogo ocupe el argumento entero (el paréntesis que la cierra es lo último) y añadir los tres casos a `AnAlertThatDoesNotComeFromTheCatalogue_Fails`. Si P2 necesita concatenar el detalle, que entre por `Format`.

**H2 (menor). `Path.GetRandomFileName` no cuenta como azar.** `tests/Simulation.Tests/Architecture/ForbiddenApiScanner.cs:90` (`ClocksAndRandom`). Es el sustituto natural de la única excepción (`TemporaryFileName`, `Guid.NewGuid`) y tampoco se detecta en Simulation. Arreglo: una entrada y un caso.

**H3 (menor). Puertas a disco e hilos que no se ven en Simulation.** Mismo archivo, `:98` (`Threads`) y `:108` (`Files`). No se detectan `ZipFile.OpenRead`, `XDocument.Load`, `XmlReader.Create(ruta)`, `Assembly.LoadFrom`, `IsolatedStorageFile`, `Process.Start`, `TaskCompletionSource`, `TaskScheduler` ni un método `async void`. Hoy Simulation no usa ninguno fuera de `BetweenStepsView`, ya aceptado. Arreglo: añadir esos tipos (para `async void`, `System.Runtime.CompilerServices.AsyncVoidMethodBuilder`) y un caso de cada grupo, o anotar en la ficha cuáles quedan fuera y por qué.

**H4 (menor). Faltan métodos de texto de Godot.** `SourceLiteralScanner.cs:111` (`TextMethod`). No se detecta un literal en `AddSeparator`, `AddIconItem`, `AddIconCheckItem`, `AddSubmenuNodeItem`, `AppendText`, `AddText`, `SetColumnTitle` ni `AddCancelButton`, ni `SetText("x")` sin receptor. El juego no usa hoy ninguno de esos métodos en `src/Game`, pero TD-198 se cierra con esta rama. Arreglo: ampliar la lista y los casos.

## Deuda
- **TD-199** (EXACTA, S: `NoLiteralsInCodeTests.cs`): la rama toca el archivo y ni la paga ni la menciona; el triaje del 2026-12-24 da su disparador por cumplido. Es la pendiente contada arriba: pagarla en commit aparte o justificar en la ficha por qué no se puede.
- **TD-197** (EXACTA, M: `SourceLiteralScanner.cs`): mismo caso, pero por tamaño no cabe aquí. La principal tiene que darle historia `Lista`.
- **TD-198**: la principal la cierra en el registro al integrar, una vez arreglado H4.
- TD-479 y TD-524 (CARPETA): sus archivos no cambian; nada que hacer.

## Qué se ha comprobado
Sonda desechable con los dos escáneres de la rama compilados sobre 36 tipos de muestra y 33 líneas de código:
- **Detectan lo que dicen:** `Parallel` dentro de lambdas anidadas, `Thread` en un inicializador estático, `Task` como argumento genérico y en `async Task`, `File` como grupo de métodos, `FileInfo` en un parámetro, `Random.Shared`, `TickCount64`, `Stopwatch`, `File.GetLastWriteTimeUtc` (por `DateTime`), literales en ternarios y en `?.AddItem`.
- **Sin falsos positivos** en cerrojos, `Volatile`, `SemaphoreSlim`, `ThreadLocal`, `[ThreadStatic]`, `BinaryWriter` sobre memoria, `Path.GetExtension`, `TimeSpan`, `DateOnly`, texto vacío o alertas del catálogo en varias líneas.
- **Falsos positivos aceptables:** `StreamReader` sobre memoria (está escrito en el código), argumentos con nombre en `OS.Alert(title: …)` y un `AddItem("wood")` que no sea de interfaz. Hoy no se da ninguno.
- **Referencias:** las listas de Content, WaterGpu y SimCli casan con `capas.md` y los `.csproj`. Las excepciones de hilos y de reloj caducan solas si dejan de usarse, y los ADR que citan existen.
- **`RoadTileMeasurement`:** mismas tres lecturas y mismas restas que con `Stopwatch`; el reloj de `ValleyView` es el `EngineRealTime` que ya usan la cámara y la sesión.
- **SimCli como referencia normal:** build sin avisos y los tests que lo lanzan como proceso siguen usando `tools/SimCli/bin`.

Filtro y pruebas sobre la punta. `main` no tiene cambios de `src/`, `tests/`, `data/` ni `tools/` posteriores a la base, así que equivale al código ya fusionado:
- `dotnet build TheGrass.sln`: 0 avisos.
- Rápidas: Presentation 4246 de 4246; Simulation 12836 pasan y 1 omitido. El fallo de `TerrainPublisherTests` que anota la ficha no se repite.
- **Ciclos y tamaños** (`FolderCycles`, `CodeSize`, `SizeBaseline`, con la lenta, en Debug): 104 de 104, sin tocar sus líneas base.
- `comprobar-antes-de-revisar`, `comprobar-historia`, premisas y tests aflojados: sin avisos. No hay líneas de tests aflojados que explicar.
- Sin soak ni hash: no cambian `src/Simulation`, `src/ModApi`, `src/Content`, `data/` ni SimCli.
