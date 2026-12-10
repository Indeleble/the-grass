# Historia 014: Exportar e importar la cola: las órdenes siguen en cola tras cargar

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/cadena-guardado
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 8 y 12; caso 10
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-15d
**Requisitos**: TR-tiempo-014, TR-guardado-002
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D1; ADR-0003 D11
**Resumen del ADR**: todo sistema con estado exporta e importa lo suyo con `StateVersion`; la importación valida y rechaza lo corrupto.
**Versión del ADR**: ADR-0012 2026-12-02; ADR-0003 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ISavableState` con `StateVersion` y test exportar → importar; `ImportState` valida y rechaza.
- Prohibido: exportar o importar estado ajeno; cargar a medias.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-C014-1: GIVEN una cola con órdenes en cola (O1, O2), comandos de sistema pendientes y contadores WHEN se exporta e importa en un mundo nuevo THEN el hash del sistema coincide y hay 2 órdenes retirables.
- [ ] CA-C014-2 (CA-15d, con dobles): GIVEN la partida cargada y otra que no se guardó WHEN avanzan los mismos pasos THEN O1 y O2 se aplican en el paso k + 1 en ese orden y el estado y el hash de la cola coinciden.
- [ ] CA-C014-3 (parseo): `StateVersion` desconocida, secuencia pendiente mayor que el contador de su emisor o claves desordenadas → `InvalidDataException`, sin cambiar el mundo de destino.
- [ ] CA-C014-4 (TD-158, añadido 2026-12-07): GIVEN una partida guardada con comandos y contadores de un mod WHEN se carga con otro conjunto de mods THEN los emisores se reconocen por su ID de texto: un mod ausente da el error ya previsto y ningún comando pasa a otro mod por el cambio de índices.
- [ ] Determinismo: exportar dos veces el mismo estado da los mismos bytes.

## Notas de implementación
- `ISavableState` lo define `production/stories/guardado-y-carga/historia-002-contrato-isavablestate.md`; esta historia lo implementa, no lo redefine.
- El buzón sin sellar forma parte de lo guardado (las órdenes en cola).

## Fuera de alcance
- Archivo, bloques y compresión (guardado-y-carga). El contador «N órdenes en cola» en pantalla (Presentación).

## Archivos
- src/Simulation/Commands/CommandQueueState.cs
- src/Simulation/Commands/PlayerCommandInbox.cs
- tests/Simulation.Tests/Commands/CommandQueueSaveTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde, más /soak-test cuando exista SimCli.
**Fallo inicial** (lo rellena /dev-story): 2026-12-10, con `ExportState`, `CaptureForSave`, `ImportState` y `RebuildDerived` como esqueleto,
`dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~CommandQueueSaveTests"`
→ `Con error: 25, Superado: 0, Total: 25`: `System.NotImplementedException` en `CommandQueueState.ExportState`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/comandos/historia-013-codecs-y-hash-de-la-cola.md; production/stories/guardado-y-carga/historia-002-contrato-isavablestate.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
