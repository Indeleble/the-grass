# Revisión previa de sesion/r343-herramientas-018b-1a (historia 018b-1a)

Revisor: sesión r346-previa-r343 (Opus, solo lectura) · Fecha: 2026-12-19 · Diff: `main...sesion/r343-herramientas-018b-1a` (4 commits, `933cc7e5..a506a2c1`; 4 archivos de producción, 3 de tests, la ficha).

## Filtro sin modelo
- `comprobar-premisas.ps1`: sin hallazgos. Sus reglas solo miran `src/Simulation` y `src/ModApi`, y la rama no toca código de producción ahí (solo `Presentation`, `Game` y un test de `Simulation.Tests`).
- Batería: último registro `baterias/2026-12-19-bateria.md` (PASS, sobre `c0f6c8e2`, antes de esta rama); la ficha anota la batería rápida en verde tras los commits. No he compilado ni pasado tests.

## Lo que está bien (comprobado por lectura)
- **Equivalencia de `Build`:** mismo orden de comprobaciones (no llegados, después demasiado profundos), mismos mensajes (`string.Join` sobre `IEnumerable<int>` da el mismo texto que sobre `int[]`) y la misma captura. `DeepestOf` da el mismo valor que `ToArray().Max()` para un trozo no vacío (siempre 256 celdas); `Copy` mantiene su única copia del recuento.
- **Mover `PlanSummary`/`CostLine`:** `ToolPanel.cs` ya importaba `TheGrass.Presentation.Tools`; en la rama no queda ningún otro uso. Sin textos: el resumen solo lleva números e IDs, y los textos siguen en `ToolPanel` por claves.
- **Costes:** `PlanEvaluation.AddCost` rechaza los negativos y no deja rastro de los ceros (`PlanEvaluation.cs:76-80`), así que el resumen no puede recibir costes cero o negativos. El orden ordinal está fijado por el test. Fallo y evaluación vacía, cubiertos.
- **CA-3 (firma estable):** no se obtuvo el fallo inicial por mutación, pero **por lectura el test sí falla si un publicador reconstruye en cada paso**: `PublisherRegistry.Write` (`PublisherRegistry.cs:110-113`) llama a `Publish` de cada publicador en cada paso, y el test compara con `Assert.Same` el objeto compartido de pasos sucesivos. Si se quitara la comprobación de `_revision` de `RoadNetworkPublisher.cs:42`, cada paso compartiría un objeto nuevo y `Assert.Same` fallaría. El test `..._GivesANewNetworkButTheSameEarthworks` muestra además que mira la publicación real y no un objeto fijo. El caso con contenido (acopios, almacenes, muros) ya lo fija `EarthworksPublisherTests.cs:245`. No hace falta un test mejor.
- **Estabilidad del test de asignaciones:** `GC.GetAllocatedBytesForCurrentThread` cuenta solo el hilo del test, y hay una llamada de calentamiento antes de medir. La carga de la máquina no lo afecta.
- **Ficha:** `Estado: Implementada`, Evidencias con aserción para CA-1 y CA-2 y `## Revisión de código` escrita. Para CA-3, el razonamiento de arriba sustituye a la mutación.

## Hallazgos

### 1. Medio: «avisos» cuenta las partes `Adjusted`, y la especificación no las cuenta
- **Dónde:** `src/Presentation/Tools/PlanSummary.cs:35-36` (`IsWarning`); lo fija `tests/Presentation.Tests/Tools/PlanSummaryTests.cs:27`.
- **Qué pasa:** la especificación `interfaz/herramientas-de-trazado`, regla 3, distingue cuatro estados: «Ajustada» es uno y «Construible con aviso» es otro. La regla 4 cuenta «N avisos» aparte, y esos avisos son las partes del segundo estado. El modelo dice lo mismo: «A buildable part with a reason is one with a warning» (`PlanEvaluation.cs:9`). La decisión aplicada (`[PREGUNTA: aplicada la recomendada]`) suma además las `Adjusted`, y la justificación que da («coincide con `PlanConfirmation`») solo vale para los problemas, no para los avisos.
- **Escenario:** el jugador traza un camino con tres curvas más cerradas que el radio mínimo. El evaluador las marca `Adjusted` (`RoadPlanEvaluator.cs:119-122`) y, cuando la 018b-1b conecte el resumen, «confirmar» dirá «3 avisos» aunque el plano no tenga ningún aviso según la tabla de la regla 3.
- **Arreglo:** `Warnings` = partes `Buildable` con alguna razón; cambiar el test (con las mismas cinco partes, 1 aviso). Primero el test (TDD). Es un archivo de producción.

