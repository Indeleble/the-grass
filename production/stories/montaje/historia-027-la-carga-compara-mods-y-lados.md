# Historia 027: La carga compara los mods y los lados del mapa con la cabecera

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: En curso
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
- [ ] CA-MON027-1: GIVEN un mod de la cabecera que la petición no trae, o con otro mayor, THEN la carga da `ModsDiffer`, sin partida, sin construir el mundo ni iniciar mods.
- [ ] CA-MON027-2: GIVEN la misma mayor con otra versión THEN se pregunta a `ILoadDecisions`: con sí, carga; con no, o sin decisor, `ModsDiffer`.
- [ ] CA-MON027-3: GIVEN un mod en la petición que la partida no usó y el jugador acepta THEN no se monta ni se inicia, y la partida carga.
- [ ] CA-MON027-4: GIVEN una cabecera con otro lado del mapa o de trozo que el terreno recibido THEN `Damaged` con ese motivo.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 011.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
