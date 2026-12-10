# Historia 002: Contrato `ISavableState` y arnés de ida y vuelta

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Implementada
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-guardado
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), regla 9
**Pruebas**: criterios de ADR-0012 (validación 2 y 3)
**Requisitos**: TR-guardado-002
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D1, D10
**Resumen del ADR**: cada sistema exporta, importa y reconstruye solo su estado, con `StateVersion`; lo exportado más la cabecera reconstruye lo que entra en el hash.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ISavableState` con `StateVersion` y test exportar → importar en la primera historia de cada sistema; `ImportState` valida, `RebuildDerived` reconstruye; `CaptureForSave` solo copia.
- Prohibido: exportar o importar estado ajeno; guardar índices, cachés o enteros de carga.
- Límite: —

## Criterios de aceptación
- [x] CA-GUA002-1: GIVEN un sistema falso con estado y un índice derivado WHEN se exporta, importa en uno nuevo y reconstruye THEN los dos dan el mismo hash y el índice reconstruido es igual al incremental.
- [x] CA-GUA002-2: GIVEN la copia de `CaptureForSave` y un cambio posterior del sistema vivo THEN `WriteState` y `ExportState` de la copia dan los bytes del momento de la copia.
- [x] CA-GUA002-3: GIVEN una `StateVersion` guardada mayor que la del sistema THEN `ImportState` rechaza con `InvalidDataException` que nombra el sistema; una anterior soportada se convierte en memoria.
- [x] CA-GUA002-4: una versión menor que 1 es inválida y lanza lo mismo (confirmado por el usuario, 2026-12-05: versiones desde 1 y tipo de excepción).
- [x] Determinismo: dos exportaciones del mismo estado dan los mismos bytes.
- [x] Rendimiento: sin impacto por paso.

## Notas de implementación
- Interfaces de ADR-0012: `ISavableState`, `ISaveSnapshot`, `ILoadContext` (su resolución de IDs es la historia 003).
- (confirmado por el usuario, 2026-12-05: la interfaz completa, con `CaptureForSave`, desde la primera historia; el guardado en segundo plano que la aprovecha es del vertical slice)

## Fuera de alcance
- Historia 003: IDs de contenido. Historia 004: coordinador.

## Archivos
- src/Simulation/Saving/ISavableState.cs
- src/Simulation/Saving/ISaveSnapshot.cs
- src/Simulation/Saving/ILoadContext.cs
- tests/Simulation.Tests/Guardado/SavableStateRoundTrip.cs
- tests/Simulation.Tests/Guardado/SavableStateContractTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Guardado/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): 2026-12-10, con las interfaces como esqueleto (`ExportState` vacío, comprobación de versión sin hacer nada), `dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~Guardado.SavableStateContractTests"` → `Con error: 10, Superado: 12, Total: 22`: «Assert.Throws() Failure: No exception was thrown · Expected: InvalidDataException» en los rechazos de versión, y «Assert.Equal() Failure: Collections differ · Actual: []» en la ida y vuelta y en la copia. Los 12 que pasaban ejercitan el sistema falso o fallan «por lo que sea» (sistemas rotos). Segundo rojo, del arnés: `Check_OfABrokenSystem_Fails(ImportReadsAnyVersion)` → `Con error: 1, Superado: 22`.
**Verde final** (lo rellena /dev-story): 2026-12-10, `dotnet test TheGrass.sln` → 4.374 de Simulation y 605 de Presentation, 0 fallos; build sin avisos; `dotnet format --verify-no-changes` limpio.
**Criterios → tests** (`Guardado/SavableStateContractTests`): GUA002-1 `RoundTrip_GivesTheSameHash`, `RebuildDerived_GivesTheIndexKeptIncrementally`, `ImportState_ReplacesWhatTheTargetHeld` · GUA002-2 `Snapshot_AfterTheLiveSystemChanges_*` · GUA002-3 y 4 `ImportState_OfAVersionItCannotRead_*`, `ImportState_OfAnOlderSupportedVersion_*`, `ThrowIfUnreadable_*` · Determinismo `ExportState_Twice_*` (y `ExportState_ByDefault_*`) · El arnés detecta sistemas mal hechos: `Check_OfABrokenSystem_Fails` · Rendimiento: nada del contrato se ejecuta por paso.

