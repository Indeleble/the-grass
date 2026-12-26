# Historia 041: Los sistemas del terreno salen del constructor de la raíz

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r838-veg-029
> **Última actualización**: 2026-12-26

## Contexto
**Origen**: TD-521. Su disparador («el próximo sistema que se monte») se cumplió con [vegetación 029](../vegetacion/historia-029-hierba-en-la-partida.md), que monta la hierba; no cabía en sus 5 archivos y va como historia de arreglo en la misma rama (`sesiones.md`, «Antes de integrar, todo lo solucionable», punto 3).
**Especificación**: transversal; `partida/guardado` · **ADR**: [ADR-0029](../../../docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md) D3 (estado: aprobado)
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] `SessionWorldSystems` monta agua, terraformación, caminos y vegetación, y da sus procesos y estados; `GameSession` solo la llama. (`ProcessOrderGoldenTests`, `GameSessionTests.Build_RegistersTheStatesByTheirWrappersAndSavesAtStepZero`)
- [x] El constructor de `GameSession` baja de 87 a 66 líneas y el archivo de 320 a 300.
- [x] Los sustratos del mapa en orden de carga se resuelven en un solo sitio (`SessionTerraforming.SubstratesOf`); estaban repetidos en caminos y se iban a repetir en vegetación.
- [x] Sin cambio de comportamiento: los tests de `Session` no se tocan y el hash es el de la 029.

## Fuera de alcance
- Lo que quedaba de TD-521 (el constructor de `SessionTerraforming` y `AbsentPorts.cs`) va en [montaje 042](historia-042-neutros-de-colonos-y-constructor-de-terraformacion.md), en la misma rama.
- El constructor de `GameSession` queda en 66 líneas: excepción justificada, porque es la secuencia numerada de ADR-0029 D3 y partirla escondería el orden de montaje.

## Archivos
- src/Simulation/Session/SessionWorldSystems.cs (nuevo)
- src/Simulation/Session/GameSession.cs
- src/Simulation/Session/SessionTerraforming.cs
- src/Simulation/Session/SessionRoads.cs
- src/Simulation/Session/SessionVegetation.cs

## Evidencias
**Tipo**: Lógica (refactor sin cambio de comportamiento).
**Fallo inicial**: N/A: no hay comportamiento nuevo que probar. Los tests que lo cubren ya existían o son de la vegetación 029 y no se han tocado; `ProcessOrderGoldenTests` y `Build_RegistersTheStatesByTheirWrappers…` fallaban antes de montar la hierba (`Assert.Equal() Failure`, ver la 029).
**Verde final** (2026-12-26): batería rápida: Presentation 2492 y Simulation 9878 pasan, 1 omitido, 0 fallan; las lentas de `Session` pasan. SimCli, semilla 1, día 1: 12:00 `1622e6deff71784a` y 24:00 `1ba03d3a9faf04ae`, iguales antes y después del refactor.

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED (autorrevisión; falta la independiente antes de integrar) · Archivos: los cinco de «Archivos»
1. Los estados de terraformación siguen entrando por `SessionStates.Hashed`: ese archivo está reclamado por r748 y no se ha tocado. El comentario de `SessionWorldSystems.States` lo dice.

## Dependencias
- Depende de: vegetación 029 (misma rama).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia el hash; va en el soak de la 029.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio
