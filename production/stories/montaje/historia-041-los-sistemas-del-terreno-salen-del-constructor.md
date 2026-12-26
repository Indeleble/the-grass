# Historia 041: Los sistemas del terreno salen del constructor de la raíz

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: En curso (sesión r838)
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
- [x] El constructor de `GameSession` baja de 88 a 65 líneas y el archivo de 320 a 300.
- [x] Los sustratos del mapa en orden de carga se resuelven en un solo sitio (`SessionTerraforming.SubstratesOf`); estaban repetidos en caminos y se iban a repetir en vegetación.
- [x] Sin cambio de comportamiento: los tests de `Session` no se tocan y el hash es el de la 029.

## Fuera de alcance
- Lo que queda de TD-521: el constructor de `SessionTerraforming` (47 líneas de cableado) y `AbsentPorts.cs` (325 líneas). Los recogen las historias que cambian esos archivos: la 037 (puertos) y la 019c-1a.

## Archivos
- src/Simulation/Session/SessionWorldSystems.cs (nuevo)
- src/Simulation/Session/GameSession.cs
- src/Simulation/Session/SessionTerraforming.cs
- src/Simulation/Session/SessionRoads.cs
- src/Simulation/Session/SessionVegetation.cs

