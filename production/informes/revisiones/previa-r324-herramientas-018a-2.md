---
titulo: Revisión previa de la rama sesion/r324-herramientas-018a-2
sistema: herramientas-de-trazado
estado: borrador
fecha: 2026-12-19
relacionados:
  - production/stories/herramientas-de-trazado/historia-018a-2a-modelo-de-marcas-del-plano.md
  - production/stories/herramientas-de-trazado/historia-018a-2-validez-del-plano-a-la-vista.md
---

# Revisión previa: r324 (018a-2a y 018a-2)

Sesión de solo lectura r330. Diff `main...sesion/r324-herramientas-018a-2` (11 archivos, 11 commits). Sin compilar y sin tests.

## Filtro sin modelo
- `tools/comprobar-premisas.ps1` sobre el worktree de r324: sin hallazgos.
- Último registro de batería completa: `2026-12-19-bateria.md` (main c0f6c8e2, PASS). La rama dice que la batería rápida y las lentas de `Content` y `Session` están en verde.

## Lo comprobado sin defectos
- Arquitectura: `src/Game/Tools` no nombra `Simulation.*` (`PreviewResult` es de `Presentation.Tools`). Presentation sin Godot. No hay excepciones nuevas en `ArchitectureTests` ni marcas `text-literal-ok`.
- Tabla código→clave (`PlanMarkModel.cs:33-50`): están las 15 constantes de `RoadPlanReasons`, `junction_*` incluidas (valen lo mismo que `JunctionLimits`). Cada código tiene su test por reflexión en el modelo y en `.po`.
- Claves `tools.class.*` y `tools.reason.*` (incluida `unknown`) presentes en `en` y `es`, todas sin argumentos. `Ca24_SpanishHasEveryEnglishKey` cubre la paridad. Las claves `tools.status.*` ya existían.
- Los índices de las partes coinciden con el evaluador: una parte por trazo con ≥ 2 puntos, primero los trazos y después el que está en curso (`RoadPlanAssembler.Assemble`, `RoadPlanEvaluator.Evaluate`).
- Sin reservas por fotograma: `_Process` compara la referencia de la lista y el getter `Marks` no reserva memoria si nada cambia. El cambio de idioma redibuja. Una lista vacía limpia la malla y oculta las etiquetas. Un trazo de un punto no deja marca.
- TDD: `3012ac14` y `eeb22ed9` (test) van antes de sus `feat`. La sección `## Revisión de código` de las fichas es cierta en lo que dice, pero no vio los hallazgos 1 y 2.

## Hallazgos

1. **Medio**, `src/Presentation/Tools/PlanMarkModel.cs:82`. El estado «consulta fallida» no comprueba la versión. `CurrentEvaluation` (l. 95) descarta una respuesta que no es de la versión actual, pero `status` usa `_result is { Succeeded: false }` sin mirar `Version`. Escenario: falla la consulta de la versión 5 y el jugador añade un punto (versión 6). Todas las partes muestran «No se pudo comprobar el plano» en lugar de «Calculando…». Lo mismo pasa tras `ShowSample("failed")` y una edición. Esto contradice el contrato del propio modelo («An answer for another version of the plan counts as none»), CA-H018a2a-3 y la regla 5 («mientras calcula… calculando»). Ningún test lo cubre: `AResultForAnotherVersionOfThePlan_CountsAsNone` solo prueba con un éxito. Arreglo: test con `Failure` de otra versión que espera `tools.status.calculating`. Después, calcular `status` solo cuando `_result.Version == _plan.Version`.

2. **Medio**, `src/Presentation/Tools/PlanMarkSamples.cs:1` y `src/Game/Tools/RoadToolNode.cs:91-93`. La exportación de depuración no compila. Godot.NET.Sdk 4.7.2 (`Sdk.targets:19`) añade `DEBUG` en `ExportDebug` solo al proyecto de Game. `Presentation.csproj` es `Microsoft.NET.Sdk` y solo define `DEBUG` con `Configuration == Debug`. Con `-c ExportDebug`, Game compila `ShowSample`, pero `PlanMarkSamples` no existe en Presentation, y eso da CS0103. En el editor (Debug) y en ExportRelease sí compila, así que la batería no lo ve. Es la primera dependencia `#if DEBUG` entre ensamblados del repositorio. Arreglo (una línea, sin tocar csproj): en `RoadToolNode` usar `#if TOOLS` (Godot solo lo define en Debug, que es cuando Presentation tiene `DEBUG`). Otra opción es definir `DEBUG` para `ExportDebug` en `Directory.Build.props`, pero eso es de la principal.

