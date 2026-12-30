# Historia 041: El trazo se recorta en la boca y se parte al cruzar un hueco

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, regla 32
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1202-bocas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1141: el recorte no cambia con el desagüe de los extremos; r1137: creada)

## Contexto
**Origen**: respuesta 6 del usuario (2026-12-29): si el trazo cruza una zanja, quedan dos acequias. Fuente: [propuesta](../../../docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md), §2.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), regla 32 (boca) y caso límite del trazo que atraviesa un río; `agua/obras-hidraulicas` (aprobada), regla 3.
**Pruebas**: CA-50 y CA-52.
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0020 (aprobado), D2 y nota del 2026-12-29; ADR-0010 y ADR-0011 (aprobados), captura.
**Ensamblados**: Simulation (Preview), Presentation y Game · **APIs de Godot**: ninguna nueva

### Qué hay hoy (leído en el código)
- Las zanjas excavadas con forma se publican en `PublishedEarthworks.Excavations`. El cauce **no se publica**: solo está en `InitialTerrain.StaticWater` (cauce, ramblas, meandros y charca), que sale de la semilla. `ValleyTools.cs` crea el `CaptureBuilder` y puede pasárselo.

## Criterios de aceptación
- [ ] `DitchMouths` recibe la cadena de celdas y las celdas de hueco, y devuelve los tramos de tierra con sus bocas. Test antes (aserción que falla: una cadena que acaba con 3 celdas dentro de una zanja conserva 3 caras (la de la orilla y 2 interiores) y se espera 1).
- [ ] Empieza dentro: se corta en la celda del hueco pegada a la orilla y `OpensAtStart` es verdadero. Acaba dentro: igual, con `OpensAtEnd`.
- [ ] Cruza un hueco: dos acequias en el mismo plano, sin ninguna cara dentro. Cruza dos huecos: tres. La toma ajustada solo vale para la primera.
- [ ] Un trazo entero dentro de un hueco no deja caras y se descarta sin preguntar (caso límite de la extensión).
- [ ] La parte recortada conserva el trazo original: una recta sigue recta y un arco sigue siendo el mismo arco, más corto. El largo de cada acequia es el de su parte (± 1 mm).
- [ ] Una hondonada natural, una explanada, un bancal y un camino **no** son huecos **para recortar o partir el trazo**: la acequia corre por ellos. Una rama que nace de otra acequia tampoco.
- [ ] Un hueco es una celda del cauce, de una rambla o de la charca, o de una zanja excavada con forma, **si está más baja que su vecina de tierra** `[PREGUNTA: aplicada la recomendada: si el jugador rellena el cauce, esa celda deja de ser hueco]`. Para **desaguar** es otra regla: cuenta cualquier terreno más bajo que toque el extremo, explanadas y bancales incluidos, y la aplica el agua, no el trazo ([046](historia-046-la-acequia-desagua-en-terreno-mas-bajo.md); usuario, 2026-12-29).
- [ ] De ida: evaluar → comando → manejar sobre el mismo mundo, sin rechazo, en los casos anteriores.
- [ ] La captura se pide una vez: tras 10 cambios del cursor sobre el mismo mundo, un contador da 1 cálculo del cauce.

## Archivos
Producción: 5 (≤ 5).
- src/Simulation/Preview/DitchMouths.cs (nuevo)
- src/Simulation/Preview/DitchPlanEvaluator.cs (lo crea la 014)
- src/Simulation/Preview/WorldCapture.cs
- src/Presentation/Tools/CaptureBuilder.cs
- src/Game/Valley/ValleyTools.cs (le da el cauce)
Tests: `tests/Simulation.Tests/Preview/DitchMouthsTests.cs` (nuevo) y los del evaluador; `tests/Presentation.Tests/Tools/`.

## Fuera de alcance
- Alargar el trazo hasta el terreno más bajo, o avisar de que el extremo va a desaguar: ni una cosa ni la otra (decisión del usuario).
- El dibujo del plano ([016](historia-016-trazar-una-acequia-en-el-valle.md)). Un acueducto para pasar sin llenar la zanja: fuera del MVP.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cinco.

## Qué cambia en el hash, la huella y el soak
Nada: la captura y el evaluador están fuera del hash.

## Dependencias
- Depende de: 014, 040 y 052 (los trozos de un trazo partido van en el mismo comando).
- Desbloquea: 015 y 016.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (con las firmas y sin comportamiento):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DitchMouthsTests|FullyQualifiedName~DitchPlanEvaluatorTests"` → 15 fallan, 38 pasan.
- `DitchMouthsTests.Split_GivesTheStretchesOfLandWithTheirMouths` (8 casos): `NotImplementedException`.
- `Evaluate_EndingInTheWater_…`: `Assert.Equal() Failure: Collections differ` (sobran las caras 332 y 334).
- `Evaluate_CrossingAHole_…`: `Expected: 2 · Actual: 1`. `Evaluate_WhollyInAHole_IsDiscarded`: `Collection was not empty`.
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~CaptureBuilderTests"`:
`Build_AfterTenMovesOfTheCursor_AsksForTheWaterOnce` → `Expected: 1 · Actual: 0`.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 016.)
- [ ] /revisar-codigo aprobado.
