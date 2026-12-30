# Historia 004: El suelo sin excavar (altura, color y hierba)

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Rama**: `sesion/r1095-campo-excavado` · **Última actualización**: 2026-12-28
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017 (aprobado; nota del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila 4.

## Criterios de aceptación
- [x] Para las casillas excavadas que cubre una forma se calcula el suelo «como si no hubiera zanja» (altura, color y hierba), rellenado desde los lados. Test antes. (`UndugGroundTests.Update_UnderAShape_*`, `_BetweenTwoSides*`, `_OfABatterCell*`)
- [x] Las casillas sin forma (zanjas de partidas viejas, rellenos, caminos) quedan como hoy. (`_OfATrenchWithoutShape_*`, `_RaisedAboveTheSides_*`, `_FilledBack_*`, `_LeavesThePublication_*`)
- [x] **En pantalla no cambia nada todavía**: lo calculado queda disponible y no se sube a Terrain3D hasta la 006, que es la que talla la zanja. Si no, las zanjas desaparecerían. (nada llama todavía a `UndugGround`; la réplica no se toca: `_UnderAShape_*`)
- [x] Sin cambios no recalcula ni reserva. (`_WithoutChanges_*`, `_ChangesFarAway_*`, `_WhenASideChanges_*`)

## Archivos (2)
`src/Presentation/View/UndugGround.cs` (nuevo), `DugField.cs` (dice qué casillas cubre una forma). No se tocan `ValleyTerrainFeed`, `TerrainUploadPump` ni `GreeneryFeed`: los conecta la 006.

## Dependencias
003.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.

## Evidencias
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~UndugGroundTests"`, con firmas vacías): 10 de 10 fallan con `System.NotImplementedException : 8`, p. ej. `Update_UnderAShape_GivesTheHeightColourAndGrassOfTheSides`.

**Verde final** (2026-12-28): `dotnet build` sin warnings; `dotnet format --verify-no-changes` limpio; `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 3584 de 3584 y Simulation 11289 con 1 omitida. Sin lentas ni soak: no cambia la simulación ni `data/`.

**Arreglos de la revisión previa** (2026-12-28):
- M2, fallo inicial: `Update_WithMoreChunksThanItsCap_LeavesTheRestForTheNextCalls`, se esperaba `[0]` y daba `[0, 1]`.
- m2: dos tests de caracterización del talud en `Covers`. El código ya era correcto; los dos fallan al romper su rama a propósito.
- Verde final: `UndugGroundTests` 13 de 13; rápidas de `TheGrass.sln`: Presentation 3591 de 3591 y Simulation 11289 con 1 omitida.
- M3, fallo inicial: `Update_WhenTheWholeMapChanges_SpendsItsCapOnlyOnChunksWithSomethingDug`, se esperaba `[12]` y daba `[]`.
- M3, verde final: `tests/Presentation.Tests` 3609 de 3609 en la segunda pasada. En la primera falló 1 test que no llegué a identificar y que no se repitió (posible intermitente). Simulation no se ha repetido: no se tocó.

## Decisiones propias
- Casillas que se rellenan: las que algún encargo excavó (`PublishedExcavation.Cells`) y o bien están en la banda de una forma que vale en ellas, o bien son talud del último encargo que las excavó, a no más del margen del borde de una forma suya que vale.
- Cada una es la media de las casillas de alrededor que nadie ha excavado, con peso 1/d⁶ (el del spike). El color es la media de los colores de la paleta, no de sustratos.
- Una casilla que queda por encima de lo que le daría el relleno no es un corte y se deja como está.
- El radio de búsqueda (8 casillas en el spike) llega como parámetro; `[PREGUNTA: aplicada la recomendada, va a data/ con los parámetros de la 005]`.
- El tope de trozos por llamada llega como parámetro (`chunksPerUpdate`), en una cola por orden de llegada; `[PREGUNTA: aplicada la recomendada, va a data/ con el radio, y el montaje llama a Update en cada fotograma]`.
- Las orillas del río no se publican, así que el cauce cuenta como origen del relleno junto a una zanja. `[PREGUNTA: aplicada la recomendada, se revisa con la historia 009]`.

## Revisión de código
Pendiente de la revisión independiente, que reparte la principal.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: capturas dadas por buenas sin verlas (los defectos saldran al jugar); decisiones menores sin recopilar
