# Historia 028b-1: Colores por sustrato: puerto, rejilla y adaptador

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (027 y 028a ya Implementadas). /story-readiness del 2026-12-18 contra `main` en 10f30d6c: `ITerrainColourTarget`/`PaintColour`/`SubstratePalette` existen (028a); `TerrainRenderGrid` solo tiene `FillBlock` de alturas y `Terrain3DView`/`TerrainBuildSource` no tienen color: 4 archivos de producción confirmados. Comparte `Terrain3DView.cs` con la 019b-4 (recorte vertical, solo si encuentra trozos que faltan): no lanzar a la vez que ella. P-T en uso, sin concesión nueva en D127–D130 `[PREGUNTA: aplicada la recomendada: vigente]`. Sin hash montado ni soak; pide una captura de no regresión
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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [027](historia-027-media-celda-del-terreno.md) y [028a](historia-028a-paleta-y-puerto-de-colores-por-sustrato.md). No necesita la escena.
- Comparte `Terrain3DView.cs` con 019b-4 y 023b: en serie.
- Desbloquea: [028b-2](historia-028b-2-colores-por-sustrato-en-el-valle.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
