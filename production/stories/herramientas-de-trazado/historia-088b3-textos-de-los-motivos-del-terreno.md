# Historia 088b3: Textos de los motivos del terreno y lo que se dibuja de la zanja

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r683; tras la previa r684: absorbe la 088c0 (H8), que ya no existe, y dibuja las celdas efectivas (H1))

## Contexto
**Origen**: revisión previa de r680 (hallazgos 2 y 5) y decisión del usuario del 2026-12-23 (la zanja se dibuja como un camino). Dos partes de `Presentation` sin Godot, que van juntas porque la segunda usa la primera y entre las dos son 4 archivos: (1) los textos de los motivos del terreno; (2) el modelo puro que da a `PlanDrawing` lo que dibuja de la zanja (antes, historia 088c0, fundida aquí).
**Parte 1: textos.** Hoy no existe en `src` ninguna correspondencia de los códigos de `WorkOrderRejections` con los identificadores del glosario, y `PlanMarkModel.ReasonKeys` (`src/Presentation/Tools/PlanMarkModel.cs:40-60`) es solo de caminos: un motivo de terreno caería en `tools.reason.unknown`.
- **Código → identificador** (Simulation): `WorkOrderRejections.IdOf(ReasonCode)` en `ConfirmWorkOrder.cs`, añadido por la 087 (los 10 códigos del glosario; el 11, `wall_too_low`, lo añade la 088d0 en la misma tabla).
- **Identificador → texto** (Presentation): `TerrainRejectionTexts.Of(string id)` (nuevo, aquí) devuelve `tools.reason.<id>`; lo usan el resumen y el dibujo del terreno. No toca `PlanMarkModel` (de caminos). Un id desconocido (de un mod) da `tools.reason.unknown`.
- **Recuento por parte**: lo da el resumen genérico `PlanSummary`; no cambia.
**Parte 2: dibujo.** Lo que de verdad se reutiliza del dibujo de caminos es `PlanDrawing` (`src/Game/Tools/PlanDrawing.cs:113-141`): `Attach` y `Redraw(marks, pieces, ghost)` reciben un `PlanPieceSet` y unas `PlanMark` genéricas (contornos por clase, textos por clave), y la malla la corta `PlanPieceMesh` en el hilo de trabajo, sobre el relieve y sin rejilla (D37). No sirve `PlanMarkModel` (`PlanMarkModel.cs:24-79`: lee la red de caminos y las piezas de `RoadPlan`). **Lo dibujado es lo excavado (H1 de la previa r684):** la pieza de un trazo es el contorno de la unión de las celdas de `StrokeBand.Cells` (087a), que son las del comando, y no la banda de ancho exacto; sin bordes interiores entre celdas (D37: la rejilla no se ve). La 088c lo conecta.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3 (tabla: «tramo sin excavar»), 5 (texto de cada motivo), 18 («mientras se dibuja, la polilínea se prolonga hasta el punto bajo el cursor») y «Requisitos visuales y sonoros» (vista previa en vivo, sin rejilla); `mundo/terraformacion` (aprobada), tabla de motivos.
**Pruebas**: CA-76 (la parte de texto), CA-18 (texto de «no cambia nada»), CA-59c (texto del aviso), CA-97 (solo el plano sin confirmar).
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0027 (aprobado), textos; ADR-0017 (aprobado), D9 (piezas del plano); ADR-0016 (aprobado), D6; ADR-0011 (aprobado), `Presentation` sin Godot.
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] `TerrainRejectionTexts.Of` da una clave distinta para `plan_changes_nothing`, `segment_not_excavated` (su texto lleva el parámetro del motivo, la superficie sin excavar: «tramo sin excavar ({0} m²)»; nunca casillas, D37), cada uno de los 10 ids de `WorkOrderRejections` (recorridos con `IdOf` sobre los códigos 1-10), `wall_too_low` y `wall_too_high`; uno desconocido da la general. Test antes que la implementación (aserción que falla: la clave de `overlaps_work_order`).
- [x] Las dos lenguas (`en`, `es`) tienen todas esas claves (el validador de textos de `Presentation` en verde).
- [x] `wall_too_low` se comprueba aquí por su clave de texto, no por su código (el código 11 no existe hasta la 088d0, que añade el test por código).
- Sustituido por la 098 (usuario, 2026-12-26): `TrenchMarks.Of(plan, result)` da un `PlanPieceSet` con una pieza por trazo, cuyo contorno es el de la unión de las celdas de `StrokeBand.Cells` (las mismas que el comando), y su borde; la clase de la pieza es la de la parte del trazo en la `PlanEvaluation` (`Buildable`, `NotBuildable`; un aviso no cambia la clase). Si la unión tiene huecos o varias islas, una pieza por componente conexo. Test antes que la implementación (aserción que falla: la pieza de una zanja recta de 2 m alineada con la rejilla tiene los 4 vértices del rectángulo de sus celdas; con el eje desfasado media celda, el rectángulo es el de las dos filas, igual que las celdas del comando).
- Sustituido por la 098 (usuario, 2026-12-26): Lo dibujado es lo excavado: para cualquier plano de los tests, las celdas bajo `ShapeCells` de las piezas son exactamente `StrokeBand.Cells` (test de igualdad de conjuntos).
- [x] Sin respuesta, calculando o con la consulta fallida, las piezas son `Unknown` (como en caminos).
- [x] Una `PlanMark` por trazo con su clase, los metros del eje y las claves de texto de sus motivos por `TerrainRejectionTexts.Of`: la zanja de CA-59c lleva la de `segment_not_excavated`.
- Sustituido por la 098 (usuario, 2026-12-26): Fantasma (regla 18): `TrenchMarks.Ghost(plan, cursor)` da las celdas del último punto al cursor como pieza `Unknown` aparte (el `ghost: true` de `PlanDrawing` la pinta con el borde más tenue); sin trazo en curso, ninguna. No se evalúa `[PREGUNTA: aplicada la recomendada: el fantasma de caminos sí se evalúa (historia 046); en la zanja, solo se dibuja hasta que lo pida el juego]`.
- [x] Mismas piezas mientras no cambian el plano ni la respuesta (la misma instancia, para que `PlanDrawing` no vuelva a pedir la malla, como `PlanMarkModel`).

