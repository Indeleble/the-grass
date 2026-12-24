# Historia 088b2: Quién manda en el panel: el estado que se muestra y a quién van sus botones

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-24)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r732-terreno-088b2
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r723, previa r724: el panel se limpia al perder el turno)

## Contexto
**Origen**: revisión previa de r680 (hallazgo 1). El panel es uno solo para las dos herramientas (`ToolPanel`), pero `RoadToolSession` (`src/Game/Tools/RoadToolSession.cs:20-26`) cablea Deshacer, Rehacer, Descartar y Confirmar del panel siempre a `RoadToolFeed`, y `Frame` (`:30-46`) le escribe el estado también con la herramienta de caminos cerrada. Los botones **no** confirman caminos con la de terreno abierta: `RoadToolFeed` ya los ignora con su herramienta cerrada (`RoadToolFeed.cs:113-145`). El defecto que queda es el estado: al cerrarse caminos, o al cambiar su cola de órdenes, su sesión escribe un estado vacío que puede pisar el de terreno. La decisión no se puede probar en `Game` (usa Godot y no hay `Game.Tests`), así que se saca a `Presentation`.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2, 4 y 5 (panel de la herramienta activa).
**Pruebas**: CA-03d (el panel y los botones, la parte de la herramienta activa).
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0011 (aprobado), `Presentation` sin Godot; ADR-0016 (aprobado), D6.
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] `ActivePanelSource` (clase pura y sin estado): dada la herramienta activa (`ToolKind?`) y las fuentes de cada herramienta (resumen, calculando, hay plano, deshacer, rehacer, cola, resultado), devuelve el estado de la activa y a quién van los botones (`Roads`, `Terrain` o nadie). El estado es un tipo propio de `Presentation` (`ToolPanelState` vive en `Game`, `ToolPanel.cs:16-27`): la sesión lo convierte. Test antes que la implementación (aserción que falla: con `ToolKind.Terrain` activa y un cambio en la cola de caminos, el estado devuelto es el de terreno y los botones van a `Terrain`).
- [x] Con ninguna herramienta de plano abierta, el estado es el vacío y los botones no van a nadie (no confirman ni descartan caminos). (`With_no_tool_open_…`)
- [x] Al pasar de una herramienta a otra el estado cambia en el mismo fotograma y no queda el de la anterior. (`Changing_tool_leaves_nothing_…`; en el juego, la 088c)
- [ ] Cableado (sin test: lo verifica la captura de la 088c): `RoadToolSession` solo escribe el panel si `ActivePanelSource` le da el turno (también cuando solo cambia la cola de caminos) y, **al perderlo, escribe una vez** el estado que da la clase (vacío mientras no haya fuente de terreno), para que no queden a la vista los problemas, el coste ni «Descartar» de caminos; `TerrainToolSession`, que nace en la 088c, hace lo mismo allí.

## Archivos
Producción: 2 (≤ 5).
- src/Presentation/Tools/ActivePanelSource.cs (nuevo)
- src/Game/Tools/RoadToolSession.cs (usa la clase; deja de escribir el panel si no es la herramienta activa)
Tests: `tests/Presentation.Tests/Tools/ActivePanelSourceTests.cs` (nuevo).

## Fuera de alcance
- La sesión del terreno y su dibujo (088c).

## Deuda
- `comprobar-deuda.ps1`: con los 2 archivos, solo CARPETA TD-519 en `src/Game/Tools/`: su disparador no se cumple aquí.

## Qué cambia en el hash, la huella y el soak
Nada. Sin soak.

## Dependencias
- Depende de: nada para compilar ni para sus tests (las fuentes son parámetros; `ToolKind`, `PlanSummary` y `ConfirmationOutcome` ya existen). No comparte archivos con la 088b.
- Desbloquea: 088c.
- En serie con: cualquier historia que toque `RoadToolSession.cs`.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (2026-12-23): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ActivePanelSourceTests"`, con la firma sin comportamiento (`Of` devuelve un turno sin estado): 5 fallan por `Assert.Equal() Failure: Values differ`. Ejemplo, `With_terrain_active_a_change_in_the_roads_queue_shows_nothing_of_the_roads`:
```
Expected: PanelPlanState { Summary = , IsCalculating = True, HasPlan = True, CanUndo = False, CanRedo = True, Queued = 1, Outcome =  }
Actual:   null
```
**Verde final** (2026-12-23): `dotnet build -m:1` 0 avisos · `dotnet format --verify-no-changes` sin cambios · `ActivePanelSourceTests` 5/5 · `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 2372/2372, Simulation 9286 pasan y 1 omitido, 0 fallan. Sin lentas: no cambian `Simulation` ni `data/`.
**Deuda**: `comprobar-deuda.ps1 -Rama`: solo CARPETA TD-519; su disparador no se cumple (no se toca la marca de la órbita).

## Revisión de código
Fecha: 2026-12-23 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `ActivePanelSource.cs`, `RoadToolSession.cs`
Filtro sin modelo: `comprobar-premisas.ps1` sin hallazgos y batería rápida en verde. Autorrevisión.
1. Con dos sesiones sobre un panel, la que pierde el turno escribe el estado vacío (`RoadToolSession.cs`, `WritePanel`) — Consecuencia: si en la 088c la sesión del terreno corre en el fotograma antes que la de caminos, al pasar de terreno a caminos o al revés el vacío de la que pierde puede pisar el estado de la que gana, hasta su siguiente cambio — Propuesta: la 088c escribe primero la que pierde (o una sola llamada a `ActivePanelSource.Of` con las dos fuentes) y lo mira en su captura.
2. Los botones del panel siguen cableados solo a `RoadToolFeed`, que los ignora con su herramienta cerrada — Consecuencia: ninguna hoy; con terreno abierto no hacen nada hasta que la 088c los cablee — Propuesta: 088c.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es de la 088c)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-24 (cierre en lote) · **Evidencias**: 2026-12-24-bateria.md (commit 61e283c5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: usuario, 2026-12-24: cierra las de logica y datos con las decisiones de las sesiones tal como estan; acepta cerrar con hallazgos abiertos de la epica que no afectan a estas historias
