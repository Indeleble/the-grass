# Historia 031: Estabilidad de la lámina en llano

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: main (test y causa raíz en sesion/r23-estabilidad-agua)
> **Versión del manifiesto**: 2026-12-12b (implementada con 2026-12-08b)
> **Última actualización**: 2026-12-12

## Contexto
**Origen**: historia 030, «Revisión de código», hallazgo 1 (defecto de las historias 003 y 004).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 1
**Pruebas**: `pruebas.md` (en borrador), CA-01b
**Requisitos**: TR-agua-009, TR-agua-024
**ADR**: ADR-0001 — Método del agua (aprobado), nota del 2026-12-04 (`factor_cfl_2d`, `theta_difusion`)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [x] En llano, con lámina irregular, en mapas de 32 × 32, 64 × 64 y 128 × 128 celdas, con el fondo a 0 m y a 25 m, y con láminas finas (0,02–0,08 m), medias (0,2–0,5 m) y hondas (1,0–1,6 m), los subpasos del planificador y los parámetros de `data/`: desde el paso 120, cada celda queda a ± 3 mm del nivel medio (CA-01b) y el volumen se conserva exacto. — `FlatSheetStabilityTests`
- [x] El coste en subpasos por paso, antes y después, queda medido en esta historia. — tabla de «Opciones» (B) y `WaterSubstepPlannerTests`

## Causa raíz
**El planificador da un número de Courant que está justo en el límite de estabilidad 2D del esquema con θ.**
- Con la difusión θ, el caudal viejo de la cara se multiplica por `a = θ + (1 − θ)·cos k`, y el esquema adelante-atrás solo es estable si `C²·4·(sen²(kx/2) + sen²(kz/2)) ≤ 2·(1 + a)`. En el modo de tablero de ajedrez, `a = 2θ − 1`: **en 2D, C ≤ √(θ/2) = 0,671** con θ = 0,9, y no 1/√2 = 0,707 como sin θ (análisis propio; H1 de S-7f usó 0,707).
- El planificador usa `α_sup = 0,85 × 0,8 = 0,68` con la lámina más profunda tal cual, así que la celda más honda trabaja con C ≈ 0,68 > 0,671.
- En una rejilla de N celdas, el número de onda más alto es (N − 1)·π/N, y el límite sube con N pequeño: 0,685 en 8 × 8 (estable), 0,674 en 16 × 16 (al límite) y 0,672 en 32 × 32 o más (inestable). Por eso no salía en 8 × 8 ni en 16 × 16.
- Es **no lineal**: una perturbación de ± 1,5 mm sobre una lámina plana no crece en 150 pasos con el planificador actual (32 y 128; 0,05, 0,35 y 1,3 m). La dispara el arranque abrupto (hasta 0,25 m entre vecinas). Después la profundidad de cara (`máx(superficie) − máx(fondo)`) sube el Courant local, la oscilación se sostiene y el tope del donante la satura (celdas que se vacían y se llenan). El balance se conserva siempre.

**Comparación con el spike.** Todos los prototipos del agua, también el de S-7f que validó `factor_cfl_2d` 0,8 + θ 0,9, planificaban con la lámina `h = máx(1,1·h_max + 0,05; 0,02)` (`AguaParams.Substeps`, `margen_cfl_relativo` y `margen_cfl_m`). Con ese margen, el Courant real de α_sup 0,68 es ≤ 0,648 (0,61 a 0,35 m), por debajo de 0,671. `agua-nucleo.md` §4 y la historia 003 transcribieron la fórmula sin el margen: la producción trabaja con 0,68. S-7f ya avisó de que «el margen del planificador es fino» (×0,88 no bastaba).

No es el limitador ni el resto en coma fija: con menos Courant (cualquiera de las opciones de abajo) el mismo núcleo, con el mismo tope y el mismo resto, queda en ± 2,3 mm.

## Opciones (medidas; decisión del usuario)
Las dos que cumplen cambian algo que fija la nota de ADR-0001 del 2026-12-04 o `agua-nucleo.md` §4, así que la historia se para aquí (encargo de la sesión).

Subpasos por paso del planificador (paso de 60 s, celda de 2 m), con lámina a la profundidad indicada en reposo:

| Lámina | Actual (C 0,68) | A: margen del spike | B: `factor_cfl_2d` 0,7 | C: `factor_cfl_2d` 0,75 |
|---|---|---|---|---|
| 0,05 m | 32 | 45 (+41 %) | 36 (+13 %) | 34 (+6 %) |
| 0,35 m | 82 | 92 (+12 %) | 94 (+15 %) | 88 (+7 %) |
| 1,3 m | 158 | 169 (+7 %) | 181 (+15 %) | 169 (+7 %) |
| Courant real en la celda más honda | 0,68 | ≤ 0,648 | 0,595 | 0,638 |

Desviación máxima respecto al nivel medio desde el paso 120 (lámina irregular de CA-01b; 32 y 64 hasta el paso 500 y 400, 128 hasta el 250):

| Caso | Actual | A | B | C |
|---|---|---|---|---|
| 32 × 32, 0,2–0,5 m | 421 mm | 1,78 | 1,78 | 1,63 |
| 64 × 64, 0,2–0,5 m | 471 mm | 1,54 | 1,51 | 1,91 |
| 128 × 128, 0,2–0,5 m | 570 mm | 1,77 | 1,61 | 2,32 |
| 64 × 64, 0,02–0,08 m | 1,42 | 0,84 | 1,08 | 1,22 |
| 64 × 64, 1,0–1,6 m | 2.060 mm | **3,13** | 1,65 | **3,02** |

