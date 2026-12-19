# Historia 027: Media celda del terreno dibujado, en el sombreador

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-18)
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
- [x] CA-H027-1: con un único pico en la celda (1000, 1000), celda de 2 m y cámara ortográfica cenital, el máximo se dibuja en (2001, 2001) m con un error menor de 0,1 m en X y en Z. Capturas antes (2000, 2000) y después, con la marca de referencia en (2001, 2001) y la medida anotada. — capturas 01 y 02
- [x] CA-H027-2: la misma medida, sin cambiar de resultado, con la cámara movida 3,5 m (Terrain3D recoloca su malla con la cámara) y en una celda junto a la unión de dos regiones (captura de cada caso). — capturas 03, 04 y 05
- [x] CA-H027-3: la altura dibujada en (2001, 2001) es la del pico en la réplica, sin rebajar: el desplazamiento mueve el punto y no promedia dos celdas vecinas (vista de perfil, con la altura medida frente a `TerrainHeightSampler`). — captura 06
- [x] CA-H027-4: con relieve en pendiente, la sombra y las normales acompañan a la forma desplazada, sin una banda de luz corrida 1 m (captura rasante). — capturas 07
- [ ] CA-H027-5: una edición subida con `UploadChunk` se dibuja en el sitio corregido (captura antes y después), y el margen de 48 celdas de D125 sigue dando la altura del borde. — **parcial**: la edición sí (08 y 09); el margen da la altura del borde en la celda 2030 y se hunde en las últimas celdas, igual que con el sombreador de serie (10; punto 4 de la revisión)
- [x] CA-H027-6: ya no queda en `Terrain3DView` la asignación de `position` que no tenía efecto, ni su comentario. — 3a38f202
- [x] CA-H027-7: lógica en `Presentation` con test antes (TDD): el desplazamiento en metros es la mitad del lado de celda (celda de 2 m → 1 m; celda de 1 m → 0,5 m), y la posición dibujada del punto de altura de la celda (x, z) coincide con el centro de celda que usa `TerrainHeightSampler`, también en (0, 0) y en la última celda. — `View/TerrainRenderGridTests`
- [x] CA-H027-8: `Terrain3DIsolationTests` sigue en verde.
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
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 1464 y Simulation 8135, 0 fallos (incluye `Terrain3DIsolationTests`). `dotnet format --verify-no-changes` y `tools/comprobar-premisas.ps1` sin hallazgos. No se ha tocado `Simulation` ni `data/`: sin lentas ni soak.

**Medidas** (2026-12-16, Godot 4.7.2 con ventana, godot-mcp en `attach`, escena temporal borrada; `production/informes/capturas/2026-12-16-render-027-*.png`). La posición es el centroide del corte horizontal del pico de 200 m a 180 m, en cámara ortográfica cenital; la escena de medida usa `cull_margin` 2000 por el punto 4 de la revisión de la 016.

| Caso | Esperado | Medido | Captura |
|---|---|---|---|
| Antes, celda (1000, 1000) | (2001, 2001) | (2000,000, 2000,000) | 01 |
| Después, celda (1000, 1000) | (2001, 2001) | (2001,000, 2001,000) | 02 |
| Cámara movida 3,5 m | (2001, 2001) | (2001,000, 2001,000) | 03 |
| Tras la unión de regiones, celda (1024, 1024) | (2049, 2049) | (2049,000, 2049,000) | 04 |
| Antes de la unión, celda (1023, 1023) | (2047, 2047) | (2047,000, 2047,000) | 05 |
| Altura de un pico de 8 m en (2001, 2001) | 8,000 m (`TerrainHeightSampler`) | 7,999 m | 06 |
| Cresta en x = 2001: dónde es vertical la normal | 2001 | 2001,00 (con las normales de serie: 2000,00) | 07 (y 07-…-sin-corregir) |
| Pico movido a la celda (1001, 1001) con `UploadChunk` | (2003, 2003) | (2003,000, 2003,000) | 08 y 09 |
| Margen D125, bloque de 100 m, celda 2030 | 100 m | 99,994 m | 10 |
| Margen D125, celda 2045 | 100 m | **73,6 m** (con el sombreador de serie, 65,6 m: defecto previo, ver revisión) | 10 |

Coste a 1920 × 1080, RTX 4070 portátil, material liso, tres tandas alternas de 600 fotogramas, **con el soak de la principal corriendo**: GPU 1,555 ms frente a 1,386 ms con el sombreador de serie (+0,17 ms); fotograma 1,95 ms frente a 1,78 ms (captura 11). Se midió antes de añadir `cull_margin` al adaptador.

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `terrain_surface.gdshader`, `Terrain3DView.cs`, `TerrainRenderGrid.cs`, `View/TerrainRenderGridTests.cs`
Tras premisas, batería rápida y formato en verde. TDD: 24d6d018 (test) antes que 10f48025 y 3a38f202. `godot-shaders-specialist`, una pasada de solo lectura: correspondencia texel-vértice, índices y signos de las normales centradas, rama `idx_fast`, costuras entre LOD y regiones, pases de sombra y orden `update` / `set_shader_param` correctos por lectura; un cambio obligatorio (1), arreglado.
1. La geometría salía 1 m de la AABB de sus mallas en +X y +Z. — Consecuencia: franjas recortadas en el borde de la vista o de la sombra. — Propuesta: arreglado en 4770c038 (`cull_margin` = desplazamiento). UNVERIFIED en pantalla: no se ha reproducido el recorte sin el margen.
2. Si el sombreador no cargaba, el desfase volvía sin aviso. — Consecuencia: terreno 1 m corrido en un export mal montado. — Propuesta: arreglado en 4770c038 (lanza).
3. Las normales que genera Terrain3D son diferencias hacia delante: con solo el desplazamiento, la luz de una cresta seguía corrida 1 m (CA-H027-4). — Consecuencia: relieve iluminado fuera de sitio. — Propuesta: arreglado en 3a38f202 (diferencias centradas, 4 lecturas más en la rama cercana). [PREGUNTA: aplicada la recomendada, corregirlas aquí; la ficha preveía que bastase con el desplazamiento.]
4. El fondo `FLAT` de Terrain3D funde a `ground_level` (0 m) las alturas junto al borde de la rejilla de regiones; pasa igual con el sombreador de serie. — Consecuencia: las últimas celdas del margen de D125 se hunden (100 m → 73,6 m en la 2045) y el borde oeste y norte del mapa, que coincide con el de la rejilla, queda afectado por el mismo fundido (por lectura, sin medir). — Propuesta: deuda (disparador: render 019 o 020, faldón); fuera del alcance de esta ficha.
5. `v_vertex` en este sombreador está en espacio de téxeles, y `get_height`, `get_intersection` y el instanciador de Terrain3D no conocen el desplazamiento. — Consecuencia: caminos o instancias corridos 1 m si parten de ellos. — Propuesta: deuda (disparador: render 023 y la primera historia que use el instanciador); avisado en la cabecera del sombreador.

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-016-adaptador-de-terrain3d.md (implementada) y production/stories/render-del-terreno-y-camara/historia-017-subida-por-fotograma.md (implementada; comparte `TerrainRenderGrid.cs`)
- Desbloquea: historia 019 de esta épica, que va después; cierra el punto 2 de la revisión de la 016

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-18 (cierre en lote) · **Evidencias**: 2026-12-18-bateria.md (commit 346b2e8a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-18 por orden del usuario (Cierra todo): capturas pendientes (016, 017, 027, 019a, 019b-3, 019b-4) aceptadas por el usuario; bateria 2026-12-18 PASS
