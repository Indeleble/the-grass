# Historia 018a-2: La validez del plano, a la vista

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-018a-2
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Origen**: parte 2 de 2 de la [018a](historia-018a-dibujar-el-plano-de-un-camino.md) (D114).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 3 (validez a la vista, nunca solo por color); `interfaz/idioma-y-textos` (aprobada)
**Requisitos**: TR-trazado-007, TR-trazado-008
**ADR**: ADR-0011 (aprobado); ADR-0017 (aprobado); ADR-0027 (aprobado).
**Versión del ADR**: ADR-0011 2026-12-01; ADR-0017 2026-12-07; ADR-0027 2026-12-08
**Ensamblado**: Game · **APIs de Godot**: `MeshInstance3D`, `Label3D`

## Criterios de aceptación
- [ ] CA-H018a-3: dado un `PreviewResult`, cada parte muestra su clase con trama o icono y su motivo en texto (no solo color); sin resultado actual, el plano muestra «calculando» (`tools.status.calculating`, de 017b); con error, `tools.status.query_failed`.
- [ ] CA-H018a-4: cada código de motivo que puede devolver `RoadPlanEvaluator` tiene su clave `tools.reason.<código>` en `data/locale/en/tools.po` y `data/locale/es/tools.po`.
- [ ] CA-H018a-5: captura revisada por el usuario: un plano con una parte construible y otra con problema, el mismo plano «calculando» y el mismo con la consulta fallida.

## Cómo se inyecta el dato de prueba
- `RoadToolNode` expone `ShowResult(PreviewResult?)`; es la misma entrada que usará 018b-1 con la consulta real (`null` es «calculando»).
- Para las capturas, `PlanMarkSamples.cs` (en Presentation, clase pura sin guarda de compilación; solo la usa el punto de entrada de depuración de Game) construye en C# tres resultados fijos con `PreviewResult.Success` y `PreviewResult.Failure` sobre el plano que haya trazado, y `RoadToolNode` expone, bajo `#if TOOLS` (Debug de Godot), `ShowSample(string name)` con `mixed`, `calculating` y `failed`. La captura lo llama con `run_script` de godot-mcp-runtime pasando el nombre: GDScript no puede construir un `PreviewResult`.
- `ValleyView.cs` no se toca: el nodo ya está enganchado desde 018a-1.

`[PREGUNTA: aplicada la recomendada: muestras compiladas solo en Debug e invocadas por nombre, en vez de un argumento de línea de órdenes o de un nodo de pruebas en la escena]`

## Archivos
Producción: 6 (`PlanMarkModel.cs` es de la 018a-2a y aquí solo lo toca el arreglo de la revisión).
- src/Game/Tools/RoadToolNode.cs (de 018a-1)
- src/Game/Tools/PlanDrawing.cs (de 018a-1: clases, tramas y motivos)
- src/Presentation/Tools/PlanMarkSamples.cs (nuevo, sin guarda `#if`; empezó como `PreviewSamples.cs` en Game)
- src/Presentation/Tools/PlanMarkModel.cs (de 018a-2a)
- data/locale/en/tools.po (de 017a)
- data/locale/es/tools.po (de 017a)

