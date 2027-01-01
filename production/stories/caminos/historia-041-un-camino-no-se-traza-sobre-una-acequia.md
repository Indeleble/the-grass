# Historia 041: Un camino no se traza sobre una acequia ya construida

> **Épica**: caminos (`production/epics/caminos.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Rama**: sesion/r1135-caminos · **Última actualización**: 2026-12-29
> **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Especificación**: `agua/obras-hidraulicas` (aprobada), regla 3 y CA-07 · **ADR**: ADR-0020 (aprobado)
> **Origen**: `production/informes/revisiones/previa-r1112-acequia-trazar.md`, «Lo que queda apuntado»: nada en `src/Simulation/Roads` mira los canales.

## Criterios de aceptación
- [x] Confirmar un camino de tierra cuya huella pisa una celda con canal en alguna cara se rechaza entero, con su id de rechazo y sin cambiar nada. Test antes. (`Build_ADirtRoadOntoACellWithACanal_IsRefusedWholeAndChangesNothing`, `Build_ADirtRoadBesideTheCellsOfACanal_IsAccepted`, `Evaluate_AJunctionWhosePlatformReachesACellWithACanal_IsNotBuildable`)
- [x] Una pasarela sí puede cruzar una acequia; test. (`Build_AFootbridgeAcrossADitch_IsAccepted`)
- [x] El plano del camino da el mismo motivo que el manejador. (`Preview_OverACapture_GivesTheReasonAndTheFingerprintOfTheHandler`)
- [x] Sin acequias, el hash no cambia. (SimCli semilla 1, día 1 12:00: `53c88b320adbd892`, el de referencia)

## Archivos
5 de producción:
- `src/Simulation/Roads/RoadPlanReasons.cs` — razón `on_ditch`.
- `src/Simulation/Roads/RoadPlanEvaluator.cs` — la comprobación, sobre la franja y las plataformas.
- `src/Presentation/Tools/PlanMarkBuilder.cs` — clave de texto.
- `data/locale/en/tools.po`, `data/locale/es/tools.po` — texto.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] El rechazo es el genérico `BuildRoadRejections.NotBuildable` y el motivo lo da la parte del plano (`on_ditch`), como los demás defectos de un camino.
- [PREGUNTA: aplicada la recomendada] La huella son las celdas de la franja (las que cruza el eje incluidas) y las de las plataformas de sus uniones; una celda cuenta si tiene canal en cualquiera de sus cuatro caras (`IsColumnLocked`).
- [PREGUNTA: aplicada la recomendada] Los pilares de una pasarela no se miran: la pasarela entera queda libre. Un pilar puede caer en una celda con canal.
- También se aplica al mover un nodo, que usa el mismo evaluador.
- Texto: «Pisa una acequia o su borde: solo una pasarela puede cruzarla» / «It runs onto a ditch or its edge: only a footbridge can cross one».

## Dependencias
obras-hidraulicas 006.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SessionRoadOverDitch"`; 4 fallan, 3 pasan, que son los casos «se acepta»):
```
Build_ADirtRoadOntoACellWithACanal_IsRefusedWholeAndChangesNothing (dos casos): Assert.Equal() Failure  Expected: NotBuildable  Actual: Buildable
Preview_OverACapture_GivesTheReasonAndTheFingerprintOfTheHandler: Assert.Contains() Failure: Filter not matched  Collection: []
Evaluate_AJunctionWhosePlatformReachesACellWithACanal_IsNotBuildable: Assert.Contains() Failure: Filter not matched  Collection: []
```
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadToolInputReasonTexts|FullyQualifiedName~PlanMarkModel"`:
```
EveryReasonCodeOfTheEvaluator_HasATextInEachLanguage(on_ditch): 'tools.reason.on_ditch' has no text in 'en'.
EveryReasonCodeOfTheEvaluator_HasItsOwnKey(on_ditch): Expected "tools.reason.on_ditch"  Actual "tools.reason.unknown"
```
**Verde final** (commit `16a700616`):
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Simulation 11641 pasan, 0 fallan, 1 omitido; Presentation 3748 pasan, **1 falla**: `RoadToolFeedTests.AFrameWithMarks_AndNothingNew_AllocatesNothing` (368 bytes). Ajeno: falla igual con `src` y `data` de main `948395e50`.
- Lentas en Release de `Roads`, `Session` y `SimCli`: 96/96.
- `dotnet format --verify-no-changes` sin cambios.
- SimCli Release, semilla 1, 1 día, con río: día 1 12:00 `53c88b320adbd892`, 24:00 `0c6d60f624eafa2c`; sin rechazos ni violaciones de conservación.

## Revisión de código
Revisión independiente r1139 (solo lectura, 2026-12-29): `production/informes/revisiones/previa-r1135-caminos.md` (en `main`), sobre la punta `b0dd3734e`.
- Código sin defectos; deuda solucionable pendiente: 0.
- Un hallazgo menor: faltaba esta sección.
- Apuntado: TD-497 (`RoadPlanEvaluator.cs` pasa de 400 líneas), con historia herramientas-de-trazado 090.
- Aparte del veredicto, el test `AFrameWithMarks_AndNothingNew_AllocatesNothing` dependía del orden de los tests (defecto de `main`): se calienta con un segundo fotograma en esta rama.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores sin recopilar; soak de 10 dias no repetido desde caminos 041
