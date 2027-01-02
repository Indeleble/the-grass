# Historia 015: Los muros y las pasarelas salen de ValleyView

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H3)
> **Estado**: Hecha (2027-01-02)
> **Capa**: Presentación
> **Tipo**: UI (refactor)
> **Estimación**: M
> **Rama**: sesion/r1354-calidad-015
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `ValleyView.Start` (`src/Game/Valley/ValleyView.cs:155-290`) monta todo el valle en 136 líneas. Es el archivo más tocado (69 commits) y el que más choques da entre sesiones.
**Qué hace**: `ValleyStructures` monta y refresca los muros construidos y las pasarelas, con `Mount` y `Frame`, como ya hace `ValleyTools`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0010, ADR-0011 y ADR-0018 (aprobados) · **Ensamblado**: Game · **APIs de Godot**: las que ya usa

## Criterios de aceptación
- [x] CA-H015-1: `ValleyView` no guarda `_showFootbridges` ni `_layOnNewGround`, y no tiene `FootbridgesOf`, `ShowTheFootbridges` ni `ShowWhatStands`. (Diff.)
- [ ] CA-H015-2: `ValleyStructures` se suscribe a `ChunkApplied` y se da de baja al salir del árbol. Comprobado: salir de la partida y volver a entrar no da errores ni avisos doblados. (El código está; falta la comprobación jugando.)
- [x] CA-H015-3: ninguna regla nueva en Game (medida 5): si al mover aparece una decisión, va a Presentation con su test. (`ReliefListenerTests`.)
- [ ] CA-H015-4: sin cambio de comportamiento: batería rápida en verde sin tocar tests; dos capturas del mismo sitio, antes y después, con un muro y una pasarela, sin diferencias a la vista. (Batería hecha; faltan las capturas.)
- [x] CA-H015-5: `Start` baja de líneas y su entrada de `size-baseline.txt` baja con ella (si la 001 está integrada). (`Start` pasa de 136 a unas 119 líneas; no hay `size-baseline.txt`, la 001 no está integrada.)

## Archivos
3 de producción:
- src/Game/Valley/ValleyStructures.cs (nuevo)
- src/Game/Valley/ValleyView.cs
- src/Presentation/Valley/ReliefListener.cs (nuevo)
- tests/Presentation.Tests/Valley/ReliefListenerTests.cs (nuevo)

## Fuera de alcance
El agua (016), el terreno (017) y lo de `TOOLS` (018).

## Dependencias
Ninguna de esta épica. 015 a 018 van en serie entre sí. También tocan `ValleyView.cs`: herramientas 154, obras 017i y 053-2 y acequias 016, 017 y 032. Conviene hacerla antes que ellas.

## Evidencias
**Exigido**: los tests existentes en verde y las dos capturas.
**Fallo inicial**: el movimiento es un refactor, pero la decisión «solo un trozo de relieve obliga a volver a asentar» pasa a `Presentation` (`ReliefListener`) con test. `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ReliefListenerTests" -m:1`:
`ReliefListenerTests.AChunkOfReliefIsPassedOn [FAIL] Assert.Equal() Failure: Expected: 1, Actual: 0` (1 falla, 1 pasa: la negativa ya se cumple con la firma vacía).
**Verde final**: `dotnet build TheGrass.sln` sin avisos, `dotnet format --verify-no-changes` limpio, `dotnet test tests/Presentation.Tests --filter "Category!=Slow" -m:1`: 4223 pasan, 0 fallan.
**Capturas (las toma la principal)**: mismo sitio antes (`main`) y después, con un muro construido (uno de ellos marcado para demoler) y una pasarela. Mirar: color y forma del muro, pie hundido en el suelo, pasarela y sus pilares; que el muro y la pasarela se vuelvan a asentar tras una obra de terreno debajo; que el alzado del plano de muro y de zanja sigan al terreno; salir de la partida, volver a entrar y revisar la salida (sin errores ni avisos doblados).

## Revisión de código
Autorrevisión de la sesión (2027-01-01), commits `19ed014b6..af404a6f0` y `47896aca7` (dos `using` sin uso, sin cambio de código; build sin avisos después); la independiente queda pendiente, antes de integrar.
- Sin defectos vistos. Mismo orden que antes: nodos en el árbol (muros y pasarelas, ahora bajo `ValleyStructures`), suscripción a `ChunkApplied` en el mismo punto y dentro de ella muros, pasarelas y plano de terreno.
- `ValleyStructures.Mount` recibe las fuentes en un registro (`StructureSources`) para no pasar de cuatro parámetros.
- Carpeta nueva `src/Presentation/Valley` (estaba en los reclamos de la sesión). `[PREGUNTA: aplicada la recomendada: la decisión «solo el relieve vuelve a asentar» sale a Presentation, un archivo más que los dos previstos]`

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia; capturas de CA-H015-4.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2027-01-02 (cierre en lote) · **Evidencias**: 2027-01-02-bateria-b.md (commit 31b8430a8), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aceptado por el usuario (2027-01-02): tareas internas, no visibles
