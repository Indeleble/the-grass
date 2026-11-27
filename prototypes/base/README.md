<!-- SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1 -->
# Base de spikes y prototipos

**Versión: v1.1** (ver `VERSION` y `CAMBIOS.md`). Código desechable: no entra en `src/`, sin TDD, no referencia `src/`. Cada pieza lleva en su cabecera `SPIKE — NO PARA PRODUCCIÓN / Pieza de la base vN`. Catálogo de todas las piezas (también las que no están aquí): `../catalogo.md`.

## Qué contiene
| Carpeta | Pieza |
|---|---|
| `banco/` | Arnés de medida para consola .NET 8 **sin Godot**: `Args` (argumentos), `Registro` (consola + `resultados/<fecha>-<nombre>.txt`, con hilos, runtime, GC y afinidad), `Banco.Medir` (calentamiento, repeticiones, mediana y máximo, bytes asignados), `Hash` (FNV-1a 64 de arrays), `Rng` (xorshift con semilla inyectada), `Json` (carga de parámetros). Su propio `Banco.csproj` y `Directory.Build.props` (no importa el de la raíz). |
| `cargas/valle/` | Generador mínimo de valle (`Terrain.cs`, `ValleParams.cs`, `valle.params.json`, `Ejemplo.cs`). Lecho **monótono** de `spike-agua-metodo-unico`. |
| `godot/` | Plantilla Godot 4.7.2 mono: `project.godot`, `SpikeGodot.csproj`, `Directory.Build.props` (sin `TreatWarningsAsErrors` ni analizadores), escena con terreno de altura (`TerrainView`), cámara orbital (`OrbitCamera`), captura (`Capture`) y ejecución sin pantalla. |
| `scripts/` | `nuevo-spike.ps1` (copia la base) e `instalar-terrain3d.ps1` (descarga Terrain3D 1.1.0-stable al spike; no se versiona). |

## Cómo se usa
1. Lee `../catalogo.md` y las limitaciones de abajo.
2. Copia: `powershell -NoProfile -File "C:\GameDev\The Grass\prototypes\base\scripts\nuevo-spike.ps1" -Slug spike-<slug> [-Partes banco,valle,godot]`. Crea `prototypes/<slug>/sim` (banco), `sim/valle` (carga) y `godot/`, más `BASE-VERSION.txt` con la versión copiada. No sobrescribe una carpeta con contenido. `valle` exige `banco`.
3. En `sim/`: `dotnet build -c Release`, `dotnet bin/Release/net8.0/Banco.dll valle --size-m 2000 --cell 2 --seed 1`. Añade experimentos como `case` en `Program.cs`.
4. En `godot/`: `dotnet build`, luego `"C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --headless --path . --import` y `--headless --path . --quit-after 5 -- size=128`. Para una imagen hace falta ventana (no el renderizador headless): `... --path . -- capture=captura.png`.
5. Terrain3D, si hace falta: `scripts/instalar-terrain3d.ps1 -Slug spike-<slug>`.

La ejecución de Godot usa el ensamblado de **Debug** (`dotnet build` sin `-c Release`); si solo se compiló Release, Godot dice «Cannot instantiate C# script».

## Reglas
- **Se copia, nunca se referencia en vivo.** Cada spike trabaja sobre su copia.
- **Un spike no modifica `prototypes/base/`.** Si mejora o corrige una pieza, lo propone en su informe; la sesión principal la promociona y anota la versión nueva en `CAMBIOS.md`.
- **La ficha (o el informe) anota la versión de la base** copiada (`BASE-VERSION.txt`).
- **Una carga de prueba no se usa si el spike mide esa carga.** Un spike sobre el generador de terreno no usa `cargas/valle` como entrada; un spike sobre el agua sí puede, con las limitaciones de abajo.
- Valores de diseño en JSON, no en el código; la simulación recibe la semilla y no usa `Random` ni `DateTime` globales. (`Registro` usa `DateTime` solo para el nombre del fichero y la cabecera.)

## Limitaciones conocidas
- **`banco`**: la mediana y el máximo son de reloj de pared en un proceso; no aísla la máquina (la afinidad y el número de hilos son del que ejecuta). `bytes asignados` cuenta solo el hilo actual. El hash depende de la máquina y el runtime: vale para comparar dos ejecuciones en la misma, no entre PCs.
- **`cargas/valle`**: valle sintético de un solo cauce (eje x descendente, sinuosidad senoidal), sin afluentes, sin lecho real, sin erosión. Los valores son de las propuestas de las especificaciones, no de balance. Los parámetros internos del ruido (máscara de 12/20 m, colinas de 150 m / 6 m) están en el código como forma del generador, no como diseño.
  - **Límites del lecho monótono**: el lecho es plano a través del cauce y estrictamente decreciente en x (`BedAt`). `spike-agua-metodo-unico` validó con él una celda de 2 m y un cauce de 1,5 celdas (≤ 0,2 % del pico frente a la referencia de 0,5 m). **Solo se midió con celdas de 0,5 a 2 m y valles de 1 y 4 km**; 8 km no se midió con esta versión. El cauce mínimo es 1,5 celdas (`ChannelHalf` = máx(ancho/2, 0,75 celdas)). El ruido solo actúa fuera del cauce (máscara a partir de 12 m): las orillas son lisas. No hay cauce tallado de ancho menor que la celda (el canal fino necesita geometría aparte; ver catálogo, canal). La altura y la pendiente del lecho dependen solo de `x`: con `jitter_centro_m` alto el cauce puede acercarse al borde del mapa.
  - Terrenos generados por la versión del primer spike (lecho no monótono) retienen agua en el cauce: no usar los resultados de `resultados/A*` de `spike-terreno-agua-caminos` como referencia de fidelidad del agua.
- **`godot`**: el terreno es una malla CPU de un solo bloque sin colisión ni LOD: vale hasta unos 1000×1000 vértices; más allá o con edición, Terrain3D (catálogo). La captura exige un renderizador real. La cámara orbital no tiene límites de colisión. La plantilla no incluye agua, ni shaders, ni UI.
