# Historia 032: El verdor llega a la tarjeta gráfica

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: En curso (2026-12-27: 031 integrada; contrastada por r1003: 4 archivos)
> **Capa**: Presentación
> **Tipo**: Integración (el reparto en la textura, con test sin motor; el camino del motor se ve en la 032b)
> **Estimación**: M
> **Rama**: sesion/r1012-veg032
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Requisitos visuales»
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-41 (parte)
**Requisitos**: TR-veg-007
**ADR**: [ADR-0017](../../../docs/40-decisiones/adr-0017-render-del-terreno.md) — terreno en pantalla (estado: aprobado)
**Resumen del ADR**: 0017: el verde de la hierba es un canal de pintura del terreno con cuota y tope propios, repartido en fotogramas (D3, R21).
**Versión del ADR**: 0017 = 2026-12-07 (nota 2026-12-16)
**Ensamblado**: Game
**APIs de Godot**: Las de ADR-0017 D3 (a verificar en la historia)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la vista solo lee lo publicado.
- Prohibido: decidir nada de la simulación o usar azar propio.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] El adaptador del terreno guarda el verde y la seca de cada celda en texturas propias, no en la imagen de color de Terrain3D, y cumple el puerto `IGreeneryTarget` (031).
- [ ] Cada celda de un trozo cae en su sitio de la textura, también en los bordes del mapa y entre regiones: lo decide `GreeneryTextureSlots`, con test sin motor.
- [ ] Escribir un trozo no reserva memoria: imágenes y búferes se crean al construir. Reconstruir el terreno libera los anteriores.
- [ ] Sin fuente de verdor al construir, no se crean texturas y escribir un trozo da un error que lo dice.
- [ ] El suelo se ve igual que antes: nada lee todavía las texturas (captura antes y después).
- [ ] Rendimiento: sin impacto en el juego hasta la 032b, que conecta la fuente de verdor y mide la subida.

## Notas de implementación
- Sigue la forma de `RoadTileTextures` (render 023b-1). Ningún tipo de Terrain3D sale del adaptador (`Terrain3DIsolationTests`).
- `godot-shaders-specialist` revisa la 032 y la 032b juntas, antes de `Implementada` la segunda.
- `Presentation.Tests` compila `TerrainBuildSource.cs` enlazado: lo que se le añada solo puede usar tipos de `Presentation`.

## Fuera de alcance
- Pintar el suelo de verde: 032b.
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Presentation/View/GreeneryTextureSlots.cs (nuevo; el reparto de celdas en la textura, sin Godot, como `RoadTileSlots`)
- src/Game/Terrain/GreeneryTextures.cs (nuevo)
- src/Game/Terrain/Terrain3DView.cs
- src/Game/Terrain/TerrainBuildSource.cs
- Test: tests/Presentation.Tests/View/GreeneryTextureSlotsTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde para lo que no necesita el motor; captura del suelo sin cambios en `production/informes/evidencias/vegetacion-032/`.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~GreeneryTextureSlotsTests" -m:1`, con firmas que solo lanzan `NotImplementedException`: 16 de 16 fallan. Entre ellas, por aserción:

```
Write_AChunkOfAnotherSize_SaysHowManyCellsItHas(greenCells: 256, dryCells: 257)
   Assert.Throws() Failure: Exception type was not an exact match
   Expected: typeof(System.ArgumentException)
   Actual:   typeof(System.NotImplementedException)
Write_AChunkOutsideTheMap_IsRefused(chunk: 9)
   Expected: typeof(System.ArgumentOutOfRangeException)
   Actual:   typeof(System.NotImplementedException)
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 031.
- Desbloquea: 032b.
- Conflictos: ninguno abierto (render 023b-2 y 023c, Hechas).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
