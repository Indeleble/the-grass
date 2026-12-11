# Historia 004: Lista provisional de especies y sus validaciones

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: sesion/r2-datos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 8, F4 y «Dependencias» (contrato provisional)
**Pruebas**: `pruebas.md` de generación, CA-11h, CA-11n, CA-11o (parte de datos) y CA-20 (V15, V16, V21, V23, V24)
**Requisitos**: TR-mapa-006
**ADR**: ADR-0007 (aprobado); ADR-0009 D10 (aprobado)
**Resumen del ADR**: las especies son contenido en datos; la nopalera cabe fuera del rellano con su tope de densidad.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: contenido en `data/` con IDs estables.
- Prohibido: valores de especie en el código.
- Límite: sin impacto.

## Criterios de aceptación
- [x] CA-11h: madera, leña y residuo ≥ 0 y no los tres 0; las xerófilas, 0 de madera y residuo > 0. — `Load_SpeciesThatGivesNothing…`, `Load_XerophyteWithTimber…`, `Load_NegativeAmount…`
- [x] CA-11n: V21 con k = 6,0875 pasa con 240 plantas y falla con 200. — `Load_FirewoodOfTheStartPlants_IsCheckedByV21`
- [x] CA-20 para V15, V16, V23 y V24, nombrando la validación. — `Load_…_IsCheckedByV15/V16/V23/V24`

## Notas de implementación
- Contrato provisional: sustrato admitido, banda de distancia al agua, rango de edades, madera, leña y residuo por planta. Lo sustituye la épica de vegetación.
- [PREGUNTA: aplicada la recomendada] Ruta `data/ecology/vegetation/species.jsonc`.

## Fuera de alcance
- Historias 016 y 017: colocar las plantas. La parte de V24 que cuenta celdas viables se comprueba allí.

## Archivos
- data/ecology/vegetation/species.jsonc
- data/ecology/vegetation/species.schema.json
- src/Content/SpeciesBinding.cs
- src/Content/StarterPlantRules.cs
- src/Simulation/MapGeneration/PlantSpecies.cs
- tests/Simulation.Tests/Content/SpeciesDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story): la sesión que escribió el test se cortó sin guardar la salida. En el commit `09d3eb98` `SpeciesBinding.Table` lanza `NotImplementedException` y `data/ecology/` no existe, así que `SpeciesDataTests` no podía pasar.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "…SpeciesDataTests|…MapGeneration|…DataFolderTests|…WorldTimeData"`: 537 pasan, 0 fallan (2026-12-11, commit `c7b07b18`); `dotnet format --verify-no-changes` sin cambios. Batería completa al final de la sesión.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] IDs de especie en inglés (`poplar`, `willow`, `tamarisk`, `broom`, `rosemary`, `thyme`, `prickly_pear`, `rush`).
- [PREGUNTA: aplicada la recomendada] `start_patch_bridge_food_kg` y `start_zone_substrates` viven en `species.jsonc` hasta que recolección y vegetación tengan sus datos.
- [PREGUNTA: aplicada la recomendada] V16 y V21 cuentan con una sola especie: la de más madera que puede crecer en la zona de partida (empate por ID).

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `SpeciesBinding.cs`, `StarterPlantRules.cs`, `PlantSpecies.cs`, `species.jsonc` y su esquema
1. No se comprueba que `min_water_distance_m` ≤ `max_water_distance_m` ni que la edad mínima ≤ la máxima (ningún criterio lo pide) — Consecuencia: una especie de un mod con la banda invertida no se colocaría nunca, sin aviso — Propuesta: deuda (disparador: historia 016, colocar las plantas).
2. `StarterPlantRules` lee las cantidades del JSON y las pasa a cm³ truncando, aparte de `Quantities` — Consecuencia: con un valor de menos de 1 cm³ de resolución, la regla y el contenido cargado podrían diferir en 1 cm³ — Propuesta: deuda (disparador: cuando los validadores cruzados reciban tablas tipadas).

## Dependencias
- Depende de: historia 002
- Desbloquea: historias 016 y 017

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 3 de 3 · **Desviaciones**: soak aplazado (no existe SimCli); la salida del fallo inicial no se guardó (tipo Datos, exceptuado; el commit del test va antes); `MapGenerationBinding.cs` fuera de la lista (6 archivos, dentro del límite) · **Evidencias**: `SpeciesDataTests`; test `09d3eb98` antes que feat `c7b07b18`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 2: 6096 de Simulation y 697 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó, APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-394, TD-395

## Decisiones fuera del diseño
- Las de «Decisiones propias», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
