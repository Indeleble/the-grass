# Historia 002: La hierba y la fertilidad de cada sustrato en datos

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Hecha (2026-12-25)
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: historia/vegetacion-002-parametros-globales-y-fertilidad
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (dado por el usuario el 2026-12-24).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Parámetros», «Globales»; regla 15; F3 (F de cada sustrato)
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), N/A (datos)
**Requisitos**: —
**ADR**: [ADR-0007](../../../docs/40-decisiones/adr-0007-datos-y-convenciones.md) — registro de contenido (estado: aprobado)
**Resumen del ADR**: 0007: un esquema por tabla, validación al arrancar y estructuras tipadas.
**Versión del ADR**: 0007 = 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] `data/ecology/vegetation/vegetation.jsonc` trae la hierba, con los valores aprobados: `f_suelo_min_herb` 0,05, humedad 15–100 con margen 5, memoria 10 días, fertilidad 0–20, tolerancia a la sombra 0,5, `kc` 0,6, crecimiento 0,05 y agostamiento 0,03 por día natural, y `biomasa_herb_kg_m2` 0,3.
- [ ] Trae la fertilidad fija de cada sustrato mientras no haya sistema de suelo: grava 2,5, arena 7,5, limo 20 y arcilla 25. Un sustrato de tierra sin fertilidad es un error que lo nombra; uno de roca no la lleva.
- [ ] Cada valor fuera del rango seguro de la especificación se rechaza nombrando la clave.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: fertilidad fija por sustrato en datos de vegetación hasta que exista el suelo]` (épica, pregunta 3). El sistema de suelo la sustituirá por la salud del suelo.

## Fuera de alcance
- Los parámetros globales de las plantas (tamaños, vigor, germinación y edad): 001, después del MVP.
- Parámetros de tala, heladas, calor, descomposición y rebrote (después del MVP).
- `mejora_veg`, `sombra_veg` y `sombra_orilla` (035).

## Archivos
- data/ecology/vegetation/vegetation.jsonc (nuevo)
- data/ecology/vegetation/vegetation.schema.json (nuevo)
- src/Simulation/Vegetation/VegetationParameters.cs (nuevo)
- src/Content/VegetationBinding.cs (nuevo)
- src/Content/BaseGameContent.cs
- Test: tests/Simulation.Tests/Content/VegetationParametersTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (commit `759bdb04`): `BaseData_Grass_IsThatOfTheSpecification`, `Assert.Contains() Failure: Item not found in collection … Not found: "vegetation"` (las 31 pruebas en rojo).
**Verde final**: `VegetationParametersTests` 32/32; rápidas de la solución en verde (Simulation 9402 y 1 omitida, Presentation 2408); lentas de `Content`, `Session` y `SimCli` 438/438. Criterios: valores aprobados (`BaseData_Grass…`), fertilidad por sustrato y sustrato de tierra sin ella o roca con ella (`BaseData_SoilSubstrates…`, `Load_SoilSubstrateWithoutFertility…`, `Load_RockWithFertility…`), rangos seguros (`Load_ValueOutOfItsSafeRange…`, `Load_FertilityOutOfItsRange…`).

## Revisión de código
Autorrevisión (2026-12-24), tras `comprobar-premisas` (sin hallazgos) y `dotnet format --verify-no-changes`. Veredicto: APROBADA.
- Restricciones que el esquema no puede escribir, en `VegetationBinding`: `h_min < h_max`, `fert_min < fert_opt`, cada sustrato de tierra con una sola fertilidad y la roca sin ella. Un sustrato desconocido lo rechaza `x-ref`.
- La clave de un error anidado es la ruta completa (`substrate_fertility.4.substrate`).
- Un mod que añada un sustrato de tierra no puede darle fertilidad (los mods no cambian archivos de parámetros) y la carga lo rechaza, como ya hace la regla de colores del terreno. Lo resuelve el sistema de suelo, que sustituye esta tabla (nota de la historia). Destino: TD-406, que se dispara con el primer mod o contenido que añada un sustrato de suelo.
- `[PREGUNTA: aplicada la recomendada: fertilidad fija por sustrato en datos de vegetación hasta que exista el suelo]`.

## Dependencias
- Depende de: Ninguna.
- Desbloquea: 007; después del MVP, 001 y 003.
- Conflictos: `BaseGameContent.cs` está reclamado por r748: no a la vez.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario pide cerrarlas (2026-12-25); sin parte visible
