# Historia 043: El imán: punto resuelto y anclas a nodos y tramos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
> **Rama**: sesion/r562-043
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19 (recuento real tras la revisión previa, hallazgo 2)

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`: el usuario no tiene imán ni respuesta del enganche. Hoy `ToolOptions.Magnet` existe (`src/Presentation/Tools/ToolOptions.cs:10`) pero nadie lo lee; `RoadToolInput` pone el punto del terreno tal cual y `RoadPlanAssembler.SectionOf` crea cada `StrokePoint` sin ancla (`RoadPlanAssembler.cs:36`), así que un trazo nunca se une a un nodo por el imán (solo por las reglas de proximidad del evaluador).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 «Punto resuelto», «Imán» (umbral en píxeles y en metros, `separacion_nodos_min_m`, nodo gana a tramo, después el más cercano en pantalla, después el identificador menor; el último nodo del trazo no es candidato; «suspender imán»; opción desactivada), «Trazar desde lejos» (`metros_por_pixel_max_trazado`: no engancha) y «Clic sobre lo propio»; regla 9 (el imán se activa al abrir la herramienta).
**Prototipo**: `prototypes/alineacion-trazado/INFORME.md`, hallazgo 5 (orden nodo > cruce guía–tramo > pie en el tramo; el cruce con la guía es de la 049) y C8 (el imán lleva la perpendicular a 0,0000 m del tramo).
**ADR**: ADR-0016 (aprobado) D10: `Presentation` busca candidatos en la red publicada con el índice por trozo y `ClosestPointOnAxis`, mide en píxeles con la proyección del fotograma y entrega **un ancla** (id de nodo, o id de tramo y punto del eje en `Mm2`); el comando lleva identificadores y milímetros, nunca píxeles. D2: el punto resuelto se redondea al milímetro una sola vez.
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H043-1: una clase sin Godot (nombre provisional `RoadMagnet`) recibe el punto del suelo, la proyección del fotograma, la red publicada (`PublishedRoadNetwork.SectionsNear` y `AxisQueries.ClosestPointOnAxis`), los nodos y tramos del propio plano y sus parámetros (un registro propio de `Presentation` con los valores de la 042: `Presentation` no referencia `Content`; la 045 los copia), y devuelve el punto resuelto y su ancla: nodo, tramo con punto del eje, punto del propio plano, o ninguna.
- [ ] CA-H043-2: un candidato engancha si está a ≤ `snap_distance_px` en pantalla y ≤ `max_snap_distance_m` en el suelo, o a menos de `min_node_spacing_m` en el suelo (a 2,00 m exactos no engancha por esta vía); un pie sobre un tramo a menos de `min_node_spacing_m` de un nodo engancha al nodo. Tests en la frontera de cada umbral.
- [ ] CA-H043-3: entre varios candidatos gana el nodo; después, el más cercano en pantalla; después, el de identificador menor. El último nodo del trazo en curso no es candidato.
- [ ] CA-H043-4: con «suspender imán» mantenido o la opción desactivada (`ToolOptions.Magnet`) no hay ancla; si en el punto un píxel cubre más de `max_layout_m_per_px`, no hay ancla y el resultado lo dice («acércate para unir»).
- [ ] CA-H043-5b (previa r551 de la 050): un punto intermedio de un trazo recto con ancla (enganchado a un nodo o tramo) parte el redondeo del quiebro (decisión del usuario, 2026-12-21: «el nodo parte el redondeo»; cada lado del nodo se redondea por separado con su curva mínima): el camino pasa por el nodo y no lo deja a un lado sin unirse (CU-04, CU-07). Hoy la 050 hace que el redondeo de la 039 pierda esa ancla en silencio. Test: un quiebro de 90° enganchado a un nodo: el nodo queda como esquina del camino y cada lado se redondea aparte. Spec regla 11, «Quiebro enganchado» (ampliada el 2026-12-21, commit `19e461e9`). Se resuelve en `RoadPlanAssembler.cs` (Presentation): partir el trazo en el punto con ancla antes de redondear; si la partición exige tocar `Simulation` (`StraightStroke.cs`), se para y se cuenta.
- [ ] CA-H043-5: el clic usa el punto resuelto de ese instante: `RoadToolInput` lo pasa con su ancla a `ToolPlan.PlacePoint` (050), y el ensamblador de la 050 la pone en el `StrokePoint`, así que el plano consultado y el confirmado se unen al nodo o al tramo enganchado (CU-04: unión en un nodo existente con el imán; CU-07: el segundo trazo engancha al nodo).
- [ ] CA-H043-6: «Clic sobre lo propio»: lo propio del plano no tiene identificador (`Anchor` solo nombra nodos y tramos existentes, `src/Simulation/Geometry/Anchor.cs:6-14`), así que el imán da el punto exacto (el extremo, el nodo intermedio o el pie en el tramo propio) sin ancla. Con el plano terminado, un clic enganchado al extremo de un trazo lo prolonga con `ToolPlan.Reopen` (050, CA-H050-6: vuelve a Dibujando), y uno enganchado a un nodo intermedio o a un tramo propio empieza un trazo nuevo en ese punto exacto. Si el evaluador no une dos paradas del plano en el mismo milímetro, se para y se cuenta (sería un archivo de `Simulation`). Un extremo de trazo que solo toca la banda de otro camino sin enganchar (imán suspendido o fuera de alcance) lo une el evaluador por la historia 069 (superficies que se tocan, spec regla 11 «Unión de extremos»), no el imán.
- [ ] CA-H043-7: el mismo punto del suelo y la misma red dan el mismo punto y la misma ancla (determinismo de la entrada; los píxeles nunca llegan al comando).

## Archivos
Producción: 3 (recontar contra `main` al empezar; ≤ 5), recontados antes contra `0f66c30e` (2; la revisión previa contaba 6-7 con lo que ahora es de la 050) y con `RoadPlanAssembler.cs` por CA-H043-5b.
- src/Presentation/Tools/RoadPlanAssembler.cs (parte el trazo en el punto con ancla antes de redondear; CA-H043-5b)
- src/Presentation/Tools/RoadMagnet.cs (nuevo, con su registro de parámetros)
- src/Presentation/Tools/RoadToolInput.cs (el clic usa el punto resuelto y pasa el ancla al plano; el imán entra como parámetro opcional del constructor, así que `RoadToolNode.cs:64` compila sin cambios: lo conecta la 045)

Guardar el ancla en el plano (`PlanStroke`, `ToolPlan`, `PlanHistory`, `PlanConfirmation`) y ponerla en el `StrokePoint` (`RoadPlanAssembler`) son de la 050.

## Fuera de alcance
El anuncio y su texto (044); el anillo, la tecla Alt, el cursor y la conexión en el valle (045); las guías (049); Pasarela y mover un nodo en Editar.

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción y **Verde final**.

**Fallo inicial** (firmas que compilan: `RoadMagnet.Resolve` lanza `NotImplementedException` y `RoadToolInput` con resolvedor también; el ensamblador, sin cambios):
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadMagnetTests|FullyQualifiedName~RoadToolInputMagnetTests|FullyQualifiedName~RoadPlanAssemblerAnchorTests" -m:1`
```
RoadPlanAssemblerAnchorTests.RightAngleEngagedToANode_TheNodeIsTheCornerOfBothSides [FAIL]
   Assert.Equal() Failure: Values differ  Expected: 2  Actual: 1        (secciones: el redondeo se come el nodo)
RoadPlanAssemblerAnchorTests.KinksOnBothSidesOfTheNode_AreRoundedEachOnItsSide [FAIL]  Expected: 2  Actual: 1
RoadPlanAssemblerAnchorTests.RightAngleEngagedToANode_BothSidesJoinTheNode [FAIL]  (línea 84: Assert.Equal(2, topology.Length))
RoadMagnetTests.* (23) y RoadToolInputMagnetTests.* (7) [FAIL]  System.NotImplementedException
Con error! - Con error: 33, Superado: 1, Total: 34
```
El que pasa es el contraste `RightAngleWithoutAnchor_IsOneRoundedSection` (comportamiento de la 039, que se conserva).

## Dependencias
- Depende de: 042 y 050; geometría 009 y 017 (Hechas); 013a (Hecha). En serie por `RoadToolInput.cs` con 049 y 051.
- Desbloquea: 044, 045 y 049.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es la 045.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