**Tests de los marcados** (precierre 2026-12-26): textos, `TerrainRejectionTextsTests` (`EveryId_HasADifferentKeyThatIsNotTheGeneralOne`, `TheTextOfAnUndugSegment_CarriesItsSurfaceInSquareMetres`, `AnUnknownId_HasTheGeneralText`, `EveryKey_IsInEachLanguage`); dibujo, `TrenchMarksTests` (`TwoStrokes_HaveAMarkEachWithItsOwnClassMetresAndReasons`, `WithoutAnAnswerOrWithAFailedQuery_ThePiecesAreUnknown`, `WhileNothingChanges_ThePiecesAreTheSameInstance`).

**Sin marcar:** los tres que piden las celdas de `StrokeBand.Cells` (contorno, «lo dibujado es lo excavado» y fantasma). La historia 098 los cambió a propósito: lo dibujado sigue la banda de la línea trazada (`4762b244`, `40047e5a`).

**Pruebas añadidas tras la previa de r855 (M1 y M2, 2026-12-26):** `TerrainRejectionTextsTests` exige ahora `{surface, number}` en `en` y `es`, y `TwoStrokes_HaveAMarkEachWithItsOwnClassMetresAndReasons` mira las dos `Marks` de dos trazos (clase, textos y metros). Pasan sin cambiar producción.

