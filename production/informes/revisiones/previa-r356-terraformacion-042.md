# Revisión previa: sesion/r356-terraformacion-042

> **Fecha**: 2026-12-19 · **Revisor**: sesión r359-previa-r356 (Opus, solo lectura) · **Diff**: `main...sesion/r356-terraformacion-042` (3 commits: bfc9e85f test, fecdecb5 fix, f6072b21 docs)
> **Historia**: `production/stories/terraformacion/historia-042-demolicion-de-muro-sin-material.md` · **Origen**: H1 de `2026-12-19-terraformacion-revision-independiente.md`

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Ruta src/Simulation/World/Terraforming/ApplySegmentHandler.cs` (sobre el worktree de r356): sin hallazgos.
- Batería: último registro `production/informes/baterias/2026-12-19-bateria-b.md` (main cc04f63f, PASS). La rama aporta su propia batería rápida (8675 superadas) y la lenta de `World`; no he compilado ni pasado tests (otra sesión compila).

## Lo comprobado
- **`TakeDown` ya no crea material** (`ApplySegmentHandler.cs:165-171`): sin `surplus.Recover`; solo `Free` y `Walls.Remove`. Sin reserva no devuelve nada. Cumple CA-H042-1.
- **`Free` a `void`** (`:174-184`): único llamador `TakeDown:169`; el valor devuelto ya no se usaba. `need`/`quantity` retirados; `parameters` y `surplus` siguen en uso (`:69, :75, :190-193`).
- **Reserva parcial: no existe para muros.** `EarthReservations.ReserveWall` (`EarthReservations.cs:96-111`) reserva todo o nada (`null` si `drawn < need.Quantity`). Así que «el resto del muro tampoco entra en acopio» no pierde nada: sin reserva el muro no tomó nada. Si la reserva se partió entre acopios o vino de lo comprometido de un corte, `CommittedEarth.Return` (`CommittedEarth.cs:132-163`) deshace cada fuente: las libres con `Unreserve`, las comprometidas vuelven al registro del corte y `ReleaseIfUnwanted` las libera después. Igual que antes del cambio.
- **Muro con reserva (cruce con H3):** mientras está en pie, la piedra sigue apartada en el almacén (`SetAsideRelocation.cs:34-40`). Al demolerlo, la reserva se libera y la piedra queda libre donde estaba, como antes. Con el código anterior, `quantity = need - liberado = 0`, así que `Recover` no metía nada. CA-H042-2 sin cambio de comportamiento (`WallDemolitionTests.cs:405-415` sigue exigiendo 12,5 → 20 m³ libres).
- **Conservación:** piedra recuperada = piedra reservada ≤ piedra tomada, en todos los caminos de hoy (con reserva o sin ella).
- **Tests y mutación:**
  - `Run_ADemolitionOfAWallBuiltWithoutReservation_StockpilesNothing` (`WallDemolitionTests.cs:269-286`) ahora exige 0 en piedra y en madera. Con el código anterior, `Free` devolvía 0 y `Recover` metía `need.Quantity`: 7 500 000 y 1 500 000. El fallo inicial anotado es correcto y falla en la aserción.
  - El test nuevo `Run_RepeatedCyclesOfReservedWalls_NeverIncreaseTheStone` (`:288-304`) también pasaría con el código anterior, porque con reserva completa `quantity` era 0. Es una guarda de regresión para CA-H042-2 («sin cambio respecto a hoy»), no la prueba de H1. Está bien así; la ficha no dice lo contrario.
- **Hash:** el camino cambiado solo corre con un tramo `Demolition` (`:54-57`), que solo nace de `terraforming.demolish_wall` (origen `Player`). El primer hito no demuele, así que el hash no cambia por construcción. Lo confirma el soak de la principal.
- **Ficha:** 1 archivo de producción (recontado: correcto). `## Evidencias` con Fallo inicial (`Actual 7500000`) y Verde final. `## Revisión de código` escrita. Estado `Implementada`. El historial muestra el test antes que el arreglo.

## Hallazgos

### R1 (menor) · `StockpileSurplus.Recover` queda sin llamadores
- `StockpileSurplus.cs:119-133`: el arreglo quita su único uso (`ApplySegmentHandler.cs`, antes `:170`). Ya no lo llama nada en `src/` ni en `tests/` (`git grep "Recover("` en la rama). Es público, así que el analizador no avisa. `Spread` sigue en uso desde `Deposit` (`:106`).
- Escenario: código muerto que dice «Leaves in the stockpiles the material of what is taken down» y lleva a creer que la demolición aún llena acopios. Quien lo lea o lo reutilice repite el defecto H1.
- Arreglo: borrarlo en un commit `refactor(...)` aparte, en la rama (2.º archivo de producción, dentro del límite). O, si la principal prefiere guardarlo para cuando las obras consuman las reservas (ver la nota de H3), descartarlo aquí con ese motivo y dejarle un comentario que lo diga.

## Nota para la principal (no es hallazgo de esta rama)
- **Cruce H3:** cuando `construccion/obras` consuma la reserva del muro al entregar (`resources.leave`), `TakeDown` no devolverá nada (`ReservationOf` vacío) y la piedra del muro se perderá al demolerlo. Hay que añadir al criterio previsto para H3 en `hallazgos-abiertos.md`: «demoler un muro cuya reserva ya se consumió devuelve a acopio lo consumido».

Hallazgos: 0 serios, 0 medios, 1 menor (R1).

## Repaso (2026-12-19, sesión r361-repaso-r356, solo lectura)
- Commits repasados: `0cc42362` (refactor, borra `StockpileSurplus.Recover`, solo 17 líneas quitadas) y `ab31963e` (ficha). Sin compilar ni pasar tests (otra sesión compila); la ficha anota rápidas, lenta `World`, premisas y formato en verde.
- **R1 cerrado.** `git grep` en la rama sobre `src`, `tests`, `tools` y `docs`: ninguna referencia a `Recover` (ni `nameof`, ni cadena para reflexión, ni `cref`); solo coinciden `Recovering…`/`Recovers…` de otros tests y DLL binarias de Terrain3D.
- Sin código huérfano: `Spread`, `TargetFor`, `MakeAutomatic`, `IsFree` y `placement.CentreOf` siguen en uso desde `Deposit` (`StockpileSurplus.cs:101-106`); `materials`, `stockpiles` y `placement` también.
- Comentarios ciertos: `WorkOrders.cs:214` y `SetAsideRelocation.cs:34` dicen que el muro terminado «devuelve su material» al demolerlo; tras la 042 `TakeDown` libera su reserva (`ApplySegmentHandler.cs:165-174`), que es lo que describen.
- Ficha: 2 archivos de producción, bien contados; el párrafo nuevo coincide con el diff. Sin defectos nuevos.
- Nota para la principal (fuera de la rama): `historia-032-2-ejecutar-la-bajada.md:26` (Lista) aún dice «`StockpileSurplus.Recover` desde la celda de la sección»; además la regla 9 de la especificación (`especificacion.md:167`), CA-94a y CA-106 dicen que la piedra recuperada «va al acopio más cercano», mientras que tras la 042 se queda libre donde estaba reservada. Conviene reescribir la nota de la 032-2 y decidir la redacción con el cruce H3.

Veredicto: APROBADA
Hallazgos abiertos: 0