3. **Menor**, `src/Game/Tools/PlanDrawing.cs:53`. La trama de «Ajustada» es un rayado diagonal (`(x + y) % 8 < 2`). La especificación reserva el rayado diagonal para «no construible» (requisitos visuales, «Validez sin depender del color»: «no construible: rayado diagonal»). «No construible» (l. 56) es el mismo rayado más el cruzado. En gris, y con la vista lejana, las dos se confunden. Arreglo: dar a «Ajustada» una trama que no sea diagonal (por ejemplo, rayas a lo largo del trazo o un discontinuo) y anotarlo en «Qué debe mirar el usuario».

4. **Menor**, historial de la rama. Dos commits `feat` intermedios están rotos. `ecc2fabb` compila, pero falla `ArchitectureTests` y `NoLiteralsInCodeTests` (lo dice su `## Bloqueo`). `3632ac66` no compila: es un `git mv` puro que deja `internal static class PreviewSamples` (namespace `TheGrass.Game.Tools`) dentro del ensamblado de Presentation, mientras `RoadToolNode` aún lo llama, y eso da CS0122. Lo arregla `aef47260`. `integrar.ps1` no lo detecta, porque solo exige un `test(...)` antes, y ese requisito se cumple. `git bisect` sí tropieza con esos commits. Arreglo, sin reescribir la historia: anotar en `## Evidencias` de la 018a-2 que `ecc2fabb` y `3632ac66` no son puntos válidos de bisección (`git bisect skip`). La principal puede, si quiere, fusionar con `--squash` esa pareja.

5. **Menor**, `historia-018a-2-validez-del-plano-a-la-vista.md`, `## Bloqueo`. La sección sigue diciendo «Estado real: **sigue `Lista`, no `Implementada`**» y nombra `PreviewSamples` en Game, en contra de la cabecera (`Implementada`) y de `## Archivos` (que aún lista `src/Game/Tools/PreviewSamples.cs`). El párrafo «Resuelto» lo corrige más abajo, pero `comprobar-historia.ps1` o quien lea en diagonal se lleva el estado equivocado. Arreglo: tachar o reescribir esa frase en pasado y poner `src/Presentation/Tools/PlanMarkSamples.cs` en `## Archivos`.

6. **Menor**, `src/Presentation/Tools/PlanMarkSamples.cs:29`. La regla «una parte por trazo con ≥ 2 puntos» está escrita tres veces: el `2` literal aquí, `MinPointsOfARoad` en el modelo y `MinPointsOfASection` en `RoadPlanAssembler`. Ningún test cruza el modelo con el ensamblador. Si el ensamblador cambia su regla, el modelo pinta la parte i con la respuesta de otra sin que nada falle. Arreglo: un test que monte el plan con `RoadPlanAssembler` y compruebe que `Marks.Count == plan.Sections.Length`, con un trazo de un punto en curso. Además, usar en las muestras una constante con nombre (o el recuento del ensamblador).

## Descartado
- La suscripción a `LanguageChanged` sin baja (`RoadToolNode.cs:61`): sigue el mismo patrón ya aceptado en `ToolPanel.cs:153`, y el delegado solo marca un campo.
- El límite de superficies de `ImmediateMesh` con muchos trazos: ya pasaba en la 018a-1 (una superficie por trazo).
- La captura CA-H018a-5 pendiente no cuenta como hallazgo: solo la puede revisar el usuario.

## Repaso (r333, 2026-12-19)
Solo lectura de `fa6a60b5..sesion/r324-herramientas-018a-2` (`bd2c7a37`..`945e0573`). No he compilado: lo he razonado con `Godot.NET.Sdk/4.7.2` (`Sdk.props:12`, `Sdk.targets:19-21`) y con `TheGrass.sln`.
1. **Cerrado.** `PlanMarkModel.cs:84` exige `Version == _plan.Version`, igual que `CurrentEvaluation`. El test `AFailureForAnotherVersionOfThePlan_SaysCalculating_NotFailed` va antes (`bd2c7a37`) y la ficha anota su fallo con la aserción.
2. **Cerrado.** `TOOLS` solo existe en `Debug`, y en `Debug` Presentation tiene `DEBUG`. En `ExportDebug`, `ExportRelease` y `Release` del proyecto suelto, `ShowSample` no se compila. Hay un defecto que sigue la misma pista: el N1.
3. **Cerrado.** Las UV van con `u` a lo largo y `v` de través (`PlanDrawing.cs:97-98`), así que `y % 4 < 2` da rayas a lo largo del trazo. Se distinguen de los puntos de «desconocida» y de las aspas de «no construible», y el texto sigue encima. Falta la captura (la ve el usuario).
4. **Cerrado.** `## Evidencias` de la 018a-2 anota `ecc2fabb` y `3632ac66` con `git bisect skip`.
5. **Cerrado.** `## Bloqueo` queda como histórico y `## Archivos` lista `PlanMarkSamples.cs`. El recuento lo recojo en N2.
6. **Cerrado con el test.** El arreglo pedido eran el test cruzado y una constante con nombre en las muestras, y están las dos cosas. `TheModelAndTheAssemblerAgreeOnWhichStrokesAreParts` usa el `RoadPlanAssembler` real con un trazo de un punto terminado y otro en curso, y falla si el ensamblador pasa a 1 o a 3. Por eso no exijo hacer pública la constante del ensamblador: queda como mejora opcional para la principal, porque toca `src/Simulation/Preview/` y esas rutas no están reclamadas.

