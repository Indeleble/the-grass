---
titulo: Revisión independiente previa de sesion/r485-caminos-062 (historia herramientas 062)
sistema: interfaz/herramientas-de-trazado
estado: borrador
fecha: 2026-12-20
relacionados:
  - production/stories/herramientas-de-trazado/historia-062-plano-calculado-fuera-del-hilo-principal.md
  - docs/40-decisiones/adr-0016-geometria-compartida.md
---

# Revisión previa: sesion/r485-caminos-062

Revisor: r486-previa-r485 (Opus, solo lectura). Diff `main...sesion/r485-caminos-062`, 10 commits (`6d43f7dd..a174aa1c`), 4 archivos de producción. Gobierna: ADR-0016 D6/D7 y su nota del 2026-12-20.

**Filtro sin modelo:** `comprobar-premisas.ps1 -Ruta src/Presentation/Tools` y `-Ruta src/Game/Tools`: sin hallazgos. `validar-docs.ps1`: 1068 archivos, 0 errores, 0 avisos. Sin compilar ni pasar tests (verde de la ficha: Presentation 1933, Simulation 8857).

## Hallazgos (primera pasada)

**M1 (medio) — dos pruebas lentas de la 059 seguían exigiendo los 2 ms del fotograma a un trabajo que ya no está en el fotograma.** `PlanTriangulationSpeedTests.cs` (`AClickOnThePlanOf600M_…`, `AClickThatDrawsAStraightStrokeOf600M_…`) afirmaban `< BudgetMs` (2 ms, D6) sobre `PlanMeshCache.Of`, que desde esta rama corre en el trabajador: batería roja con carga por un coste que el fotograma ya no paga. Arreglo pedido: medir el trabajador contra el listón de D7 y seguir escribiendo la cifra. **→ CORREGIDO** (ver repaso).

**m2 (menor) — un trabajo que lanza mataba el hilo, y con él el proceso.** `ThreadPreviewExecutor.cs` (`PreviewWorker.Run` sin protección; `ThreadPreviewExecutor.Start` enviaba el `Func` tal cual). **→ CORREGIDO** (ver repaso).

**m3 (menor) — el cierre del trabajador no tiene dueño y la ficha marcaba CA-H062-4 entera.** `PreviewWorker.Shared` perezoso, de fondo, sin desechar; tres criterios latentes (`Join` sin tope, `Shared` desechable reutilizado, CTS enlazados que quedan registrados). **→ ACEPTADO como historia 063** (`historia-063-el-hilo-de-trabajo-tiene-dueno.md`, `Lista` en `main`); no cuenta como abierto.

## Repaso de los arreglos (r488-repaso-r485, Opus, solo lectura)

Diff `db63e13d~1..8dcc6d15` (4 commits): 1 archivo de producción (`ThreadPreviewExecutor.cs`), 2 de test, la ficha. **Filtro sin modelo:** `comprobar-premisas.ps1 -Ruta src/Presentation/Tools`: sin hallazgos. `validar-docs.ps1`: 1069 archivos, 0 errores, 0 avisos. Sin compilar ni pasar tests (verde de la ficha: Presentation 1935, Simulation 8857; lentas de `Tools` 4/4).

**M1, comprobado.** `PlanTriangulationSpeedTests.cs:29` `WorkerBudgetMs = 100` cita D7 («percentil 95 < 100 ms por consulta», provisional, usuario 2026-12-02) igual que `BudgetMs` cita D6: es el listón que el ADR fija para ese hilo, honesto. `PercentileOnTheWorkerMs` (`:150`) corre cada pasada como trabajo de un `PreviewWorker` real, una pasada de calentamiento descartada (`Skip(1)`), índice `ceil(0,95·20)−1 = 18` (19.ª de 20), `CountdownEvent` con tope de 60 s y token del test (no puede colgar); `ClickMs` cronometra solo el clic, con la caché ya cargada fuera del cronómetro. La cobertura del fotograma no se pierde: sigue `PlanMarkModelWorkerTests.AClickOnThePlanOf600M_CostsTheFrameLessThanTheBudget` contra 2 ms. Observación, no defecto: con 1,4-2,3 ms medidos frente a 100, la prueba ya no detecta una regresión de la 059 de ×10; eso es justo lo que decide la principal con CA-H059-3 (la ficha lo deja para ella), y la cifra se sigue escribiendo.

