# Previa r688-desbloqueo-acequia

Diff revisado: `main...sesion/r688-desbloqueo-acequia` (21 archivos, solo documentos; sin código ni `data/`). Filtro sin modelo: no aplica (no hay código).

## Qué está bien
- Estados coherentes: 001, 003, 004, 005, 010, 012, 012a, 014, 015 y 016 pasan a `Lista (tras X)`, con la convención de dependencia declarada en `propuesta-para-la-epica.md:9`. 006 (r323, `GameSession.cs`), 009 y 013 (por 006) y 017 (prototipo) siguen `Bloqueada`. La tabla de la propuesta coincide con las cabeceras de las fichas.
- Glosario: `acequia`→`ditch` intacto en todas sus filas (`:75`, `:238`, `:256`, `:274`, `:301`, `:329`, `:345`, `:346`). Las filas nuevas (`trench`, `default_trench_width_m`, `default_trench_depth_m`, `max_trench_depth_m`) no chocan con ninguna.
- Ningún identificador de acequia cambiado a `trench` (`ditch_types.jsonc`, `max_ditch_depth_m` de 001, etc. siguen en `ditch`).
- Textos de `qa-r689` verificados contra el código: `cfl_alpha` 0,85 (`data/water/core/core.jsonc:13`), `HydrographIoU` 0,997 (`tests/WaterGpu.Harness/CoreCases.cs:20`), `MaxDepthTenthsOfMillimetre` en `WaterSaving.cs:186` (formato que cambia).

## Hallazgos

1. **Medio — `ditch` sigue en identificadores de terreno.** El renombrado solo cubre claves de `data/` y glosario. Las fichas de la herramienta de terreno siguen nombrando tipos con `Ditch`: `DitchOptions` (088b:37, `DitchOptionsTests`, 088d:39, 089b:30) y `DitchMarks` (088b3:33, `:39`, `:42`, 088c, 088d:42, 089b:24, `:31`, `:33`). Son clases de zanja de terreno, no de acequia: chocan con el glosario nuevo (`ditch` = acequia) cuando la 015 cree su propio código. Arreglo: renombrar a `TrenchOptions`/`TrenchMarks` en esas fichas (089b:31 ya prevé `TerrainMarks`; puede ser ese el nombre).
2. **Menor — líneas de glosario citadas desfasadas.** 088a cita `glosario-de-identificadores.md:316` y `:391` para `height_step_m` y `min_area_m2`; tras las filas nuevas están en `:318` y `:396`. Citar sin número de línea.
3. **Menor — referencia a código imprecisa.** 008 cita `WaterState.cs:136` para lo que rechaza `SetFlow`; la 136 es el comentario del patrón de bits y `SetFlow` está en `:171`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