### 2. Menor: CA-2 dice «demasiado profundo una vez por trozo» y se sigue evaluando dos veces
- **Dónde:** `src/Presentation/Tools/CaptureBuilder.cs:103` y `RegionMirror.cs:104` (la guarda de `Take`); en la ruta de error, además, `CaptureBuilder.cs:105`.
- **Qué pasa:** en una captura buena, `HasChunkWhere(missing: false)` recorre cada trozo y después `Take` vuelve a llamar a `IsTooDeep` para cada uno. Ya no reserva memoria, así que el coste es despreciable (dos recorridos de 256 `ushort`), pero la ficha marca CA-2 `[x]` con un texto que el código no cumple y no anota la desviación. El arreglo propuesto del hallazgo 16 (`2026-12-19-herramientas-revision-independiente.md:45`) también pedía una sola vez.
- **Arreglo:** o una toma interna sin guarda para `Build` (su contrato ya pregunta antes), o una desviación en la ficha con el motivo (sin reserva, coste medido despreciable) y el criterio reescrito. Cualquiera de las dos cierra el hallazgo.

### 3. Menor: la cota del test de asignaciones no detecta que vuelvan los `Where/ToArray` de `Build`
- **Dónde:** `tests/Presentation.Tests/Tools/CaptureBuilderTests.cs:427` (cota `fillCountOfAChunk * 4` = 2048 B).
- **Qué pasa:** según la ficha, tras el arreglo se miden 1600 B, así que quedan unos 450 B de holgura. Volver al código anterior de `Build` añadiría, estimado por lectura, dos delegados con cierre y dos iteradores `Where`. `ToArray` sin resultados no reserva arreglo. En total son unos 200-250 B, por debajo de la cota. El test sí detecta la copia de `IsTooDeep` (9 trozos × ~540 B), pero no la mitad de CA-2 que habla de `Build`. La subida de 1024 a 2048 B está justificada para la captura en sí (lista, iterador y delegado de `Select(_replica.Take)`), pero se queda ancha.
- **Arreglo:** una cota justa con margen pequeño (p. ej. lo medido + 128 B, con el motivo en el comentario), o un segundo test que compare dos `Build` sin cambios y fije que la diferencia de bytes entre un plano de 1 trozo y uno de 9 no crece por trozo. Comprobar el fallo mutando `Build` y anotarlo.

## Fuera de la rama (para `hallazgos-abiertos.md`, sin contar aquí)
- Ya existía antes de esta rama: `PlanConfirmation.NextProblem` (`PlanConfirmation.cs:146`) recorre como «avisos» las partes `Adjusted` e ignora las `Buildable` con razón. Choca con la regla 4 igual que el hallazgo 1. Se arregla junto con él, o va a la 018b-1b.
- `[PREGUNTA]` para la principal: los avisos que el modelo lleva como notas (`PlanEvaluation.Notes`, p. ej. «intransitable ahora», regla 3) no tienen parte y no entran en «N avisos». ¿Deben contarse? Además, el orden del enum (`Adjusted` > `Buildable`) es el contrario al de la especificación (con aviso > ajustada) cuando una parte tiene las dos causas.

