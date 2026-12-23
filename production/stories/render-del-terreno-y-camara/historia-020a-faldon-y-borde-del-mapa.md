# Historia 020a: Faldón y borde del mapa sin línea oscura

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Implementada (2026-12-23, sesión r690; capturas pendientes, ver Evidencias). Antes: Lista (2026-12-22, sesión r623: 3 archivos de producción, 4 si el diagnóstico pide el sombreador, contados contra `main` en `74c2833c`; 019b-3 Hecha y la 028b-2 en `main` con sus capturas de color aceptadas). En serie con la 036 por `Terrain3DView.cs` y `ValleyView.cs`: la que vaya primero, la otra espera. Pide revisión del `godot-shaders-specialist` (toca el material del adaptador) y captura revisada por el usuario
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: la que dé la principal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
Parte 1 de 2 de la [020](historia-020-faldon-niebla-y-capturas.md). **Prioridad del usuario (2026-12-22)**: en la captura `production/informes/capturas/2026-12-18-render-028b-2-borde.png` no acepta la línea oscura fina del borde superior e izquierdo del mapa. Esta historia la quita y pone el faldón de ADR-0017 D6.

**Diagnóstico leído en el código (sin motor, por confirmar con captura):**
- La línea sale arriba y a la izquierda de la captura; si eso es el norte y el oeste (por confirmar con la orientación de la cámara de esa captura), es justo donde la rejilla del render **no** tiene margen: las 48 celdas de más de D125 están al este y al sur (2.048 frente a 2.000).
- El sombreador del terreno dibuja fuera de las regiones un suelo plano a altura 0 (`_background_mode = 1u`, `terrain_surface.gdshader:59` y `:421`; el adaptador no cambia `world_background`). Entre la última celda (cientos de metros de alto) y ese suelo hay una pared casi vertical de un vértice, en sombra: la línea.
- Además, el cálculo de normales lee la altura de la celda vecina del oeste y del norte (`terrain_surface.gdshader:548-551`: oeste en 548-549, norte en 550-551); en la primera fila y columna esa vecina está fuera y vale 0, lo que oscurece el borde aunque se quite el suelo plano.

**Permiso**: `src/Game/Valley/` (P-S), concedido por el usuario el 2026-12-17 (D128).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), requisitos visuales (borde del mapa)
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-46b
**Requisitos**: TR-render-001
**ADR**: ADR-0017 (estado: aprobado), D6 (faldón hasta `distancia_vision_m`, con la altura del borde, sin simulación, plantas ni agua) y nota del 2026-12-16 en D2 (margen de D125)
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game
**APIs de Godot**: `ArrayMesh` / `SurfaceTool`, `MeshInstance3D`, `StandardMaterial3D` (color de vértice); propiedad `world_background` del material de Terrain3D 1.1.0
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el faldón se genera una vez al cargar; solo el adaptador nombra Terrain3D.
- Prohibido: simulación, plantas o agua en el faldón; colores en el código (los del borde salen de la paleta de `data/`); modificar `src/Game/addons/terrain_3d/`.
- Límite: terreno ≤ 2 ms de GPU a la distancia máxima (lo mide la 020b).

