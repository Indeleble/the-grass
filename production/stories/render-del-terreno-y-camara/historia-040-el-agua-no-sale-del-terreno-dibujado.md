# Historia 040: El agua no sale del terreno dibujado en el borde del mapa

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: S
> **Rama**: sesion/r703-render-040
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23

## Contexto
Origen: ficha 3 de `production/informes/diagnosticos/diagnostico-agua-2026-12-23.md`, reducida tras la [020a](historia-020a-faldon-y-borde-del-mapa.md) (revisión `previa-r690-render-020a.md`, apartado `ground_level`): el terreno ya no baja hacia `ground_level` en el borde y el faldón cubre fuera del mapa, así que no hay que tocar `terrain_surface.gdshader` ni `Terrain3DView.cs`. Queda lo propio del agua: `water_surface.gdshader` recorta la lámina en `[0, mapa]` (`:75-76`), pero el terreno dibujado empieza en media celda (`draw_offset_m`, 027) y el faldón del este y del sur arranca en `(WidthCells − 0,5)·cell`. En z=0 y x=0 queda una franja de agua de 1 m sobre el faldón, con un pequeño escalón, y en E y S otra de media celda.

**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (aprobado), borde del mapa; `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado) para la lámina
**Pruebas**: CA-H026-4 (lámina fuera del mapa, de la 026)
**Requisitos**: TR-render-001
**ADR** (aprobados): ADR-0010 D9 (el sombreador solo lee la textura; todo valor de diseño llega como uniform); ADR-0017 D6 (faldón sin agua)
**Ensamblado**: Game
**APIs de Godot**: sombreador `spatial` (`discard`)

## Criterios de aceptación
- [ ] **CA-H040-1**: la lámina se recorta a `[cell_side_m/2, map_cells·cell_side_m − cell_side_m/2]` en x y z, con los uniforms que ya existen (`map_cells`, `cell_side_m`); no se añade ningún uniform ni número en el sombreador. El desplazamiento debe ser **el mismo `draw_offset_m` del terreno** (uniform de `terrain_surface.gdshader`, que `Terrain3DView.cs` ya pasa) si el agua puede recibirlo sin archivos nuevos; si no, el sombreador lleva un comentario que justifique por qué es siempre media celda y que lo ate al del terreno.
- [ ] **CA-H040-2 (captura, usuario)**: con la semilla `development`, en el borde de entrada del río (z≈0) y en el de salida (z≈3995), con la cámara a 100, 400 y 1000 m y una rasante, ningún píxel de agua queda fuera de la silueta del terreno ni sobre el faldón, ni hay escalón visible en la costura. Las capturas se anotan con la distancia y el lado.
- [ ] **CA-H040-3 (no regresión)**: la lámina dentro del mapa no cambia (misma orilla y mismo calado en una captura de comparación en el centro del valle); el recorte sigue siendo el mismo `discard`, sin ramas ni muestreos nuevos (lo comprueba la revisión del especialista).
- [ ] **CA-H040-4**: el `godot-shaders-specialist` (solo lectura) revisa el cambio; sus hallazgos se arreglan o se anotan antes de Implementada. `Terrain3DIsolationTests` y la batería de `Presentation.Tests` en verde.

## Notas de implementación
- Solo cambia la condición del `discard` de `fragment()` y su comentario (por qué media celda: es lo que el terreno dibuja de verdad). Los vértices fuera del mapa siguen tomando la celda del borde con `clamp`.
- Si una captura mostrara que el recorte por fragmento deja un hueco de un triángulo, se anota; no se amplía el alcance.

## Fuera de alcance
- El terreno y el faldón (020a, hecha) y sus capturas pendientes (CA-H020a-1, -3, -4, -5).
- El caudal de partida y el reparto del régimen (hidrología [051](../hidrologia/historia-051-regimen-sobre-la-seccion-compuesta.md)).

## Archivos
- src/Game/Water/water_surface.gdshader

1 archivo de producción.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: capturas con godot-mcp-runtime revisadas por el usuario y revisión del `godot-shaders-specialist` (excepción TDD de CLAUDE.md). Sin ventana, las capturas se anotan como pendientes, nunca como hechas.
**Fallo inicial**: N/A (presentación pura)
**Verde final**: `dotnet test tests/Presentation.Tests -m:1` — 2310 pasan, 0 fallan. Cambio solo en `fragment()` de `water_surface.gdshader`: el `discard` recorta a `[cell_side_m/2, map_cells·cell_side_m − cell_side_m/2]` con los uniforms existentes. Sin ramas, muestreos ni uniforms nuevos.
**Capturas**: PENDIENTES (sesión sin ventana, no se han tomado). CA-H040-2 (z≈0 y z≈3995; 100, 400, 1000 m y rasante; semilla `development`) y la comparación del centro del valle de CA-H040-3 las revisa el usuario.
**Decisión propia**: el desplazamiento no llega al agua como `draw_offset_m` porque eso exigiría tocar `WaterSurfaceView.cs` (2.º archivo); se usa `cell_side_m/2` con comentario que lo ata al terreno (`TerrainRenderGrid.cs:36`).

## Revisión de código
Revisión del `godot-shaders-specialist` (solo lectura): APROBADA con un matiz y una sugerencia.
- Medio-menor, descartado: el recorte quita media celda de agua en E y S entre el último centro de celda y el borde. Es lo que pide la ficha (`[half, map − half]` en x y z; el faldón del E y del S arranca en `(W − 0,5)·cell`), por lo que CA-H040-3 se entiende como lámina dentro del valle. Se verá en la captura.
- Menor, propuesta: un test que compare `DrawOffsetMetres` con `CellSideMetres/2` para vigilar el acoplamiento (fuera de esta historia: es otro archivo de test y de `Presentation`).
- Sin ramas, muestreos ni uniforms nuevos; sin huecos por el `clamp` de los vértices ni por `depth_at`.

## Dependencias
- Depende de: [020a](historia-020a-faldon-y-borde-del-mapa.md) (integrada en `main`).
- Comparte `water_surface.gdshader` con la 026 y posibles pasadas de arte del agua: en serie con ellas.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: no cambia.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
