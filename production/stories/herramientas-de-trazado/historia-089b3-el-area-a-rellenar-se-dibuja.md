# Historia 089b3: El área a rellenar se dibuja con la forma trazada

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-27)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r975-089b3
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r952: ficha nueva, tercera parte de la 089b)

## Contexto
**Origen**: tercera parte de la 089b. El criterio antiguo pedía dibujar celdas y contradecía D37: se dibuja la forma.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 7, 18 («se cierra hasta el punto bajo el cursor») y 19 (cota absoluta); «La rejilla nunca se ve» (D37).
**Requisitos**: TR-trazado-007, TR-trazado-010. **ADR**: ADR-0016 (aprobado), D6; ADR-0017 (aprobado), D9.
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (`5ef472044`)
- `TrenchMarks.Build` y `Ghost` dibujan siempre la banda de `StrokeBand.Outline` (`TrenchMarks.cs:47-78`); con ancho 0, nada.
- `TrenchSight.PlanOf` (`TrenchSight.cs:133`) arma siempre `Excavate` + `Line`; `Excavates` limita el fantasma a Excavar y calla el «calculando» con otra subherramienta (`:73,101,111`). `SizeText` (`:51`) solo escribe ancho y profundidad.

## Criterios de aceptación
- [x] CA-H089b3-1: un área da las piezas de `SimplePieces` (089b0) con la clase de su parte y una marca con sus motivos; los vértices son los del trazo, sin casillas. Test antes (aserción que falla: `Assert.Single(set.Pieces.Pieces)` con un cuadrado). (AreaMarksTests.AnArea_HasThePieces…, AreaSightTests.AnArea_IsDrawnWithItsShape)
- [x] CA-H089b3-2 (M5 y M6): la pajarita y el caso con hueco de la 089b0 (CA-2 y CA-4) dan piezas que `PlanPieceMesh.Of` corta enteras (`Failure` nulo) con lados partidos cada 2 m; el hueco queda sin dibujar y los cortes interiores no salen en `Border`. (AreaMarksTests.ACrossedArea_IsCutWhole…, TheHoleOfAnArea_IsNotDrawn)
- [x] CA-H089b3-3 (fantasma): con dos o más vértices y el cursor sobre el suelo, el fantasma es el polígono entero cerrado hasta el cursor, con la clase de la última respuesta del área en curso o desconocida si no hay. Mientras se ve, las piezas del área en curso no se dibujan además (no se oscurece); sus textos siguen. Sin cursor, vuelven sus piezas. (AreaMarksTests.TheGhostOfAnArea…, AreaSightTests.WhileTheGhostShows…, TheGhost…LastAnswer)
- [x] CA-H089b3-4 (primer lado): con un solo vértice, el fantasma es una línea hasta el cursor: una banda del ancho mínimo de trazo (`min_stroke_width_m`, que da `FillOptions`). Con el cursor sobre el vértice, nada; ningún caso lanza excepción. Con dos vértices o más que no cubren nada, el fantasma es la banda del ancho mínimo por los puntos puestos; sin cursor, también si el área no se conserva en el dibujo. `[PREGUNTA: aplicada la recomendada: sin ella el primer clic no se vería]` (AreaMarksTests.TheFirstSideOfAnArea…, AGhostOfOneVertexThatCoversNothing_IsEmpty, AGhostOfTwoVerticesThatCoversNothing…, AreaSightTests.WithOneVertex…, WithoutCursor_AnAreaOfTwoVertices…)
- [x] CA-H089b3-5 (texto junto al cursor): con Rellenar y plano vacío, la cota del suelo bajo el cursor; desde el primer vértice, la cota en vigor («120,75 m», dos decimales, `QuantityFormatter`). Solo se reescribe cuando cambia lo mostrado. Con una zanja pendiente y Rellenar elegido, no hay fantasma ni texto. (AreaSightTests.WithAnEmptyPlan…, FromTheFirstVertex…, WithAPendingTrench…)
- [x] CA-H089b3-6: con el plano pendiente visto desde otra subherramienta de terreno, «calculando» se dice igual que en la suya (089b2, CA-5); se reescribe `WithAnotherSubTool_AChangedPlanHasNoClassAndSaysNothing` (`TrenchSightTests.cs:106`), que fijaba lo contrario. Desde Caminos sigue tenue y «pendiente» (096). (AreaSightTests.WithAnotherSubTool_APendingArea…, TrenchSightTests.WithAnotherSubTool_AChangedPlan…)
- [x] CA-H089b3-7: la zanja se dibuja igual: el resto de `TrenchMarksTests.cs` y `TrenchSightTests.cs` pasa sin tocar aserciones. El plano dibujado se arma con la función de `TerrainTool` de la 089b2, sin duplicarla. (TrenchMarksTests y TrenchSightTests en verde; TrenchSight usa TerrainTool.PlanOf)

