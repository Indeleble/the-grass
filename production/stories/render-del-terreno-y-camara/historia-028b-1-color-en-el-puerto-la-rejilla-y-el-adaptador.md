# Historia 028b-1: Colores por sustrato: puerto, rejilla y adaptador

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Implementada (2026-12-18, sesión r285-render-028b-1; falta `/story-done`). Antes: Lista (027 y 028a ya Implementadas). /story-readiness del 2026-12-18 contra `main` en 10f30d6c: `ITerrainColourTarget`/`PaintColour`/`SubstratePalette` existen (028a); `TerrainRenderGrid` solo tiene `FillBlock` de alturas y `Terrain3DView`/`TerrainBuildSource` no tienen color: 4 archivos de producción confirmados. Comparte `Terrain3DView.cs` con la 019b-4 (recorte vertical, solo si encuentra trozos que faltan): no lanzar a la vez que ella. P-T en uso, sin concesión nueva en D127–D130 `[PREGUNTA: aplicada la recomendada: vigente]`. Sin hash montado ni soak; pide una captura de no regresión
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-028b-1-color-en-el-puerto-la-rejilla-y-el-adaptador
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
Parte 1 de 2 de la [028b](historia-028b-pintar-los-colores-por-sustrato.md): el adaptador sabe escribir colores, por trozos y en la construcción, y la rejilla del render sabe qué color lleva el margen. Todavía no se conecta a la partida.

**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), requisitos visuales
**Requisitos**: TR-render-001, TR-render-002, TR-terra-001
**ADR**: ADR-0017 (estado: aprobado), D2 con su nota del 2026-12-16 y D3 (pintura del terreno, P6)
**Resumen del ADR**: el trozo de color se escribe en la imagen de color de su región, igual que el de alturas, con una actualización por mapa y fotograma.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Presentation y Game
**APIs de Godot**: `Image.BlitRect`, mapa de color de Terrain3D 1.1.0 (nombres por comprobar en el complemento instalado)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo el adaptador nombra tipos de Terrain3D; escritura directa en la imagen de la región.
- Prohibido: `SetColor` píxel a píxel; colores en el código.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99).

## Criterios de aceptación
- [ ] CA-H028b1-1: `TerrainRenderGrid` rellena un bloque de colores (`PaintColour`) con la misma regla que `FillBlock` rellena alturas: las celdas fuera del mapa toman el color de la celda del borde más cercana, en el este, en el sur y en la esquina sureste. Tests antes que la implementación.
- [ ] CA-H028b1-2: `TerrainBuildSource` admite, opcional, la réplica de sustrato con su paleta; sin ella, `Build` hace lo mismo que hoy.
- [ ] CA-H028b1-3: `Terrain3DView` implementa `ITerrainColourTarget`; con paleta, `Build` escribe el color de la réplica entera (punto 1 de la revisión de la 028a: la construcción no pasa por la bomba), y `CommitUploads` pide el mapa de color solo en los fotogramas que han escrito color (punto 1 de la revisión inicial de la 017).
- [ ] CA-H028b1-4: `Terrain3DIsolationTests` sigue en verde y, sin paleta, el terreno se ve igual que antes (una captura).

## Archivos
- src/Presentation/View/ITerrainColourTarget.cs (de 028a: lo que falte para la construcción)
- src/Presentation/View/TerrainRenderGrid.cs
- src/Game/Terrain/Terrain3DView.cs
- src/Game/Terrain/TerrainBuildSource.cs

4 archivos de producción, contados contra `main` el 2026-12-17.

