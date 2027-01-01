# Historia 012a: Subpasos con acequias en la GPU: `MaxChannelDepth` y el mismo N

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4 (GPU)
> **Estado**: Hecha (2027-01-01)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r1164-subpasos
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (r1164: desarrollo y arreglos de la revisión r1165); antes 2026-12-29 (r1137: hondos de 1 m y río poco hondo; r685: partida de la 012 por la revisión previa)

## Contexto
**Origen**: la 012 se pasaba de 5 archivos al contar `GpuWaterSolver.cs` y `GpuWaterSummary.cs`. Esto es la GPU de lo que la 010 hace en la gemela. Núcleo y sombreador: lo revisa `godot-shaders-specialist` antes de `Implementada`.
**Especificación**: `agua/obras-hidraulicas` (aprobada), caso límite 17.
**Pruebas**: CA-23 (en la GPU).
**ADR**: ADR-0020 (aprobado), D4 y nota del 2026-12-04; ADR-0001 (aprobado), D11 y D13.
**Ensamblados**: WaterGpu · **APIs de Godot**: `RenderingDevice`, GLSL de cálculo

## Criterios de aceptación
- [x] `water_summary.glsl` da `MaxChannelDepth` igual que la gemela (entero de 0,1 mm). Test antes en el arnés. — `channel-summary-depth` (también acequia justo llena, una unidad de más y zanja sin hondo)
- [x] `GpuWaterSummary` lee el campo; el planificador recibe el mismo N con los dos solvers. — `channel-substeps-deep-ditch`. El largo de cara más corto ya lo pasa `WaterSimulation` con cualquier solver (obras 010): `GpuWaterSolver.cs` no cambia.
- [x] Frontera: con el río más hondo, N igual con los dos solvers e igual a N₁; y con el resumen de R pasos atrás tras cargar una partida, el mismo N que la gemela. — `channel-substeps-deep-river`, `channel-substeps-loaded`
- [x] **Acequia más honda que el río:** con una acequia de 1 m llena, N igual con los dos solvers y 157 (`channel-substeps-deep-ditch`, mapa sintético, cara de 1,77 m). Coste en el valle ≤ 4 ms por fotograma (`channel-valley-cost`): 0,89–1,00 ms **de media** a 1x. — Ver «Coste en el valle»: al empezar la partida el agua honda del valle ya pide N = 170, y sigue subiendo; el paso entero cae en un fotograma.
- [x] Sin acequias, N y el arnés de hoy no cambian. — arnés entero: 103 casos pasan; `channel-substeps-deep-river`

## Archivos
Producción: 6 (la ficha preveía 3; los de más son del refactor que comparte la zanja entre los dos sombreadores).
- src/WaterGpu/water_summary.glsl
- src/WaterGpu/GpuWaterSummary.cs
- src/WaterGpu/water_ditch.glsl (nuevo)
- src/WaterGpu/water_step.glsl
- src/WaterGpu/GpuCompute.cs
- src/WaterGpu/GpuWaterChannels.cs (un comentario)

Tests: `tests/WaterGpu.Harness/` (`ChannelSubstepCases.cs`, `ValleyCostCases.cs`, `RecordingSolver.cs`, `CoreValley.cs`, `ReadbackCases.cs`, `GpuHarness.cs`, `.csproj` con referencia a `Content`).

## Fuera de alcance
- El paso (012) y la lámina (012b) en la GPU.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los tres.

## Qué cambia en el hash, la huella y el soak
Con acequias, el número de subpasos de la GPU. Sin ellas, nada.

## Dependencias
- Depende de: 010, 011, 012, 048.
- Desbloquea: 016.
- En serie con: 012b (las dos tocan `GpuWaterSolver.cs`).

## Evidencias
**Tipo**: Integración · **Exigido**: arnés en verde; el test antes que la implementación; revisión de `godot-shaders-specialist`.
**Fallo inicial** (2026-12-30, casos nuevos en `ChannelSubstepCases.cs`, antes de implementar; `Godot_v4.7.2-stable_mono_win64_console.exe --path tests/WaterGpu.Harness -- --case channel-summary-depth,channel-substeps-deep-ditch,channel-substeps-deep-river,channel-substeps-loaded`, RTX 4070 Laptop):
```
case channel-summary-depth: FAIL - chunk 0: 0 tenths of mm in a ditch on the GPU, 2000 in the twin
case channel-substeps-deep-ditch: FAIL - N of the GPU 75 75 75 75 75 75 75 75 75; twin 75 75 75 157 157 157 157 157 157
case channel-substeps-deep-river: PASS
case channel-substeps-loaded: FAIL - N of the GPU 157 157 157 75 75 75 75 75 75; twin 157 157 157 157 157 157 157 157 157
```
`channel-substeps-deep-river` pasa antes de implementar, como debe: con el río más hondo la acequia no manda.
**Verde final** (2026-12-30):
- Arnés entero sin los casos de medida ni los de renderizador de compatibilidad: 103 pasan; `surface-no-compute` avisa de que hay que lanzarlo con `gl_compatibility` (lo esperado). Repetidos tras los últimos cambios los de resumen, subpasos, río y coste: pasan.
- `dotnet build TheGrass.sln`: 0 avisos. `dotnet format --verify-no-changes` (solución y arnés): limpio. `dotnet test TheGrass.sln --filter "Category!=Slow"`: Simulation 11.781 pasan y 1 omitido, Presentation 3.801 pasan.
- No cambia `src/Simulation`, `src/ModApi`, `src/Content`, `data/` ni SimCli: sin lentas, hash ni soak.

