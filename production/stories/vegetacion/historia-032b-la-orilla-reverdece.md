# Historia 032b: La orilla reverdece en pantalla

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — espera a la 032 (contrastada por r1003, 2026-12-27: 4 archivos, 5 si hay que bajar la cuota; pasa a Lista al integrarla)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: historia/vegetacion-032b-la-orilla-reverdece
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Requisitos visuales»; «Fantasía del jugador»
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-41 (hierba)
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
- [ ] Donde hay hierba, el suelo se ve verde sobre el color de su sustrato, más cuanto mayor es h; sin hierba se ve como hoy.
- [ ] Con h fuera de los extremos de la curva de `terrain_view` (no tiene que empezar en 0 ni acabar en 1; 030b), la fuerza del color es la del extremo más cercano; sin hierba (h = 0) no hay tinte.
- [ ] La hierba agostada se ve pajiza y más rala; las tres situaciones (verde, agostada y suelo desnudo) se distinguen. Donde hay verde y seca, manda el verde `[PREGUNTA: aplicada la recomendada]` (épica, pregunta 13).
- [ ] La hierba rala de la arena (h 0,375 como mucho) se reconoce como verde a la altura normal de juego. En la grava (0,125) se anota cómo se ve. Decidido (usuario, 2026-12-24): la cobertura máxima se respeta (37 % en arena, 12 % en grava) y solo se refuerza el color (épica, pregunta 14).
- [ ] La franja de 2 a 4 m junto a una zanja con agua se distingue con la cámara a la altura normal de juego, sin dientes de sierra.
- [ ] La hierba se distingue también en gris, por la textura y no solo por el color.
- [ ] Los colores y la curva entre h y el color son los de `data/` (030b): cambiarlos allí cambia lo que se ve, sin tocar el código. Capturas sin hierba, verde y agostada, revisadas por el usuario.
- [ ] Rendimiento: se mide y se anota cuánto tarda en subir la cuota de verdor de un fotograma; si con la cuota de la 030b (`grass_uploads_per_frame_max`, 32) no cabe en los 2 ms de subida de ADR-0017, se baja la cuota. Con la cuota bajada, el test de vaciado de la 031 sigue en verde (a 4 km la cola se vacía antes de un día a 50x, unos 22 trozos por fotograma como mínimo); si la cuota que cabe en 2 ms no lo cumple, la historia para y lo dice con los números.

## Notas de implementación
- `godot-shaders-specialist` revisa antes de `Implementada`.
- Hierba con volumen (briznas): después del MVP.
- Las capturas de esta historia se hacen con datos de hierba de prueba, escritos en el juego en marcha con `run_script` del MCP (sin archivo de producción para ello); la escena real con agua es de la 039. Así no espera a hidrología.
- Aquí se crea la cola de la 031 en `ValleyView.Start` y se pasa a `ValleyTerrainFeed`. El aspecto llega a `Terrain3DView` por un método, con el tipo declarado en `GreeneryLookConversion.cs`, sin tocar `TerrainBuildSource.cs`.
- `Terrain3DView.cs` tiene 349 líneas: el enlace con el sombreador va como `TerrainRoadBinding` si crece, en un archivo propio. Ese archivo es el quinto de producción; si además hay que bajar la cuota (`terrain_view.jsonc`) serían 6: la historia para, lo dice y se parte.
- El test enlaza `GreeneryLookConversion.cs` en `Presentation.Tests.csproj`, como `SubstratePaletteConversion.cs`.
- La curva entre h y el color (030b) es lo que permite que una hierba rala se note sin tocar la simulación.

- De la 032c (2026-12-27): `ValleyView` debe dar **las dos cosas**, `ValleyConsumers.Greenery` y `TerrainBuildSource.Greenery`; sin la segunda no se pinta el verde inicial. Las texturas de la 032 no se han ejecutado todavía en el motor: esta historia las ejecuta y mide la subida.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Game/Terrain/terrain_surface.gdshader
- src/Game/Terrain/Terrain3DView.cs (da al sombreador las texturas de la 032 y el aspecto)
- src/Game/Valley/GreeneryLookConversion.cs (nuevo; de los datos de la 030b a lo que lee el sombreador)
- src/Game/Valley/ValleyView.cs
- data/game/terrain_view/terrain_view.jsonc (solo si hay que bajar la cuota)
- Test: tests/Presentation.Tests/Terrain/GreeneryLookConversionTests.cs (nuevo)

## Casos de prueba
Preparación: partida con la semilla de prueba y la escena de los criterios. Qué mirar y condición de paso: cada criterio, en captura.

## Evidencias
**Tipo**: Visual · **Exigido**: captura con godot-mcp-runtime en `production/informes/evidencias/vegetacion-032b/` y revisión del usuario anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 030b, 032.
- Desbloquea: 039.
- Conflictos: `ValleyView.cs` con herramientas 088d4b y 048 y caminos 038; `terrain_view.jsonc` con caminos 037.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