## Archivos
Producción: 4 (≤ 5).
- src/Presentation/Tools/TerrainRejectionTexts.cs (nuevo)
- src/Presentation/Tools/TrenchMarks.cs (nuevo; incluye el contorno de una unión de celdas)
- data/locale/en/tools.po
- data/locale/es/tools.po
Tests: `tests/Presentation.Tests/Tools/TerrainRejectionTextsTests.cs` y `TrenchMarksTests.cs` (nuevos); la prueba de arquitectura gana `WorkOrderRejections` en su lista y ya deja nombrar `StrokeBand`: `TheGrass.Simulation.Geometry.` está abierta a `Presentation` (`ArchitectureTests.cs:25`, `:259`).

## Fuera de alcance
- La barra de opciones y los textos de las subherramientas que no están en H3.
- El nodo que lo dibuja y la cota junto al cursor (088c). El contorno del relleno por área (089b) y la línea del muro (088d), que reutilizan `TrenchMarks`.

## Deuda
- `comprobar-deuda.ps1`: ninguna EXACTA de estos archivos.

## Qué cambia en el hash, la huella y el soak
Nada. Sin soak. Como cambia `data/locale`, la sesión pasa también las lentas de `Content`.

## Dependencias
- Depende de: 087 (`IdOf`), 087a (`StrokeBand`), 086 (`TerraformingPlan`).
- Desbloquea: 088c.
- En paralelo con: 088b y 088b2 (otros archivos). En serie con cualquier historia que toque `data/locale/*/tools.po`.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (commit `c513edc6`, con firmas que compilan): `TerrainRejectionTextsTests` falla en la aserción de la clave de `overlaps_work_order` (la firma devolvía la clave general `tools.reason.unknown`); `TrenchMarksTests` falla en la aserción de los 4 vértices del rectángulo de la zanja recta de 2 m (la pieza salía vacía).
**Verde final** (commit `c62d6b6c` y arreglo posterior de `TerrainRejectionTexts`): `Presentation.Tests` entera 2327/2327; `Simulation.Tests` rápidas 9247 correctas; lentas de `Content` 381/381; `dotnet format` sin cambios. Un fallo intermedio de `NoLiteralsInCodeTests` (clave por concatenación) se corrigió con un diccionario de claves literales.
**Pendiente**: sin captura (la 088c dibuja). `comprobar-deuda.ps1`: TD-368 (EXACTA, `ArchitectureTests.cs`) aceptada y no se cumple su disparador con 4 líneas añadidas; TD-479 (CARPETA) no aplica.

## Revisión de código
Autorrevisión: `src/Presentation` sin Godot; sin números de diseño; claves en `data/locale` en `en` y `es`; sin duplicación con `PlanMarkModel`. Sin hallazgos. Pendiente la revisión independiente previa a integrar.

Revisión independiente (`previa-r718-terreno-088b3`), 2 menores descartados con motivo:
1. `segment_not_excavated` sin parámetros (`TrenchMarks.cs:101`): se descarta. `TextKey` no lleva argumentos por diseño y el `{surface, number}` del `.po` lo exige `TerrainRejectionTextsTests.TheTextOfAnUndugSegment_CarriesItsSurfaceInSquareMetres`. Hoy nada muestra estos textos al jugador; la 088c, que dibuja, pasa `PlanReason.Parameters` al traductor.
2. Caché por `last.Plan.Equals(plan)` (`TrenchMarks.cs:33`): se descarta, no hay defecto. `TerraformingPlan` sobrescribe `Equals` y compara los trazos elemento a elemento (`TerraformingPlan.cs:48-57`), y `WhileNothingChanges_ThePiecesAreTheSameInstance` ya construye dos planes con arrays distintos y comprueba que el caché acierta.

## Decisiones del usuario para el cierre (2026-12-26)
- Los criterios de contorno por celdas, «lo dibujado es lo excavado» y el fantasma quedan sustituidos por los bordes rectos de la 098.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es de la 088c)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobadas por el usuario el 2026-12-26; bateria completa 2026-12-26-bateria-b (PASS).