## Criterios de aceptación
- [ ] CA-H020a-1 (revisión del usuario, 2026-12-22): desde el mismo sitio y con la misma semilla que `2026-12-18-render-028b-2-borde.png`, la captura **después** no muestra la línea oscura en ningún lado del mapa (norte, oeste, este, sur y las cuatro esquinas); captura antes y después, y una rasante (cámara baja mirando el borde) revisadas por el usuario.
- [ ] CA-H020a-2 (diagnóstico): antes de arreglar se anota en la ficha cuál de las dos causas da la línea (suelo plano a 0 fuera de las regiones, normales del borde o las dos), con una captura de cada prueba (`world_background` sin suelo; normales del borde sin la vecina de fuera). El arreglo es el mínimo que la quita. `[PREGUNTA: aplicada la recomendada: sin suelo de fondo (lo sustituye el faldón) y, si hace falta, el sombreador toma como vecina de fuera la propia celda del borde]`
- [ ] CA-H020a-3 (CA-46b): a la distancia máxima de la cámara se ve el valle entero; fuera del mapa se ve el faldón, a la altura de la celda del borde y con su color por sustrato, y el borde jugable se distingue (captura).
- [ ] CA-H020a-4 (margen de D125): las 48 celdas de más al este y al sur se ven a la altura de la celda del borde y enlazan con el faldón sin escalón, hueco ni parpadeo por superficies coincidentes, en el lado este, en el sur y en la esquina sureste (tres capturas, con la altura del borde anotada). Ni la simulación ni la generación cambian (punto del día 1 12:00 de SimCli igual: `b8dd4e089ab7259d`).
- [ ] CA-H020a-5: el faldón se construye una vez, tras el `Build` del terreno, desde la réplica del relieve y del sustrato (alturas y colores de las celdas del borde) y llega hasta `view_distance_m` de `data/game/camera/`; con la partida en marcha no se reconstruye ni reserva memoria por fotograma (se comprueba leyendo el código en la revisión y con la sonda de la 019c: sin cambio en las reservas por fotograma).
- [ ] CA-H020a-6: el `godot-shaders-specialist` (solo lectura) revisa el cambio de material o de sombreador y el faldón; sus hallazgos se arreglan o se anotan antes de Implementada. `Terrain3DIsolationTests` en verde.

## Notas de implementación
- `MapSkirt.cs` (nuevo, `src/Game/Terrain/`): una tira por lado, con un vértice por celda del borde (altura y color de esa celda) hacia fuera hasta `view_distance_m`, más las cuatro esquinas; material sin textura con color de vértice, que recibe la misma luz que el terreno. Un número de vértices acotado (4 × 2.000 × 2 en el mapa real) `[PREGUNTA: aplicada la recomendada: una fila por celda del borde para que el color siga al del terreno; si el coste de GPU no cabe, la 020b lo dirá y se agrupan celdas]`.
- El faldón se coloca con la misma media celda que el terreno (`draw_offset_m`, 027) para que no quede un hueco de medio metro entre ambos.
- `ValleyView` lo crea tras el `Build` (cuando `ValleyTerrainFeed.Built` pasa a verdadero), con la réplica y la paleta que ya tiene (`Start`).
- Sin regresión de la 019b-4 (recorte vertical del relieve) ni de la 013 (terreno interpuesto): el faldón no se tiene en cuenta en el picking (`TerrainPicker` no lo conoce).

## Fuera de alcance
- Niebla, barrido de zoom y medida de GPU (020b). Color de la niebla del ciclo de luz (ADR-0019).
- La lámina de agua que sale del mapa (`production/informes/decisiones-2026-12-23-capturas.md`, hallazgo 1): tiene su propio arreglo. Las capturas del borde se toman con la lámina visible.

## Archivos
- src/Game/Terrain/MapSkirt.cs (nuevo)
- src/Game/Valley/ValleyView.cs (de 019a: crea el faldón tras el `Build`)
- src/Game/Terrain/Terrain3DView.cs (sin suelo de fondo: `world_background`)
- src/Game/Terrain/terrain_surface.gdshader (solo si CA-H020a-2 lo pide: vecina de fuera = celda del borde)

3 archivos de producción, 4 con el sombreador.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: capturas con godot-mcp-runtime revisadas por el usuario y revisión del `godot-shaders-specialist` (excepción TDD de CLAUDE.md). Camino de las capturas sin ventana: el del puente de la 028b-2 (Godot lanzado a mano y `run_project attach:true`).
**Fallo inicial**: N/A (presentación pura)
**Verde final** (2026-12-23, sesión r690): `dotnet build` de `src/Game` sin avisos; `dotnet test tests/Presentation.Tests --filter Architecture|Terrain3DIsolation -m:1`: 67 superadas, 0 con error. Punto del día 1 12:00: no cambia la simulación ni la generación (solo se tocó `src/Game`); no se ha vuelto a ejecutar SimCli.

