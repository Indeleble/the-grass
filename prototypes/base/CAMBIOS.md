<!-- SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1 -->
# Cambios de la base

Solo la sesión principal edita este fichero y la base. Una versión nueva cambia `VERSION`.

## v1.1 — 2026-11-27
`scripts/nuevo-spike.ps1`: `-Partes banco,valle,godot` acepta también una cadena separada por comas (con `powershell -File` la lista llegaba como una sola cadena y fallaba la validación). Propuesto por el spike `spike-agua-gpu-multirresolucion`. Sin otros cambios; las demás piezas siguen en v1.

## v1 — 2026-11-27
Primera versión, extraída y generalizada de los spikes y prototipos existentes.

| Pieza | Sale de |
|---|---|
| `banco/Args.cs` | `Args` de `spike-agua-metodo-unico/sim/Params.cs` (mismo formato `--clave valor`; añade `UInt`) |
| `banco/Registro.cs` | `Program.Log` y la línea de máquina de `spike-agua-metodo-unico/sim/Program.cs` (+ `spike-terreno-agua-caminos/sim/Program.cs`); añade nombre con fecha en `resultados/` y GC/afinidad |
| `banco/Medida.cs` | `MedianOf` de ambos `Program.cs` y el patrón calentamiento + repeticiones de `Experiments.cs` / `Scenarios.Cost`; añade máximo, mínimo y bytes asignados |
| `banco/Hash.cs` | Hash de determinismo de `Experiments.Determinism` (primer spike) y `Scenarios` del segundo; FNV-1a 64 sobre los bytes del array |
| `banco/Rng.cs` | `Rng` de `Terrain.cs` (xorshift32); añade `Lattice` (antes `Lat`) |
| `banco/Json.cs` | `Params.Load` de ambos spikes, genérico |
| `banco/Banco.csproj`, `Directory.Build.props` | `Spike.Agua.csproj` y `Directory.Build.props` de `spike-agua-metodo-unico` |
| `cargas/valle/Terrain.cs`, `ValleParams.cs`, `valle.params.json` | `spike-agua-metodo-unico/sim/Terrain.cs` y `Params.cs` (lecho monótono). Cambios: `cota_origen_m` pasa a parámetro (antes 40 en el código); `Rng` y `Lat` vienen del banco; `Pond`/`Wall` conservados |
| `cargas/valle/Ejemplo.cs` | Nuevo: comprobación de determinismo y de lecho monótono |
| `godot/project.godot`, `SpikeGodot.csproj`, `Directory.Build.props` | `spike-terreno-agua-caminos/godot/` (nombre del ensamblado = nombre del `.csproj`, ver `docs/90-referencias/godot/version.md`); sin los `Compile Include` de `sim` |
| `godot/Main.cs` | Argumentos `clave=valor` y registro de `spike-terreno-agua-caminos/godot/Bench.cs`; escena base |
| `godot/Capture.cs` | Guardado de PNG tras unos fotogramas de `CanalBench.cs` |
| `godot/TerrainView.cs` | Malla de rejilla de `CanalBench.GridMesh` (normales por diferencias, color por altura) |
| `godot/OrbitCamera.cs` | Nuevo (los prototipos anteriores usaban cámaras fijas) |
| `scripts/nuevo-spike.ps1`, `scripts/instalar-terrain3d.ps1` | Nuevos; el segundo sigue el texto de `spike-terreno-agua-caminos/README.md` |

De `prototypes/duracion-del-dia` y `prototypes/guarda-pausa-auto` solo se tomó la estructura mínima del proyecto Godot (`project.godot`, `.csproj`, escena raíz con script); no tienen terreno, cámara ni captura.

Comprobado el 2026-11-27: `banco` y `godot` compilan con 0 advertencias; `valle` da hash idéntico con 1 y N hilos y lecho monótono; Godot 4.7.2 importa y ejecuta la plantilla sin pantalla; `nuevo-spike.ps1` copia y la copia compila.