## Fuera de alcance
Consulta real (018b-1), confirmar y «en cola» (018b-2).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Bloqueo (sesión r324, 2026-12-19)
Histórico (la ficha está `Implementada`; el bloqueo se resolvió abajo). Estado en aquel momento: sigue `Lista`. Implementado y confirmado: textos en/es (commits `test` y `feat` de los `.po`) y el dibujo del plano con trama, color y texto por parte (commit `feat` de `PlanDrawing`, `RoadToolNode`, `PreviewSamples`). Compila sin warnings y `dotnet format` limpio. Dos tests rápidos fallan por la arquitectura:
1. `ArchitectureTests.Game_NamesNoWorkingStateOfTheSimulation`: `src/Game/Tools` nombra `TheGrass.Simulation.Geometry` (`Mm2`), `.Preview` (`PreviewResult`, `PlanPartClass`, `PlanPart`) y `.Roads` (`RoadPlanReasons`, solo `PreviewSamples`). Esos espacios solo los nombra `Presentation` («Game asks Presentation»).
2. `NoLiteralsInCodeTests.Ca23_...`: la clave `"tools.reason." + reason.Code` es una concatenación; la única marca admitida es `// text-literal-ok: debug`.
Salida recomendada (necesita archivos de `Presentation` fuera de lo reclamado y excede los 5 archivos de producción): un tipo en `src/Presentation/Tools` (por ejemplo `PlanMarkModel`) que reciba el `PreviewResult`, y devuelva por parte su clase propia y sus `TextKey` ya resueltas desde una tabla código→clave, más sus tests xUnit. `Game` solo dibujaría ese modelo. `PreviewSamples` sigue la misma vía.
Captura (CA-H018a-5): no intentada, porque el código aún no está aprobado. Qué debe mirar el usuario: plano «mixed» (azul liso / rojo con aspas / ámbar con rayas), «calculating» (gris con puntos) y «failed», todos con el texto encima.

**Resuelto (2026-12-19, cadena con la 018a-2a):** `Game` ya no nombra `Simulation.Geometry`, `.Preview` ni `.Roads`. `PlanMarkModel` (Presentation) da por trazo la clase propia, las `TextKey` y el tramo en metros; `PlanDrawing` solo dibuja ese modelo y `RoadToolNode` lo relee por referencia. Las muestras de Debug pasaron a `src/Presentation/Tools/PlanMarkSamples.cs` (entonces con `#if DEBUG`, quitado después: ver «Revisión de código», arreglo N1). `ArchitectureTests.Game_NamesNoWorkingStateOfTheSimulation` y `NoLiteralsInCodeTests` en verde sin marcas de excepción nuevas.

## Evidencias
**Exigido**: presentación pura: captura con godot-mcp-runtime revisada por el usuario (excepción TDD de CLAUDE.md).

**Fallo inicial**: N/A para el dibujo (presentación pura, se verifica con captura). Los textos y el modelo sí tienen test previo: `test(herramientas-018a-2)` de los `.po` (falta la clave de cada motivo/clase) y `test(herramientas-018a-2a)` de `PlanMarkModelTests` (ver su ficha).

**Verde final**: build sin warnings, `dotnet format` limpio, batería rápida en verde, lentas de `Content` y `Session` en verde, `comprobar-premisas` sin hallazgos. Los textos en/es tienen su propio test (commits `test` antes de `feat`).

**Verde tras la revisión previa (2026-12-19)**: fallo inicial del arreglo 1 (`bd2c7a37`): `Expected: "tools.status.calculating"`, `Actual: "tools.status.query_failed"`. Después: batería rápida en verde (un test de asignaciones de `StepClockTests` falló una vez bajo carga de otra sesión y pasa solo, 13/13), `dotnet build` de Game en Debug, Release y ExportDebug sin warnings, `dotnet format` y `comprobar-premisas` limpios. No se tocó `data/locale`.

**Fallo inicial del arreglo N1 (no es un test xUnit: condicional de compilación)**: `dotnet build TheGrass.sln -c Release --nologo -v q` → `PlanMarkModelTests.cs(172,20): error CS0103: El nombre 'PlanMarkSamples' no existe en el contexto actual` y `RoadToolNode.cs(94,55): error CS0103 ...`; 0 advertencias, 2 errores. Lo reproduce además el test de Presentation que usa `PlanMarkSamples` sin guarda.

**Commits intermedios que no son puntos de bisección** (no se reescriben, sin rebase): `ecc2fabb` compila pero falla `ArchitectureTests` y `NoLiteralsInCodeTests` (es el estado del «Bloqueo»); `3632ac66` es un `git mv` puro que no compila (CS0122: `PreviewSamples` interno quedó en Presentation y `RoadToolNode` aún lo llamaba), lo arregla `aef47260`. Usar `git bisect skip`.

