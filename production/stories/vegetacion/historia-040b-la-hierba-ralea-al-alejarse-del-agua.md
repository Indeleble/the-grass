# Historia 040b: La hierba ralea al alejarse del agua

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Lista (r1250, 2026-12-31, contra `main` en `6811c21cb`; sustituye a la versión de r1032). Antes de empezar, la principal aplica el cambio de F1 en la especificación aprobada
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: historia/vegetacion-040b-la-hierba-ralea-al-alejarse-del-agua
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (aprobada), F1, «Provisional para el MVP»; F2 y F8 no cambian
**Pruebas**: `pruebas.md` del mismo subsistema (borrador), CA-71 (propuesto); CA-17, 18, 47 y 59 no cambian
**Requisitos**: TR-agua-017 (parte provisional)
**ADR**: [ADR-0007](../../../docs/40-decisiones/adr-0007-datos-y-convenciones.md) (aprobado), [ADR-0013](../../../docs/40-decisiones/adr-0013-humedad-y-acuifero.md) (aprobado)
**APIs de Godot**: ninguna

**Pedido del usuario:** degradado según la humedad del suelo; en el MVP, según la distancia al agua (2026-12-27). El 2026-12-30: revisar el porcentaje de hierba según la distancia al agua; a futuro, según la humedad de la casilla (eso es la 021 y la 041).

## Causa
- `data/ecology/vegetation/vegetation.jsonc:21`: junto al agua la humedad es 60, y la recta baja a 10 a los 12 m (`WaterProximityMoisture.cs:92-106`).
- A la hierba le basta un 15 (`vegetation.jsonc:8`) y con 10 no crece (margen 5, línea 10). La recta no baja de 15 hasta los 11,2 m: **la hierba está llena hasta los 11 m y todo el degradado cabe en el último metro.**

## El cambio
En `provisional_moisture`, **`near_water_pct` pasa de 60 a 15**. `full_distance_m` 4, `reach_m` 12 y `dry_ground_pct` 10 no cambian.

| Distancia | H hoy | H nueva | f_H nueva | Objetivo en limo y arcilla | En arena | En grava |
|---|---|---|---|---|---|---|
| 0 a 4 m | 60 | 15 | 1 | 1 | 0,375 | 0,125 |
| 6 m | 47,5 | 13,75 | 0,75 | 0,75 | 0,375 | 0,125 |
| 8 m | 35 | 12,5 | 0,5 | 0,5 | 0,375 | 0,125 |
| 10 m | 22,5 | 11,25 | 0,25 | 0,25 | 0,25 | 0,125 |
| 12 m o más | 10 | 10 | 0 | 0 | 0 | 0 |

**Límite conocido:** F8 toma el menor de los factores (`HerbaceousGrowth.cs:38-42`), así que en arena el degradado solo va de 9 a 12 m y en grava de 11 a 12 m. En grava ya no importa para la vista: la [040b-2](historia-040b-2-en-la-grava-solo-plantas-sueltas.md) la deja en plantas sueltas.
`[PREGUNTA: aplicada la recomendada — solo el dato, y juzgarlo en pantalla]` Alternativa: multiplicar humedad por suelo para que ralee en todos los suelos. Cambia F8, CA-59 y CA-70: otra historia y el sí del usuario.

## Con el río nuevo (`sesion/r1219-caudal`, sin integrar)
- El río lleva unos 14 cm en primavera y 3,5 en verano y no sale de su cauce; el agua cuenta desde 2 cm (`hydrology.jsonc`, `visible_min_depth_m`). La distancia se mide, por tanto, desde el cauce todo el año, y el pico ya no moja alrededor.
- El río corre por un lecho de grava de 120 m de ancho (`map_generation.jsonc:25`; `StrataAssignment.cs:34`, `:105`): **junto al río este degradado casi no se verá.** Se ve donde una acequia o una zanja lleva agua a limo o arcilla. La captura se toma ahí.

## Qué cambia en cada consumidor
- `HerbaceousDayStep`: el objetivo de la tabla; la fórmula no se toca. H_ef se acerca a 15 y no a 60: el hash cambia, el formato del guardado no.
- Ritmo (cálculo con τ = 10, sin medir): al irse el agua la hierba empieza a perder en el primer cierre (hoy tarda unos 3,8 días); al llegar agua a suelo seco alcanza el 80 % en unos 7,4 días en vez de 5,5.
- Dibujo (030 a 032b): lee la cobertura, sin cambios.
- Plantas (aplazadas): no deben leer esta humedad; con 15 morirían los chopos (piden 40).

## Criterios de aceptación
- [ ] `vegetation.jsonc` tiene `near_water_pct` 15; los otros tres valores y los `herb_*` no cambian.
- [ ] Con los datos de `data/` y una celda de agua, la cercanía y `HerbaceousGrowth.Target` dan la tabla (tolerancia 1e-9) a 0, 2, 4, 6, 8, 10, 12 y 14 m en limo, arcilla, arena y grava. A (4, 4) m: H = 13,964 ± 0,001 y 0,793 ± 0,001 en limo.
- [ ] Un archivo de la versión 1 se sigue migrando con 60 (`VegetationBinding.cs`); la versión de esquema sigue en 2.
- [ ] Junto a agua nueva y partiendo de suelo seco (H_ef = 10), la hierba empieza a crecer en el cierre del día siguiente.
- [ ] Rápidas y lentas de `Vegetation`, `Content`, `Session` y `SimCli` en verde.
- [ ] Soak de 10 días, dos ejecuciones con el mismo hash; se anotan hash viejo y nuevo.
- [ ] **Captura**: una acequia o zanja con agua en limo, a la altura normal de juego, con la hierba ya crecida: se ve ralear de 4 a 12 m. El usuario la acepta.

## Notas de implementación
- Primero el test. **Fallo inicial** esperado: `BaseData_ProvisionalMoisture_IsThatOfTheSpecification` espera 15 y recibe 60; el degradado en limo a 6 m espera 0,75 y recibe 1.
- `VegetationParametersTests`: `ApprovedMoisture` se separa en dos constantes (15 para `data/`, 60 para la versión 1).
- `SessionVegetationTests`: `GroundBesideNewWater_...` y `Days_WithASolverThatHandsItsSheetsLate_...` parten de H_ef = 0; con 15 no llegarían a 10 en el segundo cierre. Se pone antes H_ef = 10; no se relaja la aserción.
- `WaterProximityMoistureTests` usa valores propios: solo se renombra `Approved`.
- Comentario del bloque en `vegetation.jsonc` (inglés): 15 es el mínimo de la hierba, para que ralee de `full_distance_m` a `reach_m`.

## Fuera de alcance
- Cambiar F2, F8 o los requisitos de la hierba; la humedad real (021, 041, 041b).

## Archivos
- data/ecology/vegetation/vegetation.jsonc
- Test: tests/Simulation.Tests/Vegetation/HerbaceousGradientTests.cs (nuevo)
- Test: tests/Simulation.Tests/Content/VegetationParametersTests.cs
- Test: tests/Simulation.Tests/Session/SessionVegetationTests.cs
- Test: tests/Simulation.Tests/Vegetation/WaterProximityMoistureTests.cs (solo el nombre)

Las líneas base `tests/Simulation.Tests/soak/baseline-s1-d10.json` y `-d30.json` las renueva la principal, mejor una sola vez junto con el río nuevo.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit antes que el dato; soak; captura.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 029, 040 y 021b (Hechas); el cambio de F1 en la especificación (lo aplica la principal).
- La captura, después de integrar `r1219-caudal`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