## Archivos
Producción: 3 (≤ 5).
- src/Presentation/Tools/TrenchMarks.cs
- src/Presentation/Tools/TrenchSight.cs
- src/Presentation/Tools/FillOptions.cs (`GroundLevelAt`: la cota antes del primer vértice)

Tests: `tests/Presentation.Tests/Tools/AreaMarksTests.cs`, `AreaSightTests.cs` (nuevos) y `TrenchSightTests.cs`. Los nombres `Trench*` se quedan: cambiarlos toca el nodo y el montaje.

## Fuera de alcance
La diferencia mínima y máxima con el terreno; que dos áreas solapadas no se oscurezcan (101).

## Deuda
`comprobar-deuda.ps1` (r952): ninguna EXACTA ni CARPETA en `src/Presentation/Tools/`.

## Qué cambia en el hash, la huella y el soak
Nada. Sin soak.

## Dependencias
- Depende de: 089b0, 089b1 y 089b2.
- En serie con: 088d2 (`TrenchSight.cs`) y 101 (`TrenchMarks.cs`).
- Desbloquea: 089b.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~AreaMarksTests|FullyQualifiedName~AreaSightTests|FullyQualifiedName~TrenchSightTests|FullyQualifiedName~TrenchMarksTests" -m:1` → 19 fallan, 52 pasan. `AreaMarksTests.AnArea_HasThePiecesOfItsShapeAndAMarkWithItsClassAndReasons`: `Assert.Single() Failure: The collection was empty`; `TheHoleOfAnArea_IsNotDrawn`: `Expected: 1 Actual: 0`; `AreaSightTests.AnArea_IsDrawnWithItsShape`: `Expected: 3 Actual: 7` (el área se dibujaba como banda de zanja); `TrenchSightTests.WithAnotherSubTool_AChangedPlanHasNoClassAndSaysItIsCalculating`: sin textos, esperado `tools.status.calculating`; `LevelText`: `NotImplementedException`.
**Verde final** (lo rellena /dev-story): `dotnet build TheGrass.sln` sin warnings, `dotnet format --verify-no-changes` limpio y `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → 0 fallan (Presentation 3082, Simulation 10797 y 1 omitida). Sin lentas: solo cambia Presentation.
**Verde tras el arreglo de la previa** (código de `7262e0531`, 2026-12-27): `dotnet build TheGrass.sln -m:1` → 0 advertencias y 0 errores; `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Tools" -m:1` → 0 fallan, 1135 pasan.

**Para la 089b** (cableado): el nodo llama `TrenchSight.LevelText(ground)` junto al cursor con Rellenar (`SizeText` con Excavar) y pide el fantasma también con Rellenar.

## Revisión de código
Repaso propio (`r975`, `a11f83704`..), sin defectos abiertos. `comprobar-premisas` sin hallazgos; `comprobar-deuda` sin deuda. Pendiente la revisión independiente antes de integrar.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (se mira en la 089b)
- [ ] /revisar-codigo aprobado.

**Decidido por el usuario el 2026-12-27:** las siete recomendadas del relleno (confirmar desde cualquier subherramienta; el plano rechazado avisa al momento y vuelve al terminar o descartar el relleno; no cambia de subherramienta; cada área conserva su altura; la siguiente empieza a la de la anterior; línea fina hasta el cursor tras el primer clic; escribir la cota, cuentagotas, rectángulo y muro, para después). Las `[PREGUNTA: aplicada la recomendada]` sobre ellas quedan resueltas.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-e.md (commit 56c23eaf5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: el usuario acepta las capturas de 085, 096, 097, 101, 101b, 149, 149b, 152 (con Terreno abriendose en Excavar) y 089b, y aprueba cerrar el lote de 20 (2026-12-27)