### Coste en el valle (2026-12-30)
`channel-valley-cost`: partida nueva con semilla `1` (2.000² celdas), RTX 4070 Laptop, Vulkan; otra sesión compilando y el usuario en la máquina (GPU al 0 % antes). Dos pasadas, mediana de 10 pasos; reparto de 25 fotogramas por paso (1x a 60 fps).

| Caso | N | ms por paso | ms por subpaso | ms por fotograma (media) |
|---|---|---|---|---|
| Sin acequias | 170 | 24,5–25,1 | 0,144–0,148 | 0,98–1,00 |
| Acequia de 100 caras, llena (1,07 m) | 170 | 22,2–22,9 | 0,131–0,134 | 0,89–0,91 |

- **N = 170 es una foto del arranque.** El caso mide sin la entrada del río ni la lluvia y fija N tras 3 pasos. En la partida completa el agua más honda sigue subiendo (sonda de la revisión r1165, con la gemela):

| Semilla | N en el paso 1 | 19 | 56 | 119 | Final de la sonda | Celda más honda |
|---|---|---|---|---|---|---|
| 1 | 166 | 175 | 183 | 187 | 189 (paso 179) | 1,09 → 1,43 m |
| 7 | 166 | 176 | 184 | 188 | 189 (paso 152) | 1,10 → 1,43 m |

  Al cortar la sonda N crecía aún, cada vez más despacio: el máximo no se ha medido.
- **Lo pide la charca de inicio, no el río:** las celdas más hondas forman una mancha compacta junto al centro del mapa, que encaja con `pond_depth_m: 1`. `[deducido de la forma y el sitio; no se ha leído el tipo de esas celdas]`
- **Que la acequia no suba N solo vale con caras de 1,77 m** (157). Con 1 m de agua, una recta de 2 m pide 139; a 45° (1,41 m), 197; con el largo mínimo de 1 m, 278 `[los dos primeros, de los tests de la 010; el último, cálculo]`. Una diagonal llena sí manda sobre la charca.
- **Los 4 ms de media se cumplen igual:** a 0,146 ms por subpaso, N = 189 son 1,1 ms por fotograma a 1x y N = 278, 1,6 `[cálculo]`. En un solo fotograma serían unos 28 y 41 ms.
- Las cifras «28–50 subpasos» de la nota de ADR-0020 (D4) y del criterio original quedan atrasadas: no cuentan la charca.
- `[PREGUNTA: aplicada la recomendada: el tope de 4 ms se mira como media por fotograma]`. Hoy el paso va entero en un fotograma (22–25 ms al arrancar, con o sin acequias; más con N mayor): es la deuda TD-485, ya en la historia 046b de hidrología. No se toca el planificador.

**Decisiones propias** `[PREGUNTA: aplicada la recomendada]`:
1. `water_ditch.glsl` y la sustitución de `#include` en `GpuCompute` en vez de copiar 60 líneas entre los dos sombreadores.
2. La cara de 1,77 m en el caso de paridad, para que la acequia de 1 m pida los 157 de la nota del ADR (una recta de 2 m pide 139).

**Deuda:** `comprobar-deuda` da TD-485 y TD-490 (carpeta), las dos ya en la historia 046b de hidrología; su disparador no cambia con esto.

## Revisión de código
**`godot-shaders-specialist`** (2026-12-30, solo lectura, sobre el refactor): APROBADA, sin hallazgos serios ni medios; 4 menores.

| Menor | Resolución |
|---|---|
| Con agua negativa, `ditched_surface` ya no da lo mismo que antes del refactor | Descartado: antes daba un valor sin sentido y ahora otro; es un estado inválido que el resumen marca y detiene. |
| `record_at` lee la cabecera en trozos sin zanja | Arreglado (`c15bf36ba`). |
| `CellSideCm` repetida en `GpuWaterSummary` y `GpuWaterCore` | Arreglado en la historia 012a2, en esta misma rama. |
| Faltaban las fronteras `agua = capacidad`, `+1` y hondo 0 | Arreglado: tres acequias más en `channel-summary-depth`. |

**Revisión independiente** (r1165, 2026-12-30, `previa-r1164-subpasos.md`): CON DEFECTOS, 1 medio y 3 menores. Arreglados; falta el repaso.

| Hallazgo | Resolución |
|---|---|
| 1. Medio: N = 170 no es del río ni de una partida en marcha | Corregidos «Coste en el valle», el criterio 4 y el comentario de `ValleyCostCases`. |
| 2. Menor: `CellSideCm` repetida | Una sola constante en `GpuCompute` (historia 012a2). |
| 3. Menor: tres líneas de más de 120 caracteres | Partidas. |
| 4. Menor: código repetido entre los dos archivos de casos | Un solo `RecordingSolver`; `CoreValley.BedUnits` (también en `ReadbackCases`, que tenía su copia) y `CoreValley.StartSummary`; sin `GC.KeepAlive`. |

Tras los arreglos (RTX 4070 Laptop): pasan los 4 casos nuevos, `channel-valley-cost` (N = 170; 25,1 y 22,6 ms por paso), 3 de resumen, 3 de paridad del núcleo y 5 de agua en acequias.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
