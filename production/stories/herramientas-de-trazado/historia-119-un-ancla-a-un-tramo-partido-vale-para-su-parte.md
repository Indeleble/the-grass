# Historia 119: Un ancla a un tramo partido vale para la parte que contiene el punto

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-26)
> **Capa**: Simulación · **Tipo**: Lógica · **Estimación**: S · **Modelo**: Opus (núcleo)
> **Origen**: hallazgo J2 de `production/informes/revisiones/hallazgos-abiertos.md` (revisión previa r812, M2)
> **Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobada), regla 8; `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), reglas 4 y 8 · **ADR**: ADR-0003 (aprobado) D7, ADR-0016 (aprobado) D8
> **Cambia la simulación**: sí
> **Última actualización**: 2026-12-25

## Contexto
Hay un camino S construido. En pausa, el jugador confirma A, que lo cruza, y B, que se une a S en otro punto con el imán. El ancla de B es `Segment` con el identificador de S (`src/Presentation/Tools/RoadMagnet.cs:214-224`). Al aplicar A, S queda `Split`, que es un estado final: `AnchorsStand` (`src/Simulation/Roads/BuildRoadHandler.cs:97-104`) falla y B vuelve con `ResultChanged`, aunque su huella coincida. Además `SectionEnds.Propose` lee el eje de S por ese identificador.

`[PREGUNTA: aplicada la recomendada: un ancla a un tramo partido vale para la parte viva del mismo camino que contiene el punto (la más cercana; en empate, la de identificador menor). Si ninguna parte viva contiene el punto, o el tramo se retiró por otra causa, se rechaza con `ResultChanged`]`

## Criterios de aceptación
Tests antes que la implementación, en `tests/Simulation.Tests/Roads/AnchorOnASplitSectionTests.cs` (nuevo).
- [ ] CA-H119-1: con S construido, A que lo cruza y B anclado a S en otro punto, evaluado B sin A, al aplicar A y después B en el mismo paso se aplican los dos. (Aserción que falla hoy: B vuelve con `ResultChanged`.) B queda unido a la parte de S que contiene el punto.
  - **Límite** (revisión previa r821, M1): probado solo en llano. En terreno irregular el perfil de la parte se muestrea a otras distancias que el de S, la altura del enlace cambia un poco y con ella el movimiento de tierras y el coste, que entra en la huella: B puede rechazarse con `ResultChanged` aunque el ancla se resuelva bien (con el corte a 12-45 m, 17 de 120 casos; a 3-8 m, los 72, porque B pasa a no construible). El rechazo es seguro: el estado no cambia y el plano vuelve al jugador. Lo cierra la [115](historia-115-la-vista-previa-cuenta-los-caminos-en-cola.md) (CA-H115-8), cuya vista previa evalúa B con A ya aplicado. Con S ya partido, la huella publicada y la del estado coinciden también en terreno ondulado y con los encargos reales (`Preview_AnchoredToASplitRoadOnUnevenGround_IsWhatTheHandlerWorksOut`).
- [x] CA-H119-2: lo mismo con S partido dos veces antes de aplicar B, y con el ancla en cada una de las tres partes. — `Build_AnchoredToARoadSplitTwice_JoinsThePartWithThePoint` (llano; el límite de CA-H119-1 vale aquí)
- [x] CA-H119-3: la consulta y el manejador resuelven el ancla igual: sobre un estado con S ya partido dan la misma huella para B. — `Preview_AnchoredToARoadAlreadySplit_IsWhatTheHandlerWorksOut`, `Preview_AnchoredToASplitRoadOnUnevenGround_IsWhatTheHandlerWorksOut`
- [x] CA-H119-4: un ancla a un tramo cancelado o desmantelado sigue dando `ResultChanged` sin cambiar el hash. También la de un tramo partido cuya parte que contenía el punto se ha cancelado o desmantelado, aunque queden vivas otras partes: no se engancha a una que no contiene el punto. — `Build_AnchoredToARoadThatIsGone_IsRejectedAsChanged`, `Build_AnchoredToARoadWhosePartWithThePointIsGone_IsRejectedAsChanged`
- [x] CA-H119-5: si el corte de A cae a menos de la separación mínima del ancla de B, B sale distinto de lo que vio el jugador y se rechaza con `ResultChanged` (con la 115 lo ve antes de confirmar). — `Build_AnchoredCloserThanTheSpacingToTheNewCut_IsRejectedAsChanged`

## Notas de implementación
- Las partes de S son del mismo camino que S, y S se sigue pudiendo leer con estado `Split`: no hace falta guardar de qué tramo salió cada parte.
- La búsqueda de la parte vive en un solo sitio, que usan `AnchorsStand` y `SectionEnds`.

## Fuera de alcance
- Que la vista previa cuente A: [115](historia-115-la-vista-previa-cuenta-los-caminos-en-cola.md).

## Archivos (2 de producción)
- src/Simulation/Roads/BuildRoadHandler.cs
- src/Simulation/Roads/SectionEnds.cs

**Deudas**: TD-495 y TD-502 sobre `BuildRoadHandler.cs`, con destino propio; no se pagan aquí.

## Dependencias
- Ninguna. En serie con la [114](historia-114-cruzar-un-camino-con-la-obra-sin-terminar.md) (`BuildRoadHandler.cs`).
- Desbloquea: CA-H115-8.

## Qué cambia en el hash y el soak
El formato del guardado no cambia. Sin anclas a tramos partidos, el hash es el mismo; soak corto de 10 días por tanda.

## Evidencias
**Exigido**: test xUnit antes que la implementación, con la aserción que falla.
**Fallo inicial** (2026-12-25): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~AnchorOnASplitSectionTests" -m:1` → 9 fallan, 5 pasan. Pasan ya los rechazos de CA-H119-4 y CA-H119-5, que protegen de engancharse a otra parte.
```
Build_AnchoredToARoadThatAnotherPlanSplitsInTheSameStep_JoinsThePartWithThePoint (2 casos)
  Assert.All() Failure: 1 out of 2 items in the collection did not pass.
  [1]: Applied = False, Reason = ReasonCode { Id = -1 }   (ResultChanged)
Build_AnchoredToARoadSplitTwice_JoinsThePartWithThePoint (6 casos)
  Assert.All() Failure: 1 out of 3 items ... [2]: Applied = False, Reason = ReasonCode { Id = -1 }
Preview_AnchoredToARoadAlreadySplit_IsWhatTheHandlerWorksOut
  Assert.True() Failure: Expected: True, Actual: False   (la orden no se aplica)
```
**Verde final** (2026-12-25, sobre `5f8fb1ad` más un cambio de formato en un comentario):
- `dotnet build TheGrass.sln`: 0 avisos, 0 errores. `dotnet format --verify-no-changes`: sin cambios.
- Rápidas (`Category!=Slow`): Simulation 9650 superadas y 1 omitida; Presentation 2468 superadas.
- Lentas: `Roads` 8 superadas; `Content`, `Session` y `SimCli` 438 superadas.
- SimCli `--seed 1 --days 1` (Release): día 1 12:00 `85950f9b58720786`, sin cambio. El soak de 10 días queda para la tanda.
**Tras la revisión previa r821** (2026-12-25, `86717e7d`, solo tests y fichas): el test nuevo en terreno ondulado y con los encargos reales falla sin el arreglo (2 casos, `ResultChanged`) y pasa con él. Rápidas: Simulation 9652 superadas y 1 omitida; Presentation 2468. `dotnet format --verify-no-changes`: sin cambios.

## Revisión de código
2026-12-25, autorrevisión (filtro sin modelo: `comprobar-premisas.ps1` sin hallazgos). Sin defectos.
- La parte viva se busca en un solo sitio (`AnchoredRoad.Of`), que usan `AnchorsStand` y `SectionEnds`.
- Determinista: `SectionsNear` devuelve los tramos en orden de identificador.
- `RoundingMm` es un valor técnico, con su comentario.
- `comprobar-deuda.ps1`: EXACTA TD-495 y TD-502 sobre `BuildRoadHandler.cs`; el cambio no cumple sus disparadores. Las CARPETA tampoco obligan a nada aquí.
- Falta la revisión independiente previa a la integración.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (pendiente de la tanda)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
