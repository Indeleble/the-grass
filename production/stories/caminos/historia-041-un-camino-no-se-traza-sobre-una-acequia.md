# Historia 041: Un camino no se traza sobre una acequia ya construida

> **Épica**: caminos (`production/epics/caminos.md`) · **MVP**: sí
> **Estado**: En curso
> **Rama**: sesion/r1135-caminos · **Última actualización**: 2026-12-29
> **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Especificación**: `agua/obras-hidraulicas` (aprobada), regla 3 y CA-07 · **ADR**: ADR-0020 (aprobado)
> **Origen**: `production/informes/revisiones/previa-r1112-acequia-trazar.md`, «Lo que queda apuntado»: nada en `src/Simulation/Roads` mira los canales.

## Criterios de aceptación
- [ ] Confirmar un camino de tierra cuya huella pisa una celda con canal en alguna cara se rechaza entero, con su id de rechazo y sin cambiar nada. Test antes.
- [ ] Una pasarela sí puede cruzar una acequia; test.
- [ ] El plano del camino da el mismo motivo que el manejador.
- [ ] Sin acequias, el hash no cambia.

## Archivos
Por contar contra el código al empezar (práctica 1); si pasan de 5, se parte.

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
