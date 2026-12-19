# Historia 043: El imán: punto resuelto y anclas a nodos y tramos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (espera a 042: parámetros del imán en datos)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`: el usuario no tiene imán ni respuesta del enganche. Hoy `ToolOptions.Magnet` existe (`src/Presentation/Tools/ToolOptions.cs:10`) pero nadie lo lee; `RoadToolInput` pone el punto del terreno tal cual y `RoadPlanAssembler.SectionOf` crea cada `StrokePoint` sin ancla (`RoadPlanAssembler.cs:36`), así que un trazo nunca se une a un nodo por el imán (solo por las reglas de proximidad del evaluador).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 «Punto resuelto», «Imán» (umbral en píxeles y en metros, `separacion_nodos_min_m`, nodo gana a tramo, después el más cercano en pantalla, después el identificador menor; el último nodo del trazo no es candidato; «suspender imán»; opción desactivada), «Trazar desde lejos» (`metros_por_pixel_max_trazado`: no engancha) y «Clic sobre lo propio»; regla 9 (el imán se activa al abrir la herramienta).
**Prototipo**: `prototypes/alineacion-trazado/INFORME.md`, hallazgo 5 (orden nodo > cruce guía–tramo > pie en el tramo; el cruce con la guía es de la 049) y C8 (el imán lleva la perpendicular a 0,0000 m del tramo).
**ADR**: ADR-0016 (aprobado) D10: `Presentation` busca candidatos en la red publicada con el índice por trozo y `ClosestPointOnAxis`, mide en píxeles con la proyección del fotograma y entrega **un ancla** (id de nodo, o id de tramo y punto del eje en `Mm2`); el comando lleva identificadores y milímetros, nunca píxeles. D2: el punto resuelto se redondea al milímetro una sola vez.
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H043-1: una clase sin Godot (nombre provisional `RoadMagnet`) recibe el punto del suelo, la proyección del fotograma, la red (lector de la captura o la publicada, `PublishedRoadNetwork.SectionsNear` y `AxisQueries.ClosestPointOnAxis`) y los nodos y tramos del propio plano, y devuelve el punto resuelto y su ancla: nodo, tramo con punto del eje, nodo o tramo del plano, o ninguna.
- [ ] CA-H043-2: un candidato engancha si está a ≤ `magnet_distance_px` en pantalla y ≤ `magnet_max_distance_m` en el suelo, o a menos de `separacion_nodos_min_m` en el suelo (a 2,00 m exactos no engancha por esta vía); un pie sobre un tramo a menos de `separacion_nodos_min_m` de un nodo engancha al nodo. Tests en la frontera de cada umbral.
- [ ] CA-H043-3: entre varios candidatos gana el nodo; después, el más cercano en pantalla; después, el de identificador menor. El último nodo del trazo en curso no es candidato.
- [ ] CA-H043-4: con «suspender imán» mantenido o la opción desactivada no hay ancla; si en el punto un píxel cubre más de `join_max_metres_per_pixel`, no hay ancla y el resultado lo dice («acércate para unir»).
- [ ] CA-H043-5: el clic usa el punto resuelto de ese instante: `RoadToolInput` guarda el ancla con el punto del trazo y `RoadPlanAssembler` la pone en el `StrokePoint`, así que el plano consultado y el confirmado se unen al nodo o al tramo enganchado (CU-04: unión en un nodo existente con el imán; CU-07: el segundo trazo engancha al nodo).
- [ ] CA-H043-6: «Clic sobre lo propio»: con el plano terminado, un clic enganchado al extremo de un trazo lo prolonga y uno enganchado a un nodo intermedio o a un tramo propio empieza un trazo unido a él.
- [ ] CA-H043-7: el mismo punto del suelo y la misma red dan el mismo punto y la misma ancla (determinismo de la entrada; los píxeles nunca llegan al comando).

## Archivos
Producción: 4, recontados contra `a79dbf7d`.
- src/Presentation/Tools/RoadMagnet.cs (nuevo)
- src/Presentation/Tools/RoadToolInput.cs (el clic usa el punto resuelto y guarda el ancla)
- src/Presentation/Tools/PlanStroke.cs (cada punto con su ancla opcional)
- src/Presentation/Tools/RoadPlanAssembler.cs (pasa el ancla al `StrokePoint`)

## Fuera de alcance
El anuncio y su texto (044); el anillo, la tecla Alt y el cursor en el valle (045); las guías (049); Pasarela y mover un nodo en Editar.

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción y **Verde final**.

## Dependencias
- Depende de: 042; geometría 009 y 017 (Hechas); 013a (Hecha). Comparte `RoadToolInput.cs` y `RoadPlanAssembler.cs` con 039 y 047: en serie.
- Desbloquea: 044, 045 y 049.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es la 045.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
