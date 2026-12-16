# Historia 027: La carga compara los mods y los lados del mapa con la cabecera

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: main (sesión admin sin ventana)
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Requisitos**: TR-guardado-002
**ADR**: ADR-0012 (aprobado), D3, D12, D13; ADR-0029 (aprobado), D2
**Resumen del ADR**: mod ausente, de otro mayor o con error bloquea; misma mayor con otra versión avisa y deja entrar; los mods que la partida no usó se desactivan; orden y conjunto son los del guardado. Un lado de trozo distinto se rechaza.
**Ensamblado**: Simulation
**Resuelve**: I-1, M-1, M-2 y parte de M-3 de la [revisión de la carga](../../informes/revisiones/codigo-carga-2026-12-12.md); TD-438.

## Criterios de aceptación
- [x] CA-MON027-1: GIVEN un mod de la cabecera que la petición no trae, o con otro mayor, THEN la carga da `ModsDiffer`, sin partida, sin construir el mundo ni iniciar mods. → `Load_WithAModMissingOrOfAnotherMajor_IsRefusedBeforeMounting`
- [x] CA-MON027-2: GIVEN la misma mayor con otra versión THEN se pregunta a `ILoadDecisions`: con sí, carga; con no, o sin decisor, `ModsDiffer`. → `Load_WithAnotherVersionOfAMod_*`
- [x] CA-MON027-3: GIVEN un mod en la petición que la partida no usó y el jugador acepta THEN no se monta ni se inicia, y la partida carga. → `Load_WithAModTheSaveDidNotUse_LeavesItOut`
- [x] CA-MON027-4: GIVEN una cabecera con otro lado del mapa o de trozo que el terreno recibido THEN `Damaged` con ese motivo. → `Load_OfASaveOfAnotherMapOrChunkSide_IsRefusedWithThatReason`

## Notas de implementación
- `ModSetCheck.Compare` ya aplica la regla 20. La huella no se compara: `LoadedMod` no la lleva hasta el cargador de mods (ADR-0021 D9).
- M-1 y M-2: solo documentación de `SessionLoad.Load` (instancias de mod nuevas en cada carga; el montaje fallido lanza).

## Fuera de alcance
- El diálogo (`Game`), la huella, `data/` cambiado (`AcceptData`), la versión del generador y el hash del valle (TD-440).

## Archivos
- src/Simulation/Session/SessionLoad.cs
- src/Simulation/Saving/LoadResult.cs
- src/Simulation/Saving/WorldLoader.cs
- tests: `Session/SessionLoadModsTests.cs` (nuevo), `Session/SessionContinuityTests.cs`

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SessionLoadModsTests|FullyQualifiedName~SessionContinuityTests"`): `Con error: 7, Superado: 7, Omitido: 1`. Los siete de `SessionLoadModsTests` esperan `ModsDiffer` o `Damaged` y obtienen `Loaded`; `LeavesItOut` halla 2 mods en lugar de 1. Los dos que entran con «sí» pasan sin implementación, como es lógico.
**Verde final**: `dotnet test TheGrass.sln` (una pasada para las tres historias): Presentation 1119 pasan; Simulation 7091 pasan y 1 falla, `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` (presupuesto de tiempo, ajeno a este cambio), que pasa al repetir su clase aislada (29 de 29). Build sin warnings y `dotnet format --verify-no-changes` sin cambios. Sin soak (decisión del usuario: no hay SimCli que monte por la raíz).

## Dependencias
- Depende de: 011.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Desviaciones
- Sin soak.

## Decisiones propias
- Sin `ILoadDecisions`, cualquier diferencia rechaza (también un mod sobrante).
- El orden de la petición no se compara: se ordena como el guardado.
- Otro lado de mapa o de trozo da `Damaged`, sin estado propio.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: SessionLoad, WorldLoader, LoadResult. La hizo la misma sesión que implementó.
1. No se compara la huella de los mods — Consecuencia: un mod cambiado con la misma versión entra sin aviso — Propuesta: deuda TD-447 (disparador: cargador de mods).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
