# Historia 040: Una pasarela puesta se borra al instante

> **Épica**: caminos (`production/epics/caminos.md`); la lanza [pasarelas](../../epics/pasarelas.md) · **MVP**: sí
> **Estado**: En curso
> **Rama**: sesion/r1090-pasarela-borrar · **Última actualización**: 2026-12-28
> **Capa**: Funcionalidad · **Tipo**: Integración · **Estimación**: S-M
> **Origen**: pregunta 3 del plan de la pasarela; el usuario elige A el 2026-12-28.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9: desmantelar es una obra. En el MVP, sin colonos, es instantánea, como la construcción · **ADR**: ADR-0016 D2, ADR-0029 D3 (aprobados)

## Criterios de aceptación
- [ ] Con la herramienta de borrar, marcar una pasarela terminada o cortada y confirmar la quita entera en el paso siguiente: tablero y pilares.
- [ ] Tras borrarla crece la hierba como en terreno libre, se puede poner un acopio debajo y trazar otra en el mismo sitio.
- [ ] La malla desaparece de la vista (sale de la red publicada).
- [ ] La vista previa de borrar la marca como borrable; el texto, si lo hay, está en inglés y en español.
- [ ] Guardar, cargar y continuar da el mismo hash.
- [ ] Desmantelar un camino que no es pasarela se comporta como antes.

## Archivos (hasta 4)
`src/Simulation/Roads/EditRoadHandlers.cs`, `src/Presentation/Tools/RoadEditMarks.cs` y textos. Contar contra el código antes de empezar.

## Dependencias
038 integrada. Comparte `EditRoadHandlers.cs` con la 035.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.

## Evidencias
**Fallo inicial** (tests nuevos, con el código sin cambiar):
```
dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~SessionFootbridgeRemovalTests|FullyQualifiedName~EditRoadTests"
  EditRoadTests.DeletingOrDismantling_AFinishedFootbridge_DismantlesIt (4 casos): Assert.True() Failure, Expected: True, Actual: False
  SessionFootbridgeRemovalTests (Delete_…, AfterDeleting_…, ADeletedFootbridge_…): Assert.Equal() Failure, Expected: ReasonCode { Id = 0 }, Actual: ReasonCode { Id = 2 }
dotnet test tests/Presentation.Tests -m:1 --filter "FullyQualifiedName~RoadEdit"
  RoadEditMarksTests.AFinishedFootbridge_IsMarked (Built, Cut): Expected: None, Actual: NotErasable
  RoadEditMarksTests.AMarkedFootbridgeThatIsFinished_KeepsItsMark: Expected: 0, Actual: 1
```