## Repaso
Revisor: sesión r350-repaso-r343 (Opus, solo lectura) · 2026-12-19 · Commits `abdbc051` (test), `56d9a610` (fix) y `8d0219fd` (ficha). Filtro: `comprobar-premisas.ps1 -Raiz <worktree r343> -Ruta src/Presentation`, sin hallazgos (la ruta existe: con una inexistente avisa). Producción: 4 archivos.
- **1 (medio): cerrado.** `PlanSummary.IsWarning` y `PlanConfirmation.NextProblem` cuentan ahora solo las `Buildable` con razón. Por lectura, los tres tests fallan con el código anterior (3≠0, 2≠1, `null`≠`Mm2(0,5000)`), y el bloque nuevo de `NextProblem` (solo `Adjusted` → `null`) también. Las partes sin razón y las notas quedan fuera, anotado. **Las dos causas a la vez:** `RoadPlanEvaluator.cs:112` da la clase máxima de las razones, así que una parte con una razón de aviso y una ajustada sale `Adjusted` y su aviso no se cuenta. Es una desviación de la regla 3 que ya estaba en `Simulation`, no de esta rama, y va a `hallazgos-abiertos.md` (018b-1b o el evaluador).
- **2 (menor): cerrado.** `Build` llama a `TakeChecked` y `Take` mantiene su guarda y delega en él, sin duplicar código. `Build` da el mismo resultado que antes: el orden, los mensajes y la captura no cambian, y cuando se llega a `TakeChecked` ya están comprobados el «llegado» y el «demasiado profundo».
- **3 (menor): cerrado.** El test mide solo su hilo (`GetAllocatedBytesForCurrentThread`) y calienta antes. Lo único que puede variar es que la promoción del JIT a tier 1 y el análisis de escape de .NET 10 quiten reservas: el valor solo puede bajar, así que el test no da falsos fallos. Con 100 B de margen, la mutación anotada (+200 B) falla. Una reserva suelta de menos de 100 B pasaría, pero es razonable.

### 4. Menor (nuevo): `TakeChecked` es público y se salta la guarda
- **Dónde:** `src/Presentation/Tools/RegionMirror.cs:114`. Su único usuario es `CaptureBuilder`, que está en el mismo ensamblado.
- **Escenario:** si `Game` llama a `TakeChecked` con un trozo demasiado profundo, `Copy` toma solo `_fills.Take(depths)` capas, y la captura queda truncada sin ningún error. Si se llama con uno que no ha llegado, copia datos vacíos.
- **Arreglo:** declararlo `internal`, como `Mix`. Corregir además en la ficha «lo cubre el de asignaciones»: la doble comprobación no reserva memoria y ese test no la detecta.

### 5. Menor (nuevo): la regla de qué es un aviso está escrita dos veces
- **Dónde:** `PlanConfirmation.cs:226` (`IsWarned`) copia `PlanSummary.cs:36` (`IsWarning`), y `WarnedPartsOf` repite `PartsOf`. El comentario «The same parts the summary counts» depende de que las dos sigan iguales: si una cambia y la otra no, vuelve el defecto del hallazgo 1.
- **Arreglo (refactor, en su propio commit):** dejar un solo predicado `internal static` (en `PlanSummary`) y un `PartsOf` que reciba el predicado.

## Segundo repaso
Revisor: sesión r352-repaso2-r343 (Opus, solo lectura) · 2026-12-19 · Commits `56332de5` (fix), `0fdd6fba` (refactor) y `89f39bdf` (ficha). Filtro: `comprobar-premisas.ps1 -Ruta src/Presentation` desde el worktree de r343, sin hallazgos. Producción: los mismos 4 archivos.
- **4 (menor): cerrado.** `RegionMirror.TakeChecked` es `internal` (`RegionMirror.cs:114`); solo lo usan `Take` (`:109`) y `CaptureBuilder.cs:110`, del mismo ensamblado. Ni `src/Game` ni `tests/` lo llaman, y `Presentation` no tiene `InternalsVisibleTo`. La ficha ya no dice que lo cubre el test de asignaciones.
- **5 (menor): cerrado.** Hay un solo predicado, `PlanSummary.IsWarning` (`internal static`, `PlanSummary.cs:36`), que usan `Of` y `PlanConfirmation.WarnedPartsOf` (`:224`). `PartsOf` recibe un `Func<PlanPart,bool>`, y `ProblemPartsOf` mantiene la condición `Class == NotBuildable`. Es un refactor sin cambio de conducta, porque las condiciones antes y después del diff son idénticas. Los tests de los dos caminos fijan los mismos casos: `Buildable` con razón cuenta como aviso, y `Adjusted` con razón y `Buildable` sin razón no cuentan (`PlanSummaryTests:15,33`; `PlanConfirmationTests:148`). Si alguien vuelve a duplicar la regla y la cambia en uno de esos casos, falla un test.
- Sin defectos nuevos en estos commits ni en la ficha.

Veredicto: APROBADA
Hallazgos abiertos: 0
