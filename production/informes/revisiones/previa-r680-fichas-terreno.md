---
tipo: revision-previa
rama: sesion/r680-fichas-terreno
revisor: r682-previa-fichas-terreno
fecha: 2026-12-23
alcance: fichas herramientas 086, 087, 088a, 088b, 088c, 088d (solo documentos; sin dotnet ni Godot)
---

# Previa r680: fichas de la herramienta de terreno (H3)

Filtro sin modelo: no aplica (solo `production/`). Contrastado con la especificación y `pruebas.md` de herramientas de trazado, ADR-0016 y el código de `bb8ae57a`.

## Lo que está bien (verificado)
- **Quién aplica el plano confirmado hoy:** `ConfirmWorkOrderHandler` (`SessionTerraforming.cs:135`) acepta `terraforming.confirm`, y `ValidationModeExecutor` (`ValidationModeExecutor.cs:20-35`, montado en `SessionTerraforming.cs:158`) aplica al paso siguiente los segmentos `Cut/Fill/Wall` pendientes. Excavar (desde la orilla), rellenar y un muro que cruza el cauce quedan cubiertos sin 018 ni colonos. Los CA citados existen en `pruebas.md` (CA-57, 58, 18, 76, 77b, 71c, 100, 56c, 03d, 97, 14, 15, 15c, 17b, 19) y las reglas 17-19 y 23 y `paso_altura_m` / `area_min_m2` están en la especificación (rango y valor coinciden con 088a).
- Los puntos del «Qué hay hoy» que comprobé son ciertos: `WorkOrderValidation.Evaluate(area, walls)`, `WorkOrderRejections` 1-10, `CaptureReaders`/`ReadersOf`, `wall_too_low` ya en el glosario (`glosario-de-identificadores.md:512`), TD-512 EXACTA y abierta, contextos de `controls.jsonc` (`tools` nivel 3 libre; `draw` es 4).
- Los códigos de las partes son `string` (`PlanEvaluation.cs:20`), así que `plan_changes_nothing` no choca con el `ReasonCode` 11 de `wall_too_low`.

## Hallazgos

1. **MEDIO · 088c, criterio 2 (panel) · no es comprobable como está escrito.** Pide un test «en `Presentation` o `Game.Tests` si existe». `tests/` no tiene `Game.Tests` (solo `Presentation.Tests`, `Simulation.Tests`…), y el cambio está en `RoadToolSession.Frame` (`src/Game/Tools/RoadToolSession.cs:31-46`), que usa Godot (`_panel.SetPlanState`). La aserción «el panel muestra el estado de caminos con la de terreno abierta» no se puede escribir en `Presentation.Tests`. Además `RoadToolSession.cs:20-23` cablea Deshacer/Rehacer/Descartar/Confirmar del panel a `feed` de caminos sin mirar la herramienta activa: con terreno abierto, «Confirmar» confirmaría caminos. Arreglo: sacar la decisión «qué estado va al panel y a quién van los botones» a una clase pura de `Presentation` (un archivo más; la ficha tiene 5, pasaría a 6: partir o consultar) y testearla ahí; o declarar el criterio «por captura» y quitar lo de «aserción que falla».
2. **MEDIO · 087 / 088b · de código de motivo a texto no tiene dueño ni archivo.** No existe en `src` ninguna correspondencia `WorkOrderRejections` → identificador del glosario (grep de `overlaps_work_order` en `src`: sin resultados). 087 (CA-76) pide un test sobre los 10 códigos y 088b pide `TextKey` para cada uno, pero 087 solo cuenta 2 archivos de producción y no dice dónde vive esa tabla. Y los textos de cada parte pasan por `PlanMarkModel.ReasonKeys` (`PlanMarkModel.cs:40-60`), que es solo de caminos: un código de terreno cae en `tools.reason.unknown`. Ningún archivo de 088b/088c toca `PlanMarkModel`. Hay que decir qué clase hace la correspondencia y qué archivo da el texto por parte (puede ser el sexto de 088b: contar).
3. **MEDIO · 086 / 087 / 088b · prueba de arquitectura incompleta.** 087 añade a `ArchitectureTests.cs` solo `TerraformingPlan`, `TerraformingAction`, `TerraformingPlanEvaluator` y `ConfirmWorkOrderCommand`. `TerrainRejectionTexts` (088b) necesita nombrar `WorkOrderRejections`, y la vista usa `ITerraformingReader`/`WorkOrderEvaluation` y, para `CommandOf`, lo que lleve el comando (`TargetCell`, `WallLine`, `ConfirmWorkOrderCommand.Batch`). Sin añadirlos, la 088b falla la prueba de arquitectura por una razón que ninguna ficha prevé. Listar en 086/087/088b los tipos que cada una abre.
4. **MEDIO · 088a · `x-ref` del material del muro.** `default_wall_material: "stone"` con `x-ref` «a los recursos» validaría cualquier recurso. Los materiales de muro son los de `data/world/terraforming/terraforming.jsonc:16` (`wall_materials`: `wood`, `stone`, con `max_wall_height_m`). La referencia debe apuntar ahí, o un recurso que no es material de muro pasaría la carga y 088d lo rechazaría en ejecución (`unknown_wall_material`). Decir además que `DrawingToolBinding` (Content) puede leer esa tabla de otro archivo sin romper la regla de «tablas de presentación fuera del hash».
5. **MENOR · 088b ↔ 088d · orden.** 088b pide «los 10 de `WorkOrderRejections` y `wall_too_low`» con un test sobre códigos, pero el código 11 no existe hasta 088d (`ConfirmWorkOrder.cs:118-139` llega al 10). Decir que 088b comprueba `wall_too_low` por su clave de texto y que el test por código pasa a 088d.
6. **MENOR · 088b y 088d · `TerrainPlanController` sobre presupuesto.** 088b ya avisa de que, si pasa de ~300 líneas, saca `TerrainTarget.cs` (sexto). 088d añade línea, altura, material y límites sobre el mismo archivo: es casi seguro que se parte. Prever en 088b la separación (cota y muro libre) o contarlo en 088d.
7. **MENOR · 088c · relleno visible.** El relleno del MVP sale con el primer sustrato del mapa (`SessionTerraforming.cs:174`, `[PREGUNTA]` ya aplicada en terraformación): la captura «Rellenar» lo mostrará. Anotarlo en «qué debe mirar» para que el usuario no lo tome por defecto de la herramienta.
8. **MENOR · épica y orden.** `production/epics/herramientas-de-trazado.md:166-167` no tiene filas de 086-088d y 002/003 siguen «Bloqueada (espera la herramienta de terreno)»; 088d dice que las desbloquea y se solapa con 002 (muro libre, CA-100). Es trabajo de la principal al integrar (tabla de épica, `comprobar-epicas.ps1`, y decidir si 002 queda como coronación plana). 088d no depende de forma explícita de 088a (`default_wall_material`): vale por transitividad vía 088c/088b, pero conviene escribirlo.