## Fuera de alcance
- Conectar la paleta a la partida, sombreador y capturas en color (028b-2).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación para CA-H028b1-1; captura de no regresión.
**Fallo inicial** (lo rellena /dev-story):
Con firmas que compilan (`FillColourBlock` vacío; `TerrainBuildSource.Colours` que siempre devuelve `null`), en `tests/Presentation.Tests`:
- CA-H028b1-1 `TerrainRenderGridTests.EveryCellOfTheGrid_IsPainted_WithTheColourOfTheNearestMapCell` (2 casos, mapa real 2000 y 80 × 48): `Cell (1, 0) is PaintColour { Red = 0, Green = 0, Blue = 0 }, not PaintColour { Red = 1, Green = 0, Blue = 1 }.` (commit `dd3d887a`).
- CA-H028b1-2 `TerrainBuildSourceTests.ASourceWithColours_CarriesTheFeedItWasGiven`: `Assert.Same() Failure: Values are not the same instance` (commit `310dbb15`); `ASourceWithoutColours_HasNoFeed` pasa antes y después (no regresión).
- CA-H028b1-3 (adaptador) no se puede probar en xUnit sin el motor: su comportamiento sin paleta se comprueba con la captura, y la parte con paleta queda para 028b-2 (que la conecta). Es el límite de la historia tipo Integración.
**Verde final** (lo rellena /dev-story):
- `dotnet test TheGrass.sln --filter "Category!=Slow"` en el proyecto Presentation: 1628/1628 (incluye `Terrain3DIsolationTests`); `dotnet build` 0 warnings; `dotnet format --verify-no-changes` limpio; `tools/comprobar-premisas.ps1` sin hallazgos. Simulation no se ha tocado (hash igual). Commits: `dd3d887a` test, `b0f416e5` feat rejilla, `310dbb15` test, `b6c8482a` feat adaptador.
- CA-H028b1-4, captura de no regresión: `production/informes/capturas/2026-12-18-render-028b-1-valle-semilla-1-sin-paleta.png` (Godot 4.7.2 con `--path` a este worktree, semilla 1, Debug, 1.152 × 648). **Qué debe mirar el usuario**: que es el mismo valle de `2026-12-18-render-019a-valle-semilla-1.png` (cauce con terrazas, relieve sombreado, plano gris de Terrain3D alrededor); está más alejada porque la cámara arranca cerca y se retiró con `Minus`. Sin paleta no hay color nuevo: debe verse igual que antes.

## Revisión de código
Fecha: 2026-12-18 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: TerrainRenderGrid.cs, TerrainBuildSource.cs, Terrain3DView.cs (filtro previo: `comprobar-premisas.ps1` sin hallazgos, batería rápida en verde)
1. El camino de color del adaptador no se ha ejercido contra el motor (la partida aún no pasa paleta): `color_map` de la región, el tipo de mapa `2` y la opacidad `128` de una región en blanco son lo que dicen la extensión y el sombreador, no una medición — Consecuencia: si el motor crea el mapa de color vacío o con otro formato, `BlitRect` no escribiría nada o fallaría en la primera partida con paleta — Propuesta: comprobarlo en 028b-2 (captura con paleta); no hay corrección que hacer aquí.
2. `Terrain3DView.cs` pasa de 260 a 295 líneas y `WriteColourBlock` repite la forma de `WriteBlock`; `WriteWholeColours` repite la conversión sustrato→color de la bomba — Consecuencia: ninguna hoy, es mantenimiento — Propuesta: deuda menor, extraer cuando entre un tercer tipo de mapa (control/agua).
3. Sin sugerencias de arquitectura ni de determinismo: sin `Godot` en Presentation, sin números de diseño nuevos (los dos valores técnicos del motor llevan su comentario), sin asignación por fotograma (nombres `StringName` y listas de argumentos estáticos, como pide render 030), `UploadScheduler` intacto.

## Dependencias
- Depende de: [027](historia-027-media-celda-del-terreno.md) y [028a](historia-028a-paleta-y-puerto-de-colores-por-sustrato.md). No necesita la escena.
- Comparte `Terrain3DView.cs` con 019b-4 y 023b: en serie.
- Desbloquea: [028b-2](historia-028b-2-colores-por-sustrato-en-el-valle.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
