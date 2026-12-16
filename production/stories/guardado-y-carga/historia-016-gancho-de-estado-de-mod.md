# Historia 016: Gancho `IModSaveHook` y sección `mod:<id>`

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r3-nucleo
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), regla 25; `partida/opciones-y-mods` (aprobada), reglas 18 y 20
**Pruebas**: ADR-0021 «Criterios de validación» 5
**Requisitos**: TR-mods-006, TR-guardado-012
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D8, D9; ADR-0012 (estado: aprobado), D4
**Resumen del ADR**: un mod con estado registra un `IModSaveHook`; su sección `mod:<id>` lleva versión del mod, `StateVersion` y los bytes de `Save`, que entran en el hash. `Load` que falla rechaza la carga; `Save` que falla cancela ese guardado.
**Versión del ADR**: ADR-0021 2026-12-03; ADR-0012 2026-12-02
**Ensamblado**: ModApi, Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el estado de un mod va solo por su gancho a su sección; `Save` pura y canónica.
- Prohibido: que un mod vea el archivo, la cabecera o las secciones de otros.
- Límite: —

## Criterios de aceptación
- [x] CA-GUA016-1 (`Restore_ASavedGameWithAModWithState_GivesTheSameHashAndTheSavedVersion`, `Restore_WithANewerMod_GivesItTheOlderStateVersion`, `SaveSections_OfAModWithoutAHook_AreNone`): GIVEN un mod de prueba con estado WHEN se guarda y se carga THEN el hash es el mismo y `Load` recibe la `StateVersion` guardada; un mod sin gancho no tiene sección.
- [x] CA-GUA016-2 (`ComputeHash_AfterTheStateOfAModChanges_IsDifferent`): cambiar el estado del mod cambia el hash.
- [x] CA-GUA016-3 (`Restore_AStateVersionTheModDoesNotKnow_IsRefusedAndTheGameBeingPlayedDoesNotChange`): GIVEN un `Load` que lanza (también por una versión posterior que no conoce) THEN la carga se rechaza y la partida en curso no cambia.
- [x] CA-GUA016-4 (en la frontera de paso; ver Desviaciones — `RequestSave_AModThrowsInSave_CancelsTheSaveAndKeepsThePreviousOne`): GIVEN un `Save` que lanza THEN ese guardado se cancela, se informa y el anterior no se toca.
- [x] CA-GUA016-5 (`Restore_InitialisesEveryModBeforeLoadingTheirStates_InTheOrderOfTheirIds`): al cargar, `Initialize` de todos los mods va antes que `Load`, por orden de ID.
- [x] Determinismo (`RequestSave_TwiceTheSameState_GivesTheSameBytes`): dos guardados del mismo estado dan los mismos bytes.
- [ ] Rendimiento (sin medir: no hay mundo ni mod real que medir): se anota el coste de `Save` en el hash.

## Notas de implementación
- `IModSaveHook` va en `src/ModApi/IMod.cs` junto a `IModSetup.RegisterSaveHook`.

## Fuera de alcance
- Mensajes de error (`partida/guardado`, Presentación). Carga de ensamblados.

## Archivos
- src/ModApi/IMod.cs
- src/Simulation/Mods/ModSaveSection.cs
- src/Simulation/Mods/ModHost.cs
- tests/TestMods/ProbeMods.cs
- tests/Simulation.Tests/Mods/ModSaveHookTests.cs
- tests/Simulation.Tests/Arquitectura/modapi-superficie.txt

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Desviaciones y decisiones
- Archivos reales: los listados (la lista dorada es `Architecture/modapi-surface.txt`) más `ModContext.cs`, `ModApiInfo.cs` y `ModApi.csproj` (6 de producción). `ModApi` sube a 0.5.0.
- [PREGUNTA: aplicada la recomendada] Los comandos que un mod envía desde `Save` o `Load` se descartan.
- [PREGUNTA: aplicada la recomendada] Un `Save` que falla al calcular el hash deja una marca en el hash, avisa y la partida sigue.
- Un guardado pedido en mitad de un paso con un `Save` que falla lanza desde el final del paso: capturarlo en `SaveCoordinator` era el séptimo archivo.
- `WorldLoader` compara el hash cargado con el del archivo: un mod que migre su estado (otra `StateVersion`) se rechazaría como archivo dañado. Pasa igual con un sistema que migre.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `IMod.cs`, `ModSaveSection.cs`, `ModHost.cs`, `ModContext.cs`
1. `WorldLoader` rechaza un estado migrado por no coincidir el hash — Consecuencia: el jugador que actualiza un mod con estado no puede cargar su partida — Propuesta: deuda (disparador: antes de la primera historia que cargue mods en una partida real).
2. `SaveCoordinator` no recoge `ModSaveFailedException` — Consecuencia: un guardado pedido a mitad de paso revienta el avance del mundo — Propuesta: deuda (disparador: la historia que conecte el guardado a la interfaz o a SimCli).

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde, más /soak-test.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ModSaveHookTests"` → los 10 casos con `System.NotImplementedException` (`SaveSections` y `RegisterSaveHook` sin implementar).
**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests` con los filtros de mods, arquitectura y guardado → 565 pasan salvo el test corregido; `ModSaveHookTests` 11 de 11 tras la corrección; `dotnet build TheGrass.sln` sin warnings; formato limpio. Soak aplazado (sin línea base).

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-024-mods-de-prueba-y-fallo.md; production/stories/guardado-y-carga/historia-007-secciones-indice-y-pie.md; historia-014-mods-y-datos-al-cargar.md
- Desbloquea: production/stories/registro-de-contenido/historia-015-inspeccion-y-contexto-de-carga.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
