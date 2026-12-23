# Previa de r688 (desbloqueo de la acequia)

Rama: `sesion/r688-desbloqueo-acequia` · Diff: `main...sesion/r688-desbloqueo-acequia` (25 archivos, solo `docs/` y `production/`, sin código).
Filtro sin modelo: no aplica (sin cambios en `src/`, `tests/` ni `data/`). Revisión de solo lectura.

## Hallazgos

1. **Medio — la tabla de la épica contradice las fichas 009 y 013.**
   - `production/stories/obras-hidraulicas/propuesta-para-la-epica.md` pone la 009 y la 013 en `Lista`.
   - Sus fichas dicen `Bloqueada (006)`: `historia-009-…:` línea de Estado y `historia-013-…:` línea de Estado.
   - La 006 espera a r323 (`GameSession.cs`). La propia propuesta dice que la 006 sigue bloqueada.
   - Escenario: `/repartir` lee la tabla, reparte la 009 o la 013 y la sesión se encuentra la ficha bloqueada.
   - Arreglo: tabla a `Bloqueada (006)` en las dos filas, o fichas a `Lista (tras 006)` con la convención «dependencia declarada». La convención escrita en la propuesta apunta a lo segundo, pero la 006 está bloqueada por un tercero.
2. **Menor — queda un identificador de terreno con `ditch`.** `historia-087-evaluador-del-plano-de-area.md:49` nombra `DitchFromTheRiverTests.cs` (test «nuevo» de la zanja de terraformación). Debería ser `TrenchFromTheRiverTests.cs`. El archivo aún no existe en `tests/`, así que no hay un test real que renombrar.
3. **Menor — BOM añadido en 5 fichas.** Las líneas de título de 088b, 088b3, 088c, 088d y 089b ganan `U+FEFF` al inicio (`-# Historia` → `+﻿# Historia`). Es ruido del renombrado. Puede romper la validación de cabeceras de `validar-docs.ps1`. Hay que quitarlo.

## Comprobado y correcto

- **Renombrado.** Los identificadores de terreno pasan a `trench`: `default_trench_width_m`, `default_trench_depth_m`, `max_trench_depth_m`, `TrenchOptionsTests`, `TrenchMarksTests` y `TrenchMarks`. El glosario añade `trench` y las tres claves. Los de acequia quedan sin tocar: `ditch`, `max_ditch_depth`, `ditch_width_m`, `ditch_depth_m`, `min_ditch_curve_radius_m`, `default_ditch_slope_m_m`, `ditch_slope_step_m_m` y `column_locked_by_ditch`. `DitchLevel` y los `ditch` de `src/` son de la acequia y se quedan.
- **Estados 001, 003, 004, 005, 010, 012, 012a, 014, 015 y 016.** Cada ficha coincide con su fila de la tabla. Las dependencias declaradas («Lista (tras X)») siguen la convención escrita en la propuesta. La 006 queda `Bloqueada (r323)` y es coherente.
- **Textos pegados de `qa-r689-criterios-acequia.md`** (002, 007, 008, 009, 011, 012a). Son fieles en lo que pude comprobar y verificables contra el código:
  - `WaterState.cs:171` es `SetFlow`, y `WaterState.cs:136` es el comentario sobre infinito y NaN que cita la 008.
  - `DitchLevel`, `ChannelQuantisation` y `ChannelEdits` aún no existen en `src/`, como corresponde a historias sin implementar.
  - `ChannelEdits` coincide con la especificación (`especificacion.md:69,128`).
  - Las cifras de cuantización de la 002 son coherentes: 1.414 mm → 141 cm, 1.415 → 142 y 65.535 → 6.554.
  - No pude cotejar línea a línea el texto del informe QA, porque no lo cargué entero en esta revisión.

## Repaso (commits 350e7817, 24800654, dbe5f31e)

- Hallazgo 1: descartado con motivo. La tabla de `production/epics/obras-hidraulicas.md` es de la principal, que la actualiza al integrar. Además la rama deja la 009 y la 013 en `Bloqueada (006)` en sus fichas.
- Hallazgo 2: corregido. `historia-087…:49` nombra ahora `TrenchFromTheRiverTests.cs` y no queda ningún `DitchFromTheRiver`.
- Hallazgo 3: corregido. Las 5 fichas (088b, 088b3, 088c, 088d, 089b) empiezan por `# H`, sin BOM.
- Sigue sin haber cambios en `src/`, `tests/` ni `data/`.

Veredicto: APROBADA
Hallazgos abiertos: 0