Nuevos:
- N1. **Menor**, `src/Presentation/Tools/PlanMarkSamples.cs:1` (`#if DEBUG`), con `RoadToolNode.cs:91` y `PlanMarkModelTests.cs:172`. En `TheGrass.sln`, la configuración `Release` compila Game como `Debug` (`A72E76E0….Release = Debug`) y Presentation como `Release`. Con `dotnet build TheGrass.sln -c Release`, Game tiene `TOOLS` pero Presentation no tiene `PlanMarkSamples`, y eso da CS0103. El test nuevo también lo usa sin guarda: `dotnet test -c Release` no compila Presentation.Tests. Ningún script del repositorio compila en Release, así que la batería no lo ve. Lo he razonado con el mapeo de la solución, sin compilar. Arreglo de una línea: quitar `#if DEBUG`/`#endif` de `PlanMarkSamples.cs`. Es puro y sin Godot, y la entrada sigue cerrada por `#if TOOLS` en Game. Después, ajustar el comentario de `RoadToolNode.cs:92` y la frase «solo `#if DEBUG`» de la ficha 018a-2.
- N2. **Menor**, ficha 018a-2, `## Archivos`: dice «Producción: 5» y lista 6 rutas. Arreglo: poner 6 y anotar que `PlanMarkModel.cs` es de la 018a-2a y aquí solo lo toca el arreglo 1.
- Descartado: `e025cf17` mezcla el arreglo 1 (conducta) con el cambio de nombre de la constante (refactor). Separarlos exige reescribir la historia, y eso está prohibido. El refactor son 3 líneas sin cambio de conducta y lo cubren los tests. La principal puede fusionar con `--squash` si quiere.
- Sin defectos: el comentario de `PlanDrawing.cs:31-32` coincide con las tramas, y el test cruzado con el ensamblador no depende ni de `TOOLS` ni de `DEBUG`.

### Segundo repaso (r337, 2026-12-19)
Solo lectura de `b8416762` sobre `sesion/r324-herramientas-018a-2`, sin compilar.
- **N1 cerrado.** `PlanMarkSamples.cs` ya no lleva guarda `#if` y existe en todas las configuraciones. Solo lo nombran `RoadToolNode.cs:94` (dentro de `#if TOOLS`, `:91`) y `PlanMarkModelTests.cs:172` (sin guarda y sin necesitarla). `TheGrass.Game.csproj:15` referencia Presentation sin condición. Así compilan Debug y Release de la solución (Game en Debug, con `TOOLS`) y también ExportDebug y ExportRelease del proyecto suelto (sin `TOOLS` no hay `ShowSample`). En el flujo de la partida, nadie llama a `ShowSample` ni a `PlanMarkSamples`.
- **N2 cerrado.** La ficha dice «Producción: 6» y lista 6 rutas. Son las del diff `main...` en `src/` y `data/`, menos `PlanMarkClass.cs`, que pertenece a la 018a-2a.
- Los comentarios nuevos son correctos: `RoadToolNode.cs:92` (`TOOLS` solo en el editor y en Debug) y el resumen de `PlanMarkSamples`. La ficha (Cómo se inyecta, Resuelto, Evidencias con el fallo inicial de N1, punto 7) está al día. Detalle sin consecuencia: la marca `[PREGUNTA …]` dice «muestras compiladas solo en Debug». Recoge la decisión de entonces, y la entrada (`ShowSample`) sigue siendo solo de Debug.

Veredicto: APROBADA
Hallazgos abiertos: 0
