# Historia 027: Media celda del terreno dibujado, en el sombreador

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: sesion/r219-render-027-media-celda
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
Defecto abierto en el punto 2 de la «Revisión de código» de la [016](historia-016-adaptador-de-terrain3d.md): Terrain3D 1.1.0 ignora la `position` del nodo, así que el `terrain.Set("position", …)` de `Terrain3DView.CreateTerrain` no hace nada. Medido el 2026-12-16 en Godot 4.7.2: un pico único en la celda (1000, 1000), con celda de 2 m, se dibuja en (2000, 2000) m en vez de en su centro, (2001, 2001). El relieve se ve 1 m corrido en X y en Z respecto a la simulación, `TerrainHeightSampler`, la cámara, los caminos y el agua.

Vía decidida por el usuario (2026-12-16): se corrige **en el sombreador del terreno**, que desplaza la muestra media celda.

**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), requisitos visuales
**Pruebas**: criterio de validación 1 de ADR-0017 (la altura que se ve en el centro de una celda es la de la simulación)
**Requisitos**: TR-render-001, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D1, D2 y D3
**Resumen del ADR**: un punto de altura por celda, situado en su centro; el terreno dibujado se desplaza media celda respecto al origen del mapa. Terrain3D, solo detrás de `ITerrainView`.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Game (y Presentation, para el valor del desplazamiento)
**APIs de Godot**: sombreador `spatial`; sustitución del sombreador de `Terrain3DMaterial` en Terrain3D 1.1.0 (nombres de propiedades y de uniformes por comprobar en el complemento instalado y en su documentación antes de escribir)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo el adaptador nombra tipos de Terrain3D; el terreno se toca solo a través de `ITerrainView`.
- Prohibido: modificar `src/Game/addons/terrain_3d/`; corregir el desfase moviendo la cámara, el agua, los caminos o el muestreo; números de diseño en el sombreador (el desplazamiento sale del lado de celda y entra como parámetro).
- Límite: 60 fps a 1080p en el equipo de desarrollo.

## Criterios de aceptación
- [ ] CA-H027-1: con un único pico en la celda (1000, 1000), celda de 2 m y cámara ortográfica cenital, el máximo se dibuja en (2001, 2001) m con un error menor de 0,1 m en X y en Z. Capturas antes (2000, 2000) y después, con la marca de referencia en (2001, 2001) y la medida anotada.
- [ ] CA-H027-2: la misma medida, sin cambiar de resultado, con la cámara movida 3,5 m (Terrain3D recoloca su malla con la cámara) y en una celda junto a la unión de dos regiones (captura de cada caso).
- [ ] CA-H027-3: la altura dibujada en (2001, 2001) es la del pico en la réplica, sin rebajar: el desplazamiento mueve el punto y no promedia dos celdas vecinas (vista de perfil, con la altura medida frente a `TerrainHeightSampler`).
- [ ] CA-H027-4: con relieve en pendiente, la sombra y las normales acompañan a la forma desplazada, sin una banda de luz corrida 1 m (captura rasante).
- [ ] CA-H027-5: una edición subida con `UploadChunk` se dibuja en el sitio corregido (captura antes y después), y el margen de 48 celdas de D125 sigue dando la altura del borde.
- [ ] CA-H027-6: ya no queda en `Terrain3DView` la asignación de `position` que no tenía efecto, ni su comentario.
- [ ] CA-H027-7: lógica en `Presentation` con test antes (TDD): el desplazamiento en metros es la mitad del lado de celda (celda de 2 m → 1 m; celda de 1 m → 0,5 m), y la posición dibujada del punto de altura de la celda (x, z) coincide con el centro de celda que usa `TerrainHeightSampler`, también en (0, 0) y en la última celda.
- [ ] CA-H027-8: `Terrain3DIsolationTests` sigue en verde.
- [ ] CA-H027-9: capturas en `production/informes/capturas/` revisadas por el usuario.