**m2, comprobado.** `PreviewWorker.RunGuarded` (`ThreadPreviewExecutor.cs:108`) protege cada trabajo con su `#pragma CA1031` justificado; `ThreadPreviewExecutor.Run` (`:253`) da `PreviewResult.Failure("", -1, -1, mensaje)`.
- **¿Puede llegar como respuesta actual?** No. `PreviewQuery.Current` (`PreviewQuery.cs:22`) exige id y versión iguales a lo pedido, y `Request` rechaza el id vacío (`:36`). Los demás lectores comparan versión: `PlanConfirmation.cs:129-130` (`LastReceived` con `answer.Version == pending.Version`) y `RoadPlanController.cs:63` (`Seen.Current` y `_plan.Version`); `ToolPlan.Version` empieza en 0 y solo crece (`ToolPlan.cs:117,120`), así que −1 no casa nunca. El fallo solo libera `_running` y arranca lo que esperaba.
- **¿Se traga algo sin rastro?** `RunGuarded` descarta sin traza, pero solo es alcanzable si un cliente rompe el contrato de `Post`: los tres clientes (`PreviewLane.Run`, `ThreadPreviewExecutor.Run`, `PreviewQuery.Evaluate`) capturan antes y dan estado. El del ejecutor conserva el mensaje en `LastReceived`; `PreviewQuery.Evaluate` ya lo captura todo, así que hoy no hay camino real. Aceptable.
- **Tests:** `AnExecutorJobThatThrows_GivesAFailure_AndTheNextRuns` con `ManualWorker`, determinista. `AJobPostedToTheWorkerThatThrows_DoesNotEndItsThread` usa el hilo real pero espera un evento con `Deadline` (10 s) y token; si el defecto vuelve, el proceso muere (rojo inequívoco, como anota el fallo inicial), nunca se cuelga; `using` desecha el trabajador con el hilo vivo en `Monitor.Wait`. TDD: `b3138aa7` (test) antes de `d11f45e0` (arreglo).
- Observación descartada (motivo: solo diagnóstico de test, sigue rojo y con tope): si una pasada de `PercentileOnTheWorkerMs` lanzase, `RunGuarded` la traga y el test falla a los 60 s con «did not end the runs», sin el mensaje.

**Ficha 062.** CA-H062-4 `[x]` «solo herramienta y ejecutor; partida: historia 063», con los dos tests nuevos y el reparto de lo de la partida a la 063: coherente con lo pedido en m3.

## Hallazgo nuevo

**m4 (menor) — dos «Decisiones propias» de la ficha quedaron desfasadas por los arreglos.** `historia-062-…md:57`: «Medida de la 059 con el mínimo de las pasadas … Sigue en rojo con carga; la principal decide si esa prueba pasa a medir el trabajador con otro listón o se retira». Tras M1 ya no se usa el mínimo (`MinimumMs` borrado), no está en rojo y la decisión está aplicada (mide el trabajador contra D7). `:56` («Propuesta: una historia pequeña (2 archivos)») ya tiene destino: historia 063. Escenario: `/story-done` o la principal leen una [PREGUNTA] abierta que pide decidir algo ya hecho, y la contradicción con «Arreglos de la previa» confunde el cierre de CA-H059-3. Arreglo (solo la ficha): reescribir `:57` como aplicada (p95 en el trabajador contra D7, `db63e13d`; queda para la principal solo si CA-H059-3 se cierra con esto) y en `:56` remitir a la 063. La línea histórica de Evidencias (`:47`, rojo con el nombre antiguo) puede quedarse: es la medida de partida y la cita M1.

## Repaso de m4 (r488-repaso-r485, Opus, solo lectura)

`67a33231` (solo la ficha, 2 líneas). **m4, comprobado → CORREGIDO.** `historia-062-…md:57` reescrita como decisión aplicada: `db63e13d`, las dos lentas miden al trabajador contra `WorkerBudgetMs = 100` de ADR-0016 D7, el fotograma lo cubre `…CostsTheFrameLessThanTheBudget` contra los 2 ms de D6, y CA-H059-3 queda cerrada por decisión de la principal (2026-12-20); sin [PREGUNTA] ni mención al mínimo ni al rojo. `:56` ya no propone una historia nueva: remite a la 063 (`Lista`, en `main`), coherente con `:22` y `:72`.
- Observación descartada (motivo: es el registro cronológico del arreglo, anterior a la decisión, y `:57` la recoge): `:51` («Arreglos de la previa», M1) sigue diciendo «CA-H059-3 queda para la principal».

## Resultado
M1, m2 y m4 corregidos; m3 aceptado como historia 063. Nada abierto en la rama.

Veredicto: APROBADA
Hallazgos abiertos: 0