**Capturas: PENDIENTES (no hechas).** El puente de godot-mcp-runtime no enganchó (`run_project attach:true` falló dos veces, aunque Godot arrancó sin errores en el registro). Quedan sin hacer, para el usuario o una sesión con ventana: CA-H020a-1 (antes/después y rasante desde el sitio de `2026-12-18-render-028b-2-borde.png`, semilla 1, con la lámina visible), CA-H020a-3, CA-H020a-4 (este, sur y esquina sureste, con la altura del borde anotada) y la sonda de la 019c (CA-H020a-5, parte de memoria por fotograma). **Diagnóstico CA-H020a-2 sin captura:** se aplicaron las dos causas a la vez (sin suelo de fondo y vecina de fuera = el propio punto), según el diagnóstico leído en el código y confirmado por la lectura del especialista; no se probó cada una por separado, así que el «arreglo mínimo» no está demostrado con captura.

**Qué debe mirar el usuario:** que no haya línea oscura en N, O, E, S y esquinas; que sur y oeste del faldón tengan la misma luz que norte y este (el devanado se corrigió según el especialista, sin captura); que el color del faldón coincida con el del terreno en la costura (`VertexColorIsSrgb`); que no haya escalón ni hueco en la costura.

## Revisión de código
Revisión del `godot-shaders-specialist` (solo lectura, 2026-12-23, sin capturas): CON DEFECTOS, arreglados en la rama (el especialista no repasó los arreglos):
- **Serio, devanado** (`MapSkirt.cs`): con `CullMode.Disabled` sur y oeste se iluminaban con la normal invertida. Arreglado: devanado según el lado y `CullMode.Back` (si el devanado estuviera mal, la tira desaparecería: mirar en la captura).
- **Serio, vértices sin región** (`terrain_surface.gdshader`, `vertex()`): con fondo NONE seguían yendo a `ground_level` y bajaban hacia 0 junto al faldón. Arreglado: se descartan los vértices fuera de toda región (`_background_mode == 0u`) y no se mezcla con `ground_level`.
- **Medio, normales del borde norte y oeste**: la vecina de fuera daba 0. Arreglado con `get_height_or` (toma la altura del propio punto).
- **Medio, `world_background` con `shader_override`**: no confirmable por código (GDExtension binaria). Arreglado: también se fija `_background_mode` por nombre en `Terrain3DView.ApplySurfaceShader`.
- **Medio, costura con el margen de D125**: el faldón toma altura y sustrato de la celda del borde y el relleno de `TerrainRenderGrid` hace lo mismo (`Math.Min(..., last)`): coinciden por lectura; pendiente de la captura CA-H020a-4.
- **Menor, sin atender (anotado):** el faldón es estático: si el terreno se reconstruye (`ReleaseTerrain`) no se rehace, y no sigue cambios de color ni lleva humedad/rugosidad; sin `Dispose` explícito de la malla. Disparador: reconstruir el terreno con la partida en marcha o capas de información que repinten el borde.
Autorrevisión: una sola responsabilidad por clase, sin números de diseño ni colores en el código (alturas y colores salen de la réplica y la paleta de `data/`), faldón creado una vez tras `Built`, sin reservas por fotograma.

## Dependencias
- Depende de: [019b-3](historia-019b-3-camara-en-pantalla.md) (Hecha) y [028b-2](historia-028b-2-colores-por-sustrato-en-el-valle.md) (código en `main`, colores aceptados).
- Comparte `ValleyView.cs` y `Terrain3DView.cs` con la 036, 023b-1, 023b-2 y 023c: en serie.
- Desbloquea: [020b](historia-020b-niebla-y-gpu-del-terreno.md); y cierra el pendiente de CA-H028b-5 de la 028b-2.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: basta el punto del día 1.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