- **A — recuperar el margen del spike** (`h = máx(1,1·h_max + 0,05; 0,02)`): es lo que validaron S-7f y S-7g. Dos parámetros nuevos en `data/water/core` y fórmula nueva en `agua-nucleo.md` §4. Margen fino en agua honda (C 0,648 frente a 0,671; 3,13 mm a 1,3 m) y +41 % de subpasos en láminas finas, que es la tormenta: lo más caro en la GPU.
- **B — `factor_cfl_2d` 0,8 → 0,7 (recomendada)**: α_sup = 0,595, un 11 % por debajo de √(θ/2) a cualquier profundidad. Es la opción 2 de S-7f («Rα 1/√2 + θ 0,9»: cumple con más margen). Solo cambia un valor de `data/`: sin parámetros ni fórmulas nuevas. Pide una nota de ADR-0001 (el valor 0,8 está en la nota del 2026-12-04), `agua-nucleo.md` §4 y el manifiesto. Coste frente al código actual: +13 a +15 % de subpasos en todas las profundidades; frente al planificador con margen que midieron los spikes (base del coste aceptado en ADR-0001: +17 a +28 % por paso), −20 % en lámina fina, +2 % a 0,35 m y +7 % a 1,3 m. El coste de cada subpaso en la GPU no cambia: solo cuántos hay.
- **C — `factor_cfl_2d` 0,75**: más barata, pero se queda en el límite (3,02 mm a 1,3 m; 2,32 mm en 128 × 128). No se recomienda.

**Decidido por el usuario (2026-12-12, D12): opción B** (`factor_cfl_2d` 0,7).

**Con B, archivos**: `data/water/core/core.jsonc` (valor), y en los tests `WaterTestValley.cs`, `WaterSubstepPlannerTests.cs` (cifras esperadas) y `WaterCoreDataTests.cs` (valor de los datos); se quita el `Skip` de `FlatSheetStabilityTests`. Con A: además `WaterSolverParameters.cs`, `WaterSubstepPlanner.cs`, `src/Content/WaterCoreBinding.cs` y el esquema.

## Fuera de alcance
- El resto por cara y la onda lenta de CA-01b (historia 030, D8).
- Los subpasos del canal (N₂, ADR-0020 D4).

## Archivos
- data/water/core/core.jsonc
- tests/Simulation.Tests/Water/FlatSheetStabilityTests.cs, WaterTestValley.cs, WaterSubstepPlannerTests.cs
- tests/Simulation.Tests/Content/WaterCoreDataTests.cs
- Documentos: ADR-0001 (nota), agua-nucleo §2 y §4, manifiesto de control (2026-12-12b), rendimiento.md

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en verde.
**Fallo inicial** (`dotnet test TheGrass.sln`, 2026-12-12, sin `Skip`): `UnevenSheetOnFlatGround_StaysLevel` falla en los 6 casos de lámina media y honda (32 × 32 con fondo a 0 y a 25 m, 64 × 64 a 25 m con 1,0–1,6 m y 128 × 128 a 0 m con 0,2–0,5 m) por desviación > 3 mm del nivel medio entre los pasos 30 y 60. Los 2 de lámina fina pasan (también estable con el planificador actual). Resto de la suite en verde: 6.736 pasan. El test se queda con `Skip` hasta la decisión.
**Fallo inicial con la decisión** (2026-12-12, `dotnet test TheGrass.sln --filter "FlatSheetStabilityTests|WaterCoreDataTests"`, sin `Skip`, datos aún en 0,8): 7 fallan, 57 pasan. `BaseData_Parameters_AreThoseOfTheWaterCoreDocument` espera `CflSurfaceFactor` 7/10 y lee 4/5; `UnevenSheetOnFlatGround_StaysLevel` falla en 6 casos con `Assert.InRange` (0 - 120), p. ej. 53148 en 32 × 32 con 1,0–1,6 m.

**Verde final** (2026-12-12, `dotnet test TheGrass.sln`, con D7 en el mismo árbol): Simulation 6.781 pasan, 0 fallan, 1 omitido; Presentation 1.119 pasan. Build sin warnings y `dotnet format --verify-no-changes` en verde. Sin soak (todavía no hay SimCli para cerrarlo).

**Coste del test**: el caso de 128 × 128 tarda unos 2 min en Debug (todo el test, ~4 min). Si molesta, se puede pasar a `Explicit`.

**Medida de CA-01b con B** (desviación máxima de una celda respecto al nivel medio desde el paso 120; balance 0 en todos):

| Lámina en llano (0,2–0,5 m) | Pasos | Máximo |
|---|---|---|
| 8 × 8 | 100.000 | 2,24 mm (hoy 2,7) |
| 16 × 16 | 15.000 | 2,11 mm (hoy 2,1) |
| 32 × 32 | 2.000 | 1,90 mm |
| 64 × 64 | 2.000 | 1,51 mm (con A: 1,54) |
| 128 × 128 | 1.000 | 1,61 mm |

En mapas grandes la onda queda por debajo de los ± 2 mm de D8, pero en 8 × 8 a 100.000 pasos llega a 2,24 mm: **± 2 mm no se cumple en todos los tamaños**. La tolerancia de ± 3 mm de `pruebas.md` sigue valiendo, con margen; no se cambia.

Medido con la gemela en Release, una sola máquina, con un planificador de prueba en el test (fuera de `src/`), que se borró.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED · Archivos: core.jsonc y los tests del agua
1. `FlatSheetStabilityTests` comprobaba los pasos 30–60 y CA-01b pide desde el 120 — Consecuencia: una oscilación tardía no se habría visto — Propuesta: arreglado en 4b316d2c (pasos 120–140).

## Dependencias
- Depende de: historias 003, 004 y 030.
- Desbloquea: historia 005 (y todas las que simulan agua en mapas de más de 16 × 16).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
