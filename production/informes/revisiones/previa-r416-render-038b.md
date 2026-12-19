# Revisión independiente previa: sesion/r416-render-038b (historia 038b)

> Revisor: sesión r418-previa-r416 (Opus, solo lectura) · Fecha: 2026-12-19 · Diff: `main...sesion/r416-render-038b` (5 commits, `ee1bf9c2..e494a253`)
> Origen: hallazgo 2 (medio) de `2026-12-19-render-hecho-revision-independiente.md` (r363).

## Filtro sin modelo
- `comprobar-premisas.ps1 -Ruta src/Presentation/Camera` y `-Ruta src/Presentation/View`: sin hallazgos (sobre la copia de `main`; las líneas que añade el diff no traen Godot, `DateTime`, `Random` ni `GetHashCode`, comprobado a mano).
- Batería: se toma el verde de la ficha (Presentation 1875/1875, Simulation 8752/8752, `dotnet format` limpio). No he compilado ni pasado tests.

## Lo comprobado
1. **Llamadores del método viejo.** En `src/` y `tests/` de la rama ya no queda `SurfaceHeightAt`. El único consumidor que no es un test es `LineOfSight.cs:28`, que pasa a `CeilingAt`. `CameraConstraints` solo ve el agua a través de `_sight.LevelAt` (`LowestPivotM` en :193-194, `IsClear` en :219-224, `ClearPitchDeg` en :104 y :161), así que todos siguen viendo el techo. `GroundUnder` (`CameraGestures.cs:254-263`) usa `SurfaceAt`. Con null, `surface > ground.Y` vale false (comparación elevada de `float?`) y devuelve `ground`: no hay NullReference. En seco no cambia nada, porque `DryGround` y `Dry` devuelven null en los dos métodos. En `src/Game` no hay ninguna otra implementación del puerto ni otro llamador.
2. **Los tests.** `Scene.Under` usa solo el `TerrainPicker`, sin agua, así que los dos tests nuevos comparan con el suelo de verdad y no son vacuos. Con `FakeWater(_ => 10, _ => null)`, el código anterior (`GroundUnder` con el techo, como quedó en `ee1bf9c2`) agarra el plano de 10 m, y eso explica los fallos anotados (875,22 frente a 900; 10 frente a 0). Al pasar a `SurfaceAt` pasan por la razón correcta. Con un solo argumento, `FakeWater` usa el techo también como superficie, así que `Ca03_RightDrag_OverWater_GrabsTheSurface` sigue cubriendo el camino con agua debajo.
3. **Orden de commits.** `ee1bf9c2` (test) trae firmas, renombre, el stub null y los tests nuevos, y deja `GroundUnder` en `CeilingAt`: el comportamiento no cambia y los tests fallan por aserción (práctica 7). Después vienen el ajuste del test de la rueda (`bff83ea8`), `feat` en `0f759087` (una línea) y la retirada del test de la rueda (`7c3b6cf9`). El test va antes que la implementación y el relato de la ficha coincide con el historial.
4. **Forma.** Son 4 archivos de producción, sin Godot en Presentation y sin números de diseño. Los nombres dicen la intención y los XML doc explican el porqué. El stub `WaterCeilingMirror.SurfaceAt` lleva su motivo y su disparador («until there is water per cell»).
5. **Ficha.** Tiene Fallo inicial con aserción, un solo Verde final, capturas marcadas PENDIENTES, la decisión del stub explicada y la sección Revisión de código. La DdH sigue sin marcar, como corresponde a una historia Implementada.

## Hallazgos

