# Historia 021: La cabecera dice si la partida tiene río y qué sistemas le faltan

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Arreglo de**: M2 de la revisión r396 (era el criterio CA-GUA015-R1 de la 015, primera parte)
> **Estado**: En curso (la 018 queda implementada en esta rama)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1401-guardado-018
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada)
**ADR**: ADR-0012 (aprobado), D3 y D10; ADR-0029 (aprobado), D7 · **Ensamblado**: Simulation · **APIs de Godot**: ninguna
**Comprobado en el código (2027-01-02)**: `NewGameRequest.River` solo llega al solver (`SessionCreation.PortsOf`); la partida montada no sabe si tiene río. Una partida sin río volvería a tenerlo al cargar.
**Por qué ahora**: cambia el formato del archivo. Hecha después, dejaría sin abrir los guardados que el jugador ya tuviera.
`[PREGUNTA: aplicada la recomendada: campo de cabecera y no sección de estado, porque así no cambia el hash ni la línea base]`

## Criterios de aceptación
- [ ] CA-H021g-1: `SaveHeader` lleva si el río trae agua y la lista de sistemas ausentes en orden ordinal; ida y vuelta exacta.
- [ ] CA-H021g-2: `SaveHeaderCodec.FormatVersion` sube a 2; una cabecera íntegra de la versión 1 da `OlderVersionUnsupported`, no `Damaged`.
- [ ] CA-H021g-3: `GameSession` dice si su río trae agua, igual que la petición con la que se creó, con y sin río.
- [ ] CA-H021g-4: el hash del día 1 12:00 no cambia.

## Archivos
Contados sobre el código (2027-01-02), 4 de producción (`src/Simulation/`):
- Saving/SaveHeader.cs
- Saving/SaveHeaderCodec.cs
- Session/SessionCreation.cs (pasa el dato a la petición de montaje)
- Session/GameSession.cs (`SessionRequest` y la propiedad)

Tests: `Guardado/SaveHeaderTests.cs`, `Guardado/FormatVersionTests.cs` y `Session/SessionCreationTests.cs`.

## Fuera de alcance
Aplicarlo al cargar: 023.

## Dependencias
- Depende de: 018.
- Desbloquea: 022 y 023.

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa los criterios de arriba y manda donde difiera.
- CA-1: ida y vuelta exacta con río y sin él, con la lista vacía y con varios; la misma lista desordenada da los mismos bytes.
- Tests: CA-1 `SaveHeaderTests`, CA-2 `FormatVersionTests`, CA-3 `SessionCreationTests`. `ReadHeader_TellsAnIntactSaveOfAnotherVersionFromADamagedOne` usa el 2 como versión más nueva: pasa a `FormatVersion + 1`. Necesitan los campos nuevos `SaveHeaderTests`, `SaveFileLayoutTests`, `ModSetCheckTests` y `SessionContinuityTests.SaveFile`.

## Evidencias
**Fallo inicial** — `dotnet test tests/Simulation.Tests -m:1` filtrado a `SaveHeaderTests`, `FormatVersionTests` y `TheGame_SaysWhether` (5 fallan, 44 pasan):
- `ASaveOfVersionOne_IsAnOlderOneAndNotADamagedOne`: `Expected: OlderVersionUnsupported, Actual: Damaged`.
- `ReadHeader_GivesBackTheRiverAndTheAbsentSystemsInOrdinalOrder` (2 casos) y `ReadHeader_GivesBackAnEmptyListOfAbsentSystems`: `Expected: ["Work", "alerts", "climate"], Actual: []` y `Expected: True, Actual: False`.
- `TheGame_SaysWhetherItsRiverBringsWater(river: True)`: `Expected: True, Actual: False`.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Basta el punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
