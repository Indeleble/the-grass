<!-- SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿caben terreno, instancias y luz en la tabla D11 de ADR-0017? (SP-8) / Fecha: 2026-12-06 -->
# Prototipo de SP-8: render del terreno, instancias, luz y sombras

Desechable. No entra en `src/` ni se copia hacia allí. Ficha: [`docs/30-investigacion/spike-render.md`](../../docs/30-investigacion/spike-render.md).

- **Base:** `prototypes/base` v1.1, parte `godot` (ver `BASE-VERSION.txt`); se quitaron `TerrainView.cs`, `OrbitCamera.cs` y `Capture.cs`, que no se usan.
- **Motor:** Godot 4.7.2 stable mono, Forward+ (Vulkan). **Terrain3D 1.1.0-stable** (MIT) descargado con la pieza de la base; no se versiona (`.gitignore`).
- **Hace falta ventana y GPU:** el renderizador headless no dibuja. Cada modo abre una ventana pequeña y dibuja en un `SubViewport` propio de 1920 × 1080.

## Reproducir
```powershell
# 1. Terrain3D (una vez; sin versionar)
powershell -NoProfile -File "<worktree>\prototypes\base\scripts\instalar-terrain3d.ps1" -Slug spike-render
# 2. Compilar (Godot ejecuta el ensamblado de Debug; el .csproj activa la optimización)
cd prototypes\spike-render\godot; dotnet build
# 3. La tanda entera (cada bloque en su propio proceso; resultados/AAAA-MM-DD-<bloque>.txt y capturas/)
powershell -NoProfile -File prototypes\spike-render\scripts\medir-render.ps1
#    Solo algunos bloques, o la pasada de humo (8 fotogramas, sin valor de medida):
powershell -NoProfile -File prototypes\spike-render\scripts\medir-render.ps1 -Solo t1,t4
powershell -NoProfile -File prototypes\spike-render\scripts\medir-render.ps1 -Humo
```
Un modo suelto: `Godot_v4.7.2-stable_mono_win64_console.exe --path prototypes\spike-render\godot --rendering-driver vulkan -- mode=t4 out=x.txt [size-km=4] [frames=300 passes=3 warm=120]`.

## Qué hay
| Archivo | Contenido |
|---|---|
| `godot/Rig.cs` | `SubViewport` 1080p con mundo propio, cámara de la especificación (FOV vertical 50°, plano cercano proporcional), sol, entorno; **medidor**: GPU del viewport (`ViewportGetMeasuredRenderTimeGpu`), **GPU del fotograma entero** (marca propia `sp8_process` al empezar `_process` → `vp_end` del motor, por `RenderingDevice.CaptureTimestamp`: incluye partículas y cómputo registrados en el fotograma), CPU del motor al dibujar, CPU propia (los `Ticks`), calentamiento, pasadas, mediana y p99 |
| `godot/Valley.cs` | Valle sintético (alturas `int32` en 0,1 mm, sustrato por celda); adaptador de Terrain3D (construcción desde la foto completa, subida por trozo de 16 × 16 por `SetHeight` o por `BlitRect`, una actualización por mapa); caminos: polilíneas, teselas de distancia con signo 128 × 128 por trozo de 32 m en un atlas + textura de índice |
| `godot/shaders/terrain.gdshader` | El sombreador mínimo de Terrain3D (MIT) + mapa de color (greybox) + caminos leídos de nuestras teselas + humedad |
| `godot/Instances.cs` | Lotes por bloque con `RenderingServer` (o nodos `MultiMeshInstance3D`), 2 aspectos × 3 niveles, rangos por píxeles; colonos con animación por textura de vértices en 3 lotes globales reescritos cada fotograma |
| `godot/Overlay.cs` | Malla de superposición por trozo con textura de índice (contorno de isla, relleno de capa), F2 en CPU, iconos de tamaño fijo en pantalla |
| `godot/Fx.cs` | Cielo (color, sombreador, procedural con radiancia), sol que gira, superficie del agua de sustitución, lluvia anclada a la cámara |
| `godot/TerrainModes.cs`, `InstanceModes.cs`, `LightModes.cs`, `FullFrame.cs` | Un modo por punto de la ficha (`t1`…`t9`, `i1`…`i9`, `l1`, `l3`, `l5`, `l6`, `l7`, `full` = T8 + L8, `l9`), escalera de degradación y `DegradationPolicy` (copia de ADR-0019 D6) |
| `scripts/medir-render.ps1` | La tanda única |

## Limitaciones conocidas
- El **solver del agua no se ejecuta**: su coste se suma con las cifras de SP-7b y ADR-0001 medidas en este portátil. La superficie del agua es de sustitución (malla de 512 × 512 con un sombreador sencillo).
- Plantas, colonos y edificios son greybox de primitivas; sin edificios ni montones. Los aspectos y umbrales son provisionales.
- `Presentation` (réplica, interpolación, paneles: 3 ms de CPU en D11) no se modela: la CPU propia medida es solo la de los colonos, el fantasma y el sol.
- La tanda del 2026-12-06 no guardó el CSV de `nvidia-smi` (la ruta con espacio no iba entre comillas; corregido después en el script, sin volver a medir): el reloj de la GPU durante la medida no quedó registrado.
- Los `.log` de cada bloque no se versionan (`resultados/.gitignore`): son casi enteros el aviso de cierre «Leaked instance dependency» de las instancias de `RenderingServer` que el prototipo no libera al salir.
- Una sola máquina (portátil del desarrollador, RTX 4070 Laptop). Las cifras de tiempo no valen para otra GPU sin repetir.
- Hallazgos de uso de Terrain3D 1.1.0 (ver ficha): sin ningún recurso de textura fuerza su vista de damero sobre el sombreador propio; `SetHeight` no marca la región como editada para `UpdateMaps(.., false)`.