**Cómo usa el arnés un sistema** (necesidades 015, entidades 009, comandos 014…): `SavableStateRoundTrip.Check(original, nuevo, cambio)` comprueba exportaciones iguales, copia independiente, rechazo de una versión posterior y de la 0, mismos bytes del hash y de la exportación tras importar y reconstruir, y que se lee exactamente lo exportado. Los índices derivados los compara el test de cada sistema. Si el estado refiere contenido, pasa su `ILoadContext`.

## Desviaciones
- `/soak-test` aplazado: no existe SimCli (decisión del usuario).
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-08b (la vigente).
- Dependencia guardado 001 en estado `Implementada`, no `Hecha` (cadena autorizada por el usuario, 2026-12-10). Misma rama: `sesion/cadena-guardado`.
- `ILoadContext` sin `Header`: `SaveHeader` es de la historia 006, que lo añade (ver «Decisiones propias»).
- Implementada y revisada por la misma sesión, sin subagentes (petición del usuario).

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada — ADR-0012 usa `ISnapshotArena` sin definirla: se declara en `ISaveSnapshot.cs` con una sola operación, `ReadOnlyMemory<T> Copy<T>(ReadOnlySpan<T>)` para tipos sin referencias. La arena real la crea la historia 004, que debe sumar su archivo a la lista]`.
- `[PREGUNTA: aplicada la recomendada — `ILoadContext.Header` no se declara hasta que exista `SaveHeader` (historia 006), en vez de crear un tipo vacío]`.
- `[PREGUNTA: aplicada la recomendada — `ExportState` es un método por defecto de la interfaz (de la viva y de la copia) que llama a `WriteState`, como dice ADR-0012 D1; quien lo sustituya debe hacerlo en las dos, y el arnés lo comprueba]`.
- `[PREGUNTA: aplicada la recomendada — la comprobación de versión es común: `system.ThrowIfUnreadable(savedStateVersion, oldestReadable)`; cada sistema declara la más antigua que lee]`.

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: `Saving/ISavableState.cs`, `Saving/ISaveSnapshot.cs`, `Saving/ILoadContext.cs`, tests de `Guardado`
Comprobaciones OK; ADR-0012 D1 conforme (desviación menor: `ILoadContext` sin `Header`); simulación sin Godot y determinista; TDD en orden. Aplicado durante la revisión: una sola arena en los tests y el arnés exige el rechazo de versiones. Sin cambios obligatorios.
1. `IHashableState` ya implementados (cola de comandos, colonos, embarazos, privación, servicio) no son todavía `ISavableState` — Consecuencia: la partida no se puede guardar hasta que lo sean — Propuesta: lo hacen sus historias (comandos 014, necesidades 015, ciclo de vida 024); comprobar que `DeprivationDeath` y `ServiceDecision` quedan cubiertos.
2. El arnés no comprueba que un `ImportState` rechazado deje intacto el destino — Consecuencia: ninguna, la carga construye un mundo nuevo (D13) — Propuesta: descartar.

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-001-lector-canonico.md; épica bucle-y-hash (`IHashableState`)
- Condición previa (permiso del usuario, no concedido todavía): crear `src/Simulation/Saving/` (confirmado por el usuario, 2026-12-05: namespace TheGrass.Simulation.Saving).
- Desbloquea: historias 003 y 004; el guardado de cada sistema

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (aplazado: no existe SimCli)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (no cambia nada visible)
- [x] /revisar-codigo aprobado. (autorrevisión, con sugerencias)
