# Historia 042: Demoler un muro hecho sin material no crea piedra

> **Épica**: terraformación (congelada: solo defectos con test) · **Estado**: Hecha (2026-12-26) · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: hallazgo H1 (medio) de `2026-12-19-terraformacion-revision-independiente.md` (r353); la revisión cita `ApplySegmentHandler.cs:165-191, 235-238` y el test `WallDemolitionTests.cs:273`, que da el comportamiento por bueno.
> **Especificación**: `mundo/terraformacion` (aprobada), muros y demolición; Pilar 3, F3 `A_demolido` («el recuperado») · **ADR**: ADR-0001 (aprobado)

## Criterios de aceptación
- [x] CA-H042-1: en modo de validación, un muro de piedra levantado sin reserva (sin piedra en ningún sitio) y demolido después NO deja piedra en los acopios: se recupera solo lo que el muro tomó (su reserva); sin reserva, nada.
- [x] CA-H042-2: un muro levantado con piedra reservada la devuelve entera al demolerlo (sin cambio respecto a hoy); conservación: piedra recuperada ≤ piedra tomada, repetir el ciclo no la aumenta.
- [x] CA-H042-3: el test `WallDemolitionTests.cs:273` se corrige para exigir el comportamiento nuevo; el hash del primer hito no cambia con muros no demolidos.
`[PREGUNTA: aplicada la recomendada: el modo de validación no crea material al demoler; si el usuario prefiere que el modo de validación sí lo cree, se anota junto a la [PREGUNTA] de la 019b y esta historia se descarta]`

## Archivos
Producción: 1 (`src/Simulation/World/Terraforming/ApplySegmentHandler.cs`); tests no cuentan (`WallDemolitionTests`). Recontar contra `main` antes de empezar.

Recontado contra `main`: 1 archivo de producción (`ApplySegmentHandler.cs`), como se esperaba.

## Evidencias
- **Fallo inicial** (commit `test(...)` bfc9e85f): `Run_ADemolitionOfAWallBuiltWithoutReservation_StockpilesNothing` falla en `Assert.Equal(0, game.Stockpiled(resource))`: Expected 0, Actual 7500000 (stone) y 1500000 (wood). El test antiguo `Run_ADemolitionWithTheLowSideFilled_TakesTheWallDownIntoAStockpile` (que fijaba esos valores) se sustituye por él.
- **Verde final** (commit `fix(...)` fecdecb5): rápidas `Category!=Slow` 8675 superadas, 0 errores; lenta `Category=Slow&FullyQualifiedName~World` 1/1; `dotnet format --verify-no-changes` limpio; `comprobar-premisas.ps1` sin hallazgos.
- Cambio: `TakeDown` ya no llama a `surplus.Recover`; solo libera la reserva del muro (`Free`, ahora `void`). Sin reserva no devuelve nada. Nuevo test de conservación `Run_RepeatedCyclesOfReservedWalls_NeverIncreaseTheStone`; `Run_AWallWithItsStoneReserved_FreesItAndStockpilesNoMore` (CA-H042-2) sigue en verde.
- Hash: el cambio solo afecta a la demolición de muros; sin demoliciones el camino no se ejecuta. SimCli/soak lo mide la principal.

## Revisión de código
Una pasada, sin hallazgos serios ni medios. `TakeDown` queda más corto y con una sola responsabilidad; se retiran `need` y `quantity`, que ya no tenían uso. `Free` pasa a `void` (nadie usaba su retorno). Sin números de diseño, sin Godot, determinista (no se añade iteración sin orden). Menor anotado: con una reserva parcial, el resto del muro tampoco entra en acopio, coherente con «solo lo que tomó». Veredicto: aprobado a falta de la revisión independiente.

Revisión independiente previa: R1 (menor, `StockpileSurplus.Recover` sin llamadores) **cerrado** borrando el método en un commit `refactor` aparte (sin llamadas en `src`, `tests` ni `tools`; no tenía tests; los comentarios restantes sobre devolver el material describen la reserva liberada, que sigue siendo cierto). Producción total de la historia: 2 archivos (`ApplySegmentHandler.cs`, `StockpileSurplus.cs`). Rápidas (8675 + 1870), lenta `World`, premisas y `dotnet format` en verde.

## Seguimiento
2026-12-25 (T19, decisión del usuario «El más cercano»): la 042 libera la reserva sin moverla, y la regla 9 y CA-94a llevan el material (piedra o madera) al acopio más cercano a la sección. Lo arregla la [051](historia-051-piedra-demolida-al-acopio-mas-cercano.md), que cambia «se libera donde está» de CA-H042-2.

## Dependencias
Depende de: 012b-2, 027 (hechas). Registro: `hallazgos-abiertos.md` (revisión r353).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (punto del día 1 12:00 y soak corto si el hash cambia)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
