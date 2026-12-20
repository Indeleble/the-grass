# Revisión previa: sesion/r423-render-039 (historia 039, limpieza de la cámara)

> **Revisor**: sesión r426-previa-r423 (solo lectura, Opus) · **Fecha**: 2026-12-19 · **Diff**: `main...sesion/r423-render-039` (`d9c054fe..f4113c92`, 5 commits, 4 archivos de producción)
> **Origen**: menores 3 y 8 de `2026-12-19-render-hecho-revision-independiente.md`; CA-H039-2 pasó a la 039b (no se cuenta como falta).

## Filtro sin modelo
- `comprobar-premisas.ps1 -Raiz <worktree r423 en f4113c92>` sobre `src/Game/Valley`, `src/Game/Input`, `src/Presentation/Tools` y `src/Presentation/Camera`: sin hallazgos (las cuatro).
- Sin compilar ni pasar tests: se toma el verde de la ficha.
- `git grep "no_tool" sesion/r423-render-039 -- src`: una sola aparición, `src/Presentation/Tools/ToolSelector.cs:34`. Ningún literal ni duplicado en `src/Game`.

## Comprobado sin defecto
- **CA-H039-1.** `CameraController.PointerLeft()` pone `_cursor = null`; `LoseFocus` lo llama; `Tick` solo suma `EdgeMoves` con cursor conocido, así que con `edge_scroll` la cámara se para al salir el ratón o perder el foco. No queda atascada: `PointerMoved` y `ButtonChanged` vuelven a fijar `_cursor` al primer movimiento dentro de la ventana; la rueda sin cursor usa el centro (comportamiento previo). `GodotInputAdapter._Notification` emite `PointerLeft` con `NotificationWMMouseExit` (se propaga a todos los nodos, como el `FocusOut` que ya usaba) y `CameraNode` se suscribe en `Subscribe` y se desuscribe en `Unsubscribe` (`_ExitTree`), simétrico.
- **Tests de CA-1 no vacuos.** Los dos tests parten de un cursor en `(0, 450)` y el tercero (`Tick_WithTheCursorAtTheEdge_StillScrolls`) prueba que ese mismo montaje sí desplaza: el fallo inicial `Expected 2000 · Actual 1925` es de aserción, con `PointerLeft` vacío que compilaba.
- **CA-H039-3.** `ToolSelector.NoToolProfileId` pública y única; `CameraController` y `CameraNode` la usan. Que la dueña sea `Presentation.Tools` es correcto: `ToolSelector` ya decide el perfil activo y `Game` depende de `Presentation`, no al revés.
- **TDD y commits.** `test(...)` antes de cada `feat(...)` (`d9c054fe` → `e8c0b096`, `18f2ec31` → `beaead15`), con firmas que compilan. 4 archivos de producción (≤ 5). Sin Godot en `Presentation`, sin números de diseño, comentarios del porqué.
- **Ficha.** CA-H039-2 tachado con su nota y la 039b citada; un solo **Verde final**; capturas PENDIENTES con «qué debe mirar el usuario».

## Hallazgos

### 1. Menor (cerrado en `9bda09f7`): el test de declaración única también cuenta las constantes de los propios tests
- **Dónde**: `tests/Presentation.Tests/Valley/NoToolProfileIdTests.cs:13-14` y `:19-25`; `tests/Presentation.Tests/Valley/ValleyFixtures.cs:12`.
- **Escenario**: `CameraController.cs` se compila enlazado dentro de `Presentation.Tests`, así que `typeof(CameraController).Assembly` es el ensamblado de tests y el barrido recorre todas sus clases. Cualquier test futuro que declare `const string X = "no_tool"` (hoy hay siete tests con ese literal en línea) rompe `TheNoToolProfileId_IsDeclaredOnlyOnce` sin que haya ningún duplicado en producción. Es lo que obligó a pasar `ValleyFixtures.Profile` y la constante del propio test a `static readonly`: ese cambio funciona, pero tapa el problema en vez de quitarlo. Además el test no ve `CameraNode` (no se compila ahí, limitación ya anotada en la ficha).
- **Arreglo**: filtrar los tipos cuyo espacio de nombres empieza por `TheGrass.Presentation.Tests` (o barrer solo `typeof(ToolSelector).Assembly` y los tipos de `TheGrass.Game`) y devolver `ValleyFixtures.Profile` a `const`. Test antes: una constante `"no_tool"` de un tipo de prueba anidado no debe contar.

