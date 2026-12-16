# Historia 029: Parámetros del solver de agua que la raíz puede leer

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r100-montaje
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F6 y «Parámetros» (`n_manning_asentamiento`)
**Requisitos**: TR-agua-002
**ADR**: ADR-0001 (aprobado), D8 y D13; ADR-0007 (aprobado); ADR-0029 (aprobado), D1
**Resumen del ADR**: los parámetros del núcleo salen de `data/`; la raíz monta el solver con ellos.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation y Content
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-13)**: `WaterSolverParameters` pide `ManningRoughness` y `MinFlowDepthMetres`. `WaterCoreParameters` está en `src/Content/WaterCoreBinding.cs`, que `Simulation` no ve, y `IContentTable<T>` no es covariante. `data/water/hydrology/hydrology.jsonc` ya tiene `settlement_manning_n` = 0,035, y `HydrologyParameters` es de `Simulation`. Los tests de la gemela usan lámina mínima 0,0001 m.

## Criterios de aceptación
- [x] `data/water/core/core.jsonc` tiene `min_flow_depth_m`, mayor que 0, con su esquema; falta o ≤ 0 falla nombrando archivo y clave.
- [x] `WaterCoreParameters` se declara en `Simulation` (`TheGrass.Simulation.Content`), sigue entrando entero en el hash del contenido e incluye la lámina mínima como `Ratio`.
- [x] Un test lee del juego base, sin usar tipos de `Content` para los valores, todo lo que pide `WaterSolverParameters` salvo `StepSeconds`: α, factor de superficie, θ, subpasos mínimos, cadencia, lámina mínima (núcleo) y Manning (hidrología).
- [x] Sin cambio de resultado: los hashes de los tests de la gemela no cambian.

## Notas de implementación
- **Manning:** no se duplica. La raíz pasa `settlement_manning_n` de hidrología como `ManningRoughness` del solver, para que el asentamiento y el paso usen la misma rugosidad. `[PREGUNTA: aplicada la recomendada; la especificación solo da n para el asentamiento y la crecida. Alternativa: clave propia en core.jsonc. La rugosidad por tipo de suelo de agua-nucleo §Parámetros queda para cuando el terreno la dé]`
- **Lámina mínima:** `min_flow_depth_m` = 0,0001 m (0,1 mm), decidido por el usuario (D49, 2026-12-13). Ninguna especificación aprobada da el valor. Máximo del esquema: 0,01 m (D55, 2026-12-13).
- Declarar el tipo en `TheGrass.Simulation.Content` evita tocar `tools/SimCli/Program.cs` y los tests que ya usan ese espacio de nombres.

## Fuera de alcance
- Construir `WaterSolverParameters` y montar el agua (historia 018).

## Archivos
- data/water/core/core.jsonc
- data/water/core/core.schema.json
- src/Content/WaterCoreBinding.cs
- src/Simulation/Content/WaterCoreParameters.cs (nuevo)
- tests/Simulation.Tests/Content/WaterCoreDataTests.cs

4 archivos de 6, sin contar los de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): commit `0d52debb`; `WaterCoreDataTests` no compila porque `WaterCoreParameters` no tiene `MinFlowDepthMetres` (CS1739, CS1061, CS0117, CS1729).
**Verde final** (lo rellena /dev-story): commit `9ac133e2`; build con 0 warnings, `dotnet format --verify-no-changes` limpio; rápidas 7031 (Simulation) y 1231 (Presentation); lentas de Content 371, Session 8 y SimCli 27. Batería completa: la pasa la principal al integrar.

## Dependencias
- Depende de: nada (`min_flow_depth_m` decidido, D49).
- Desbloquea: 018.
- Conflictos: ninguno con 030.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.) **Desviación: sin soak**; solo cambian datos y dónde se declara el tipo, el solver no cambia y los hashes de la gemela siguen igual.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Desviaciones
- Sin soak (ver Definición de hecho).
- `core.schema.json` gana una clave obligatoria sin migración ni subida de `schema_version`, por la decisión del usuario mientras no haya archivos publicados (como en ciclo-de-vida 027).
- El hash del contenido cambia (parámetro nuevo).

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `WaterCoreParameters.cs`, `WaterCoreBinding.cs`, `core.jsonc`, `core.schema.json`, `WaterCoreDataTests.cs`
1. `min_flow_depth_m` no tiene máximo en el esquema (ni la historia ni la especificación dan uno) — Consecuencia: un mod con un valor grande (p. ej. 1) deja el agua superficial parada sin error al cargar — Propuesta: deuda (disparador: un rango en agua-nucleo o el primer mod que cambie parámetros del agua). **Resuelta (D55, 2026-12-13):** máximo 0,01 m en el esquema; un valor mayor falla nombrando archivo y clave (test `f37add25`, después el esquema). No queda deuda.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
