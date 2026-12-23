# Historia 088c0: Qué se dibuja de la zanja: su banda con la clase, sus textos y el fantasma hasta el cursor

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista (tras 086, 087a y 088b3)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r683)

## Contexto
**Origen**: decisión del usuario del 2026-12-23 (la zanja se dibuja como un camino). Lo que de verdad se reutiliza del dibujo de caminos es `PlanDrawing` (`src/Game/Tools/PlanDrawing.cs:113-141`): `Attach` y `Redraw(marks, pieces, ghost)` reciben un `PlanPieceSet` y unas `PlanMark` genéricas (contornos por clase, textos por clave), y la malla la corta `PlanPieceMesh` en el hilo de trabajo, sobre el relieve y sin rejilla (D37). No sirve `PlanMarkModel` (`PlanMarkModel.cs:24-79`: lee la red de caminos y las piezas de `RoadPlan`). Esta historia es el modelo puro que da a `PlanDrawing` lo que dibuja de la zanja; la 088c lo conecta.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 3 (cada parte con su clase), 18 («mientras se dibuja, la polilínea se prolonga hasta el punto bajo el cursor») y «Requisitos visuales y sonoros» (vista previa en vivo, sin rejilla).
**Pruebas**: CA-97 (solo el plano sin confirmar), CA-59c (el aviso a la vista).
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0017 (aprobado), D9 (piezas del plano); ADR-0016 (aprobado), D6; ADR-0011 (aprobado).
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] `DitchMarks.Of(plan, result)` da un `PlanPieceSet` con una pieza por trazo, cuyo contorno es `StrokeBand.Outline` (087a) con el ancho del plano, y su borde; la clase de la pieza es la de la parte del trazo en la `PlanEvaluation` (`Buildable`, `NotBuildable`; un aviso no cambia la clase). Test antes que la implementación (aserción que falla: la pieza de una zanja recta tiene los 4 vértices del rectángulo de la banda).
- [ ] Sin respuesta, calculando o con la consulta fallida, las piezas son `Unknown` (como en caminos).
- [ ] Una `PlanMark` por trazo con su clase, los metros del eje y las claves de texto de sus motivos por `TerrainRejectionTexts.Of` (088b3): la zanja de CA-59c lleva la de `segment_not_excavated`.
- [ ] Si `Outline` es `null` (quiebro muy cerrado o trazo que se cruza), el trazo se dibuja con una pieza por polígono de `StrokeBand.Polygons` `[PREGUNTA: aplicada la recomendada: se ven más oscuros donde se solapan; mejor eso que no ver la zanja]`.
- [ ] Fantasma (regla 18): `DitchMarks.Ghost(plan, cursor)` da la banda del último punto al cursor como pieza `Unknown` aparte (el `ghost: true` de `PlanDrawing` la pinta con el borde más tenue); sin trazo en curso, ninguna. No se evalúa `[PREGUNTA: aplicada la recomendada: el fantasma de caminos sí se evalúa (historia 046); en la zanja, solo se dibuja hasta que lo pida el juego]`.
- [ ] Mismas piezas mientras no cambian el plano ni la respuesta (la misma instancia, para que `PlanDrawing` no vuelva a pedir la malla, como `PlanMarkModel`).

## Archivos
Producción: 1 (≤ 5).
- src/Presentation/Tools/DitchMarks.cs (nuevo)
Tests: `tests/Presentation.Tests/Tools/DitchMarksTests.cs` (nuevo). La prueba de arquitectura ya deja nombrar `StrokeBand`: `TheGrass.Simulation.Geometry.` está abierta a `Presentation` (`ArchitectureTests.cs:25`, `:259`).

## Fuera de alcance
- El nodo que lo dibuja y la cota junto al cursor (088c). El contorno del relleno por área (089b) y la línea del muro (088d), que reutilizan esta clase.

## Deuda
- `comprobar-deuda.ps1`: ninguna EXACTA.

## Qué cambia en el hash, la huella y el soak
Nada. Sin soak.

## Dependencias
- Depende de: 087a (`StrokeBand`), 088b3 (textos), 086 (`TerraformingPlan`).
- Desbloquea: 088c.
- En paralelo con: 087, 088b y 088b2.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es de la 088c)
- [ ] /revisar-codigo aprobado.
