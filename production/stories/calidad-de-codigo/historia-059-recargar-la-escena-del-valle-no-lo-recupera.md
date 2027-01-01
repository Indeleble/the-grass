# Historia 059: Al recargar la escena del valle, el valle vuelve a dibujarse

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: CA-H015-2 (capturas del 2027-01-01, `production/informes/evidencias/calidad-de-codigo-015/03-*`)
> **Estado**: Implementada
> **Rama**: sesion/r1363-calidad-059
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S

## Problema
Con la partida viva, al recargar la escena solo quedan cielo, reloj y botones. Sin errores en la salida.
Causa probable, leída en el código y sin probar: `FullSnapshotRequest` (`src/Simulation/Publication/FullSnapshot.cs`) entrega la foto completa una sola vez mientras se siga pidiendo, y `ValleyView` no retira la petición al salir.

El juego todavía no deja salir de la partida y volver; lo hará al cargar partidas.

## Archivos (máximo 5)
- `src/Game/Valley/ValleyView.cs`
- `src/Simulation/Publication/FullSnapshot.cs` (solo si la causa lo exige)

**CA-H059-2, sin comprobar (2027-01-01):** el juego no tiene hoy ninguna forma de recargar la escena, así que el fallo no se ve jugando. Se comprobará cuando exista cargar partida (montaje); hasta entonces la historia queda `Implementada`.

## Criterios de aceptación
- [x] CA-H059-1: test que pide la foto completa, suelta la petición y la vuelve a pedir, y la recibe otra vez. (`FullSnapshotTests.ARequestReleasedAndMadeAgain_IsMetAgain`; con el tiempo corriendo, `BetweenStepsViewTests.WithTimeRunning_ANewViewThatAsksForTheFullSnapshot_GetsIt`)
- [ ] CA-H059-2: en el juego, al recargar la escena se ven terreno, agua, muros, pasarelas y excavaciones (captura). **Pendiente.**
- [x] CA-H059-3: sin cambio de hash. (SimCli con río, ver «Verde final»)

## Revisión de código
Autorrevisión sobre `b2a5aaf55`; falta la revisión independiente, obligatoria por tocar `src/Simulation`.
- Sin defectos conocidos. Para el revisor: el orden entre hilos en `PublisherRegistry.PublishBetweenSteps` (se lee el interés y después la liberación).
- Si la publicación pedida para la foto lanza una excepción con el tiempo corriendo, no se reintenta (igual que con cualquier interés en pausa); un publicador que lanza ya es un fallo de la partida.
- Ningún test cubre la llamada de `ValleyView._ExitTree` (presentación de Godot): la cubre CA-H059-2.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Publicacion.FullSnapshotTests|FullyQualifiedName~BetweenStepsViewTests" -m:1`):
```
FullSnapshotTests.ARequestReleasedAndMadeAgain_IsMetAgain(aStepRunsBetween: False) [FAIL]  Assert.Single() Failure: The collection was empty
FullSnapshotTests.ARequestReleasedAndMadeAgain_IsMetAgain(aStepRunsBetween: True)  [FAIL]  Assert.Equal() Failure: Expected: 1, Actual: 0
BetweenStepsViewTests.WithTimeRunning_ANewViewThatAsksForTheFullSnapshot_GetsIt    [FAIL]  Assert.Equal() Failure: Expected: 1, Actual: 0
Con error: 3, Superado: 22, Total: 25
```

**Verde final** (`b2a5aaf55`):
- `dotnet build`: 0 avisos, 0 errores.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: 4226 y 12748 superadas, 1 omitida, 0 fallos.
- Lentas en Release (publicación, `Session`, `SimCli`): 71 superadas, 0 fallos.
- SimCli con río, `--seed 1 --days 1`: 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, `data_hash` `680997d75771…`; sin rechazos ni violaciones de conservación.
- `dotnet format --verify-no-changes`: solo avisa de `tests/Simulation.Tests/Roads/FootbridgeAccessTests.Hillside.cs`, que la rama no toca.

**Causa** (confirmada con los tests, más amplia que la probable):
1. La petición atendida solo se daba por soltada si había una publicación entre pasos entre «no la pido» y «la pido», y `ValleyView` no la soltaba al salir.
2. Con el tiempo corriendo, nadie publicaba entre pasos para la vista nueva, y ningún paso construye la foto completa.

**Desviaciones**: además de los dos archivos de la ficha, `PublicationPool.cs` (recuerda la liberación), `PublisherRegistry.cs` (la consume) y `BetweenStepsView.cs` (pide la publicación también con el tiempo corriendo). Cinco en total, el límite de la ficha. En `size-baseline.txt` solo bajan dos cifras de `ValleyView` (`Start` deja de recalcular la paleta y de guardar una variable de un solo uso).

**Pendiente**: CA-H059-2. `run_project` pide una confirmación que una sesión sin ventana no puede dar. Qué mirar: recargar la escena del valle (en pausa y con el tiempo corriendo) y comprobar que se ven terreno, agua, muros, pasarelas y excavaciones.

## Definición de hecho
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
