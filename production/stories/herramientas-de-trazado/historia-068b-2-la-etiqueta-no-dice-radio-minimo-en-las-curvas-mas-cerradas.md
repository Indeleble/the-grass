# Historia 068b-2: La etiqueta no dice «radio mínimo» en las curvas que bajan de él

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-27)
> **Rama**: sesion/r974-068b
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27

## Contexto
**Origen**: CA-H068b-8, partido de la [068b](historia-068b-las-curvas-de-dos-quiebros-juntos-bajan-del-radio-minimo.md) porque con él pasaba de 6 archivos.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11, «Dos quiebros muy juntos», y Preguntas abiertas, 23; `pruebas.md`, CU-05.

**Cómo está**: con la 068b las curvas de dos quiebros sin sitio salen con `IsAdjusted`, y `PlanMarkBuilder.MarkOfParts` añade `tools.reason.min_radius` a todo lo ajustado. La etiqueta dice «Limitada por el radio mínimo de este camino», y es falso: esas curvas quedan por debajo. Es solo el texto: el plano se construye bien.

## Criterios de aceptación
- [x] CA-H068b2-1 (era CA-H068b-8): la etiqueta del plano del caso mínimo de la 068b sale «Ajustada» sin `tools.reason.min_radius` (test en `tests/Presentation.Tests`; fallo inicial: sale el motivo). — `AStrokeWithTwoKinksTooCloseForTheMinimumRadius_IsAdjusted_AndDoesNotNameTheRadius`
- [x] CA-H068b2-2: un quiebro solo, abierto al radio mínimo, sigue diciendo `tools.reason.min_radius`; también si el mismo trazo tiene además dos quiebros juntos. — `AStrokeWithAKinkOpenedToTheMinimumRadius_IsAdjustedOrWorse`, `AStrokeWithAKinkAtTheMinimumRadiusBesideTwoWithoutRoom_StillNamesTheRadius`
- [x] CA-H068b2-3: si el evaluador da `min_radius`, la etiqueta lo dice como hoy. — `TheMinimumRadiusTheEvaluatorGivesForKinksWithoutRoom_IsStillSaid`

## Archivos (3)
- `src/Presentation/Tools/RoadPlanAssembler.cs`: conoce el radio mínimo; dice de cada parte ajustada si quedó por debajo (`ArcRadius.IsAtLeast`).
- `src/Presentation/Tools/PlanGhost.cs`: `SectionSource` lleva el dato.
- `src/Presentation/Tools/PlanMarkBuilder.cs`: añade el motivo solo si alguna parte ajustada llega al mínimo.

## Dependencias
068b. Conviene integrarlas juntas: con la 068b sola, el texto es falso en ese caso.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Evidencias
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanMarkStrokesTests"`: 1 falla, 14 pasan):
```
AStrokeWithTwoKinksTooCloseForTheMinimumRadius_IsAdjusted_AndDoesNotNameTheRadius: Assert.Equal() Failure: Collections differ
Expected: ["tools.class.adjusted"]
Actual:   ["tools.class.adjusted", "tools.reason.min_radius"]
```

**Verde final** (código en su último commit):
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3.062 y Simulation 10.844 (1 omitido); 0 fallan.
- Lentas de `Tools` de Presentation en Release: 4, 0 fallan.
- Sin cambios en `src/Simulation`, `src/Content` ni `data/`: no se pasan SimCli ni el hash.

**Archivos:** los 3 previstos. Sin deuda abierta en ellos (`comprobar-deuda.ps1`).

## Revisión de código
Pendiente de la revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-e.md (commit 56c23eaf5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: el usuario acepta las capturas de 085, 096, 097, 101, 101b, 149, 149b, 152 (con Terreno abriendose en Excavar) y 089b, y aprueba cerrar el lote de 20 (2026-12-27)