**Captura CA-H018a-5: PENDIENTE** (el puente del MCP no enlaza desde worktrees; no se da por hecha). Qué debe mirar el usuario, llamando a `ShowSample` con `mixed`, `calculating` y `failed` sobre un plano de varios trazos: «mixed»: parte construible azul lisa, con problema roja con aspas, con aviso ámbar con rayas, cada una con su texto de clase y motivo encima; «calculating»: gris con puntos y «calculando»; «failed»: gris con puntos y el texto de consulta fallida. Que el texto se lea sin depender del color y cambie al cambiar de idioma.

## Revisión de código
Pasada propia tras el filtro (premisas y batería rápida): sin hallazgos serios.
- Arquitectura: Game solo dibuja el modelo; no nombra espacios de Simulation; las muestras viven en Presentation. OK.
- Memoria por fotograma: `_Process` compara la referencia de la lista del modelo; `PlanDrawing` reutiliza `_samples`, `_lines` y las etiquetas; solo se reserva al redibujar (cambio del plan, del resultado o del idioma). OK.
- Textos: sin literales en Game; las claves salen del modelo. OK.
- Menor: `PlanDrawing.Redraw` crea el `string.Join` por parte al redibujar, no por fotograma; aceptable.

Revisión independiente previa (`previa-r324-herramientas-018a-2.md`), 7 hallazgos (6 + N1 del repaso), todos arreglados en la rama:
1. Medio, «consulta fallida» con respuesta de otra versión: `PlanMarkModel` solo la muestra si `Version` coincide; si no, «calculando». Test `AFailureForAnotherVersionOfThePlan_SaysCalculating_NotFailed`, antes (`bd2c7a37`).
2. Medio, `#if DEBUG` entre ensamblados: `ShowSample` pasa a `#if TOOLS` (Godot lo define solo en Debug). Verificado: `dotnet build src/Game` en Debug, Release y ExportDebug compila sin warnings; Sin test posible (condicional de compilación). Su verificación en Release quedó corta: ver 7.
7. Menor (N1 del repaso), `TheGrass.sln` en `Release` compila Game como `Debug` (con `TOOLS`) y Presentation como `Release`: con `#if DEBUG` en `PlanMarkSamples`, `dotnet build TheGrass.sln -c Release` daba CS0103. Arreglo: quitar el `#if DEBUG` (clase pura, sin Godot; `ShowSample` sigue bajo `#if TOOLS`) y ajustar los comentarios. Ficha: `Producción` corregido a 6 (N2).
3. Menor, trama de «Ajustada»: ahora rayas a lo largo del trazo (`y % bloque < línea`), distintas del rayado diagonal y cruzado de «No construible»; sigue sin depender solo del color y con texto. Presentación pura: captura pendiente (mismo «Qué debe mirar el usuario»; ahora «ámbar con rayas a lo largo del trazo»).
4. Menor, commits rotos: anotados arriba en Evidencias.
5. Menor, ficha: «Bloqueo» marcado como histórico y `## Archivos` al día.
6. Menor, regla de partes: una sola definición, `PlanMarkModel.MinPointsOfAPart` (la usan modelo y muestras). El ensamblador (`RoadPlanAssembler`, fuera de las rutas reclamadas) conserva la suya; los tests `TheModelAndTheAssemblerAgreeOnWhichStrokesAreParts` y `TheSamplesBuildOneEvaluationPartPerPartOfTheModel` fallan si divergen. Propuesta para la principal: hacer pública la constante del ensamblador y que el modelo la use.

## Dependencias
- Depende de: 018a-1; 012 (hecha). Textos en serie con 017b, 018b-2, 020 y 021b-2.
- Desbloquea: 018b-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