### 2. Menor (cerrado en `a8bc66ec`): el Verde final no da las cifras de todos los ensamblados y la DdH contradice las capturas
- **Dónde**: `production/stories/render-del-terreno-y-camara/historia-039-limpieza-de-la-camara.md:28` y `:23`.
- **Escenario**: el Verde final solo cita `Simulation.Tests 8752/8752`; el código tocado se prueba en `Presentation.Tests`, cuya cifra no aparece (el informe de la sesión reconoce que `tail` solo le dejó ver el último ensamblado). Quien cierre la historia no puede comprobar que los tres tests nuevos de cámara y los dos de `NoToolProfileIdTests` pasaron. Además la línea de la Definición de hecho dice «captura … (N/A)» mientras **Capturas** queda PENDIENTE de revisión del usuario.
- **Arreglo**: pasar `dotnet test tests/Presentation.Tests --filter "Category!=Slow" -m:1` y anotar su recuento (y el de los demás ensamblados de la batería rápida); quitar el «(N/A)» de la captura o anotar que es la captura pendiente de **Capturas**. Para esa captura conviene añadir a «qué debe mirar»: con la ventana sin foco, pasar el ratón por su borde (Windows entrega movimiento a ventanas sin foco; `PointerMoved` volvería a activar el borde, comportamiento que el CA no fija).

## Descartado
- `beaead15` (`feat`) retoca `NoToolProfileIdTests.cs` (de `const` a `static readonly`). No invalida el TDD: el fallo inicial anotado (`Actual: "CameraController.ProfileId"` en el índice 0) es de aserción y por la razón esperada, y la ficha lo declara. Su causa de fondo es el hallazgo 1.

## Repaso de los arreglos (2026-12-20, sesión r430-repaso-r423, solo lectura, Opus)
Commits `9bda09f7` (test) y `a8bc66ec` (ficha). Sin compilar ni pasar tests. `git diff f4113c92 sesion/r423-render-039 -- src`: vacío, la producción no cambia desde la previa.
- **Hallazgo 1: CERRADO.** `NoToolProfileIdTests.cs:23` descarta los tipos cuyo `FullName` empieza por `TheGrass.Presentation.Tests` (también los anidados y los generados por el compilador); `Literal` (`:13`) y `ValleyFixtures.Profile` (`ValleyFixtures.cs:12`) vuelven a `const`. La mutación anotada es creíble: `CameraController` está en `TheGrass.Game.Valley` (`src/Game/Valley/CameraController.cs:9`) y se enlaza en el ensamblado de tests (`Presentation.Tests.csproj:37`), así que el filtro no la tapa y un `const string MutationProbe = "no_tool"` añadiría `CameraController.MutationProbe` a la lista y rompería el `Assert.Equal`. `ToolSelector` (`TheGrass.Presentation.Tools`) sigue contándose.
- **Hallazgo 2: CERRADO.** Verde final con las dos cifras (Simulation.Tests 8752/8752, Presentation.Tests 1880/1881) y el único rojo, `StepClockTests.Frame_RunningClock_AllocatesNothingOverSixHundredFrames(stepsPerFrame: 5)`, explicado como ajeno (reloj, no cámara) e intermitente, que pasa aislado 13/13. La DdH remite a **Capturas** («pendiente del usuario») en vez de «(N/A)», y **Capturas** añade el caso de la ventana sin foco con el ratón en el borde.
- **¿Se puede cerrar con ese rojo?** Sí, sin repetir la batería: la rama no toca `src/Presentation/Time` ni sus tests, el fallo coincide con TD-520 (`deuda-tecnica.md:526`, misma fila `(5)`, mismo patrón bajo carga, 13/13 aislado) y la batería completa la pasa la principal al integrar. Lo que queda a la principal (no es defecto de la rama): es la **segunda** vez que falla y la TD-520 tiene ese disparador; toca actualizar la fila (visto también en r423) y pasarla de «Espera» a historia.
- **Nota sin gravedad:** la ficha no cita TD-520 por su id; la descripción basta para identificarla.
- **Defectos nuevos:** ninguno.

Veredicto: APROBADA
Hallazgos abiertos: 0
