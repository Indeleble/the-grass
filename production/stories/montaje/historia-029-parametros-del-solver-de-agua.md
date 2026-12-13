# Historia 029: Parámetros del solver de agua que la raíz puede leer

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Bloqueada — falta que el usuario confirme el valor de `min_flow_depth_m`
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/dev-montaje-029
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
- [ ] `data/water/core/core.jsonc` tiene `min_flow_depth_m`, mayor que 0, con su esquema; falta o ≤ 0 falla nombrando archivo y clave.
- [ ] `WaterCoreParameters` se declara en `Simulation` (`TheGrass.Simulation.Content`), sigue entrando entero en el hash del contenido e incluye la lámina mínima como `Ratio`.
- [ ] Un test lee del juego base, sin usar tipos de `Content` para los valores, todo lo que pide `WaterSolverParameters` salvo `StepSeconds`: α, factor de superficie, θ, subpasos mínimos, cadencia, lámina mínima (núcleo) y Manning (hidrología).
- [ ] Sin cambio de resultado: los hashes de los tests de la gemela no cambian.

## Notas de implementación
- **Manning:** no se duplica. La raíz pasa `settlement_manning_n` de hidrología como `ManningRoughness` del solver, para que el asentamiento y el paso usen la misma rugosidad. `[PREGUNTA: aplicada la recomendada; la especificación solo da n para el asentamiento y la crecida. Alternativa: clave propia en core.jsonc. La rugosidad por tipo de suelo de agua-nucleo §Parámetros queda para cuando el terreno la dé]`
- **Lámina mínima:** ninguna especificación aprobada da su valor. `[PREGUNTA: ¿min_flow_depth_m = 0,0001 m (0,1 mm)? Recomendada: sí; es el valor de los tests de la gemela y de la revisión adversaria, no de una especificación aprobada. Con el sí, la historia pasa a Lista]`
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
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: la respuesta sobre `min_flow_depth_m`.
- Desbloquea: 018.
- Conflictos: ninguno con 030.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