## Repaso (diff `7779771b..sesion/r680-fichas-terreno`, solo fichas)
1. **CERRADO.** Nueva 088b2 (`ActivePanelSource`, clase pura en `Presentation`, test en `Presentation.Tests`; 3 archivos de producción) lleva la decisión del panel y de los botones. 088c pasa el criterio a «por captura» y depende de 088b2. `ToolKind` existe en `src/Presentation/Tools/ToolKind.cs`.
2. **CERRADO.** 087 añade `WorkOrderRejections.IdOf(ReasonCode)` (3 archivos de producción) y 088b3 `TerrainRejectionTexts.Of` sin tocar `PlanMarkModel`; dueño, archivo y dependencias (088b3 tras 087 y 088b) escritos.
3. **CERRADO.** 087, 088b, 088b3 y 088d listan los tipos que abren (`ITerraformingReader`, `WorkOrderEvaluation`, `TargetCell`, `ConfirmWorkOrderCommand.Batch`, `WorkOrderRejections`, `WallLine`) con el commit que los añade.
4. **CERRADO.** 088a: `x-ref` a las claves de `wall_materials` de `terraforming.jsonc`, con la nota sobre la lectura de otra tabla y el hash. Nota para quien implemente: los `x-ref` actuales apuntan a tablas por nombre (`substrates`, `resources`…); si el validador no admite como destino una clave anidada de otro archivo, es parte de la 088a, no un defecto de la ficha.
5. **CERRADO.** 088b prueba `wall_too_low` por clave de texto (088b3); el test por código pasa a la 088d0.
6. **CERRADO.** `TerrainTarget.cs` desde 088b (3 archivos) y `TerrainWallTool.cs` en 088d (4); se parte TD-512 en la 088d0 (2 archivos), que va antes.
7. **CERRADO.** 088c anota en «qué debe mirar» el sustrato del relleno.
8. **CERRADO en la rama.** 088d depende de 088a y avisa del solapamiento con 002. La tabla de la épica (`herramientas-de-trazado.md:166-167`, sin filas de 086-088d, 088b2, 088b3, 088d0) sigue sin tocar: es trabajo de la principal al integrar (`comprobar-epicas.ps1`), no un defecto de la rama.

Nuevos: ninguno. Revisión solo documental; no se ha ejecutado nada.

## Conteo de archivos de producción (revisado contra el código)
086: 4 · 087: 2 · 088a: 4 · 088b: 5 (6 si `TerrainTarget`, y más si se arregla el hallazgo 2) · 088c: 5 (6 con el hallazgo 1) · 088d: 5 (6 si se parte el controlador). No hay registros en la raíz de composición ni esquemas olvidados más allá de lo anotado; `data/locale/*/tools.po` existen (`tools.rejected.*`, `tools.status.*`).

## Cobertura de H3
Excavar y rellenar (087 + 088b + 088c) y embalsar con muro (088d) sin 018 ni 021: coherente, y las decisiones fuera de alcance (terraza, cálculo incremental, cortes bajo agua) están marcadas `[PREGUNTA: aplicada la recomendada]`. Riesgo aceptado y medido por dos tests de cruce (zanja desde el río; muro en el cauce), ambos con parada si no se estabiliza. Nada contradice lo aprobado.

Veredicto: APROBADA
Hallazgos abiertos: 0