### 1. Menor. CA-H038b-2 está marcado [x] y la rueda no tiene test que discrimine
- **Dónde**: `tests/Presentation.Tests/Camera/CameraGesturesTests.cs:103-128` y la ficha (CA-H038b-2 y la nota sobre la rueda).
- **Valoración con el código**: hoy `Wheel` (`CameraGestures.cs:83-105`) solo pasa por `PointUnder` → `GroundUnder` y por `AimFrom` → `GroundUnder`, así que el arreglo la cubre. Pero el criterio nombra la rueda, y el test que se descartó no discriminaba porque comparaba escenas con **techos distintos** (agua frente a seco). Si mañana alguien cambia la rueda para que llame a `CeilingAt` o use su propia elección de punto, ningún test lo detecta.
- **Arreglo (test mínimo, sin tocar producción)**: dos escenas con el **mismo techo**, de modo que el rig limita igual en las dos y solo cambia `SurfaceAt`:
  - `nextDoor = new Scene(Centre, water: new FakeWater(_ => 10, _ => null))`;
  - `under = new Scene(Centre, water: new FakeWater(_ => 10))`;
  - `Wheel(2, new ScreenPoint(700, 500), View)` en las dos;
  - `Assert.NotEqual(under.Rig.Desired.PivotZ, nextDoor.Rig.Desired.PivotZ, 0.01)` (o `DistanceM`).
  - Antes del `feat`, `GroundUnder` leía el techo y las dos escenas daban lo mismo, así que el test falla. Con el arreglo, una apunta al suelo y la otra al plano de 10 m.
  - Se escribe con TDD de regresión: se comprueba en local que falla con `GroundUnder` en `CeilingAt` y que pasa en la rama.
  - Opcional en el mismo commit: `WaterCeilingMirrorTests`, `SurfaceAt_AWetChunk_IsNullUntilWaterPerCell`, que fija el stub provisional y lo hace visible cuando llegue el agua por celda.
- **Alternativa**: descartarlo con el motivo escrito en la ficha (camino compartido) y desmarcar la parte «la rueda» del CA. No la recomiendo: el test cuesta unas 12 líneas.

## Nota para la principal (no es un hallazgo de la rama)
- Con `SurfaceAt` siempre a null, el cursor del juego elige **el lecho**, no la lámina, también sobre una balsa. Hoy no se ve, porque la lámina no se dibuja hasta la 026. Cuando la 026 la dibuje, la regla 1 («sobre el agua, su superficie») fallará a la vista.
- La 026 no menciona `SurfaceAt`, y el disparador solo está en la ficha 038b y en el comentario del stub. Propongo anotarlo en `hallazgos-abiertos.md`, o como criterio de la 026 o de la historia que publique el agua por celda: «`SurfaceAt` devuelve la superficie de la celda (o, como mínimo, el techo del trozo propio) antes de dibujar la lámina».

## Repaso (sesión r422-repaso-r416, 2026-12-19, solo lectura, sin compilar)
Commits repasados: `a7fb2ef6` (test) y `7ea723a2` (ficha). `e1844e04` es la fusión de `main`.
- **Hallazgo 1: CERRADO.** `CaH038b2_Wheel_WithHigherWaterNextDoor_ZoomsTowardsTheGroundNotTheSurface` (`CameraGesturesTests.cs:259-276`) usa `WheelOver`, que monta la misma escena y la misma rueda (`Wheel(1, (1100, 600))`) en los dos casos. El techo es de 10 m en los dos: `WaterOnlyNextDoor()` = `FakeWater(_ => 10, _ => null)` frente a `FakeWater(_ => 10, _ => 10)`. Solo cambia `SurfaceAt`, y eso lo lee únicamente `GroundUnder` (`CameraGestures.cs:261`), porque el rig y `LineOfSight` solo ven `CeilingAt`.
- **La aserción no es vacua.** `Assert.NotEqual` sobre `CameraState`, que es `readonly record struct` (`CameraState.cs:9`) y por tanto se compara por valor. Con la mutación (`GroundUnder` leyendo `CeilingAt`), las dos escenas recorren el mismo cálculo determinista con las mismas entradas y salen iguales bit a bit, así que el test cae. Eso coincide con lo que anota la ficha (`Values are equal`, PivotX 2005,38). Con el arreglo, una escena apunta al plano de 10 m y la otra al suelo. Observación sin gravedad: compara todo el estado y no comprueba el sentido que dice el nombre («hacia el suelo»), pero discrimina justo la mutación descrita.
- **Producción intacta.** `git diff e494a253 sesion/r416-render-038b -- src/` está vacío. El commit `test` solo toca `CameraGesturesTests.cs` (+19).
- **Ficha.** Tiene un solo **Verde final**, ahora con Presentation 1876/1876 (1875 más el test nuevo) y Simulation 8752/8752, cifras coherentes. La nota de la rueda se ha sustituido, no duplicado. El test opcional del stub de `WaterCeilingMirror.SurfaceAt` no se ha añadido. Era opcional y no cuenta como hallazgo.
- **Defectos nuevos:** ninguno.
- La «Nota para la principal» de arriba (`SurfaceAt` nulo hasta la 026) sigue valiendo. La principal ya la recogió como CA-H026-10 (`9727cc8e`).

Veredicto: APROBADA
Hallazgos abiertos: 0