## Notas de implementación
- **Qué se desplaza.** Lo que se busca es que el vértice que lleva la altura del texel (i, j) quede en ((i + 0,5), (j + 0,5)) lados de celda. Desplazar solo la coordenada de lectura y dejar los vértices donde están daría en cada vértice la media de cuatro celdas: el pico saldría rebajado y ensanchado. CA-H027-3 distingue las dos cosas. Color, mapa de control y normales tienen que seguir a la misma correspondencia.
- Partida: sombreador propio en `src/Game/Terrain/`, derivado del que genera Terrain3D 1.1.0 (conservando su aviso de licencia) con el mínimo de líneas cambiadas, asignado por el adaptador. Anotar en el propio archivo de qué versión sale: al actualizar Terrain3D hay que volver a derivarlo.
- La cámara ortográfica de medida va en una escena temporal que no se versiona, como en la revisión de la 016. Puede hacer falta `cull_margin` (punto 4 de esa revisión, deuda de la 019).
- **Revisión del especialista**, como en la [026](historia-026-superficie-del-agua.md): además de `/revisar-codigo`, el sombreador, el material y el coste de GPU los revisa el agente `godot-shaders-specialist` (solo lectura: no edita), antes de pasar la historia a Implementada; su informe va a la sección `## Revisión de código`. Se le pide: correspondencia texel-vértice, normales, costuras entre niveles de detalle y entre regiones, recorte por AABB y coste frente al sombreador de serie. Esta ficha reclama ese agente: la sesión que la implemente lo lanza aunque la regla general sea sin subagentes.

## ADR-0017 D2
D2 dice que el terreno dibujado «se desplaza media celda (1 m) respecto al origen del mapa», sin nombrar el mecanismo; la suposición de que bastaba con mover el nodo está en el código y en la nota de la 016. Esta historia **no edita el ADR**. Propuesta para la principal (modo admin), que no bloquea: añadir a D2 que Terrain3D 1.1.0 ignora la `position` del nodo, que el desplazamiento lo hace el sombreador del adaptador, y que actualizar Terrain3D obliga a volver a derivar ese sombreador.

## Riesgos
- No se ha comprobado todavía que Terrain3D 1.1.0 deje sustituir su sombreador con lo necesario desde C#. Si no se puede sin tocar el complemento, parar y consultar.
- El recorte y el nivel de detalle de Terrain3D se calculan sin el desplazamiento: pueden aparecer costuras o trozos recortados en el borde de la vista.
- La 023 (caminos pintados en el terreno) y la 020 (faldón) trabajan sobre este mismo material: tienen que partir de este sombreador.

## Fuera de alcance
- Colores por sustrato, caminos, faldón y niebla.
- El rango de alturas de recorte de Terrain3D (punto 4 de la revisión de la 016).
- La medida de subida por fotograma (ficha 017).

## Archivos
- src/Game/Terrain/terrain_surface.gdshader (nuevo)
- src/Game/Terrain/Terrain3DView.cs
- src/Presentation/View/TerrainRenderGrid.cs
- tests/Presentation.Tests/View/TerrainRenderGridTests.cs

3 archivos de 6, sin contar los de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: capturas con godot-mcp-runtime y revisión del usuario; test xUnit antes que la implementación para CA-H027-7 (el sombreador es la excepción TDD de CLAUDE.md).
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Tests.View.TerrainRenderGridTests"`, con `DrawOffsetMetres` declarada y sin valor: 5 fallan, 2 pasan (la celda (0, 0) con 2 m y con 1 m, que ya cae en la franja plana del borde).
- `TheDrawOffset_IsHalfTheCellSide(2, 1)`: `Assert.Equal() Failure: Expected: 1, Actual: 0`
- `TheDrawOffset_IsHalfTheCellSide(1, 0,5)`: `Assert.Equal() Failure: Expected: 0,5, Actual: 0`
- `TheDrawnPointOfACell_IsTheCentreTheSamplerReads` en (2, 17, 9), (2, 31, 31) y (1, 31, 31): `Assert.Equal() Failure: Expected: 200, Actual: 50` (la media de cuatro celdas)
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-016-adaptador-de-terrain3d.md (implementada) y production/stories/render-del-terreno-y-camara/historia-017-subida-por-fotograma.md (implementada; comparte `TerrainRenderGrid.cs`)
- Desbloquea: historia 019 de esta épica, que va después; cierra el punto 2 de la revisión de la 016

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
