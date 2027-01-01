# Revisión previa: r946-089a (evaluador del relleno por área)

> Sesión revisora: `r948-previa-r946` (solo lectura, distinta de la que escribió el código) · 2026-12-27
> Diff: `main...sesion/r946-089a`, `6eff37d22`..`b3107ff53` (5 commits, 5 archivos; producción 2)
> Sin compilar ni pasar tests, por encargo: todo sale de leer el código. El verde es el que declara la ficha.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (vía corta, 2026-12-27): `94d13bec3` cierra los dos; 120 tests de `Simulation` y 24 de `CostTexts` según la sesión. Aprobada.

La regla del relleno está bien. Lo que falla es la decisión de la piedra, que describe algo que el código no hace, y unos literales duplicados. Los dos arreglos son pequeños.

## Hallazgos

### 1. [menor, ABIERTO] La condición de la piedra no hace nada, y su comentario y la decisión 4 son falsos
`src/Simulation/World/Terraforming/TerraformingPlanEvaluator.cs:129-133`.
- «A trench always says its stone, none included»: no. `PlanEvaluation.AddCost` descarta las cantidades 0 («adding nothing leaves no trace»). Una zanja sin roca no lista piedra, ni antes ni ahora.
- «a fill only if its batters cut any»: nunca cortan. `Raise` solo deja celdas que suben; `Batters.GrowFrom` hace cada talud del signo de su borde; `StandingWalls.Bank` (`WallSupport.cs:154`) limita la cota, pero nunca por debajo del terreno actual. La roca de un relleno es siempre 0.
- Consecuencia: con o sin el `if`, el resultado es el mismo. No hay error a la vista, pero quien siga la decisión escrita (089b, 088d) contará con un «piedra: 0» que no existe.
- Arreglo: volver a `result.AddCost(StoneCost, volumes.Rock.CubicCentimetres);` sin condición ni comentario, y quitar de la ficha la tercera decisión propia (no hay nada que preguntar al usuario). No cambia el comportamiento: commit `refactor(...)`, sin test nuevo.

### 2. [menor, ABIERTO, deuda en un archivo tocado] Dos literales de coste con constante ya existente
`src/Presentation/Tools/CostTexts.cs:25-26`: `"road_work"` y `"road_wood"` repiten `RoadPlanCosts.Work` (`RoadPlanSurface.cs:17`) y `FootbridgePlan.WoodCost` (`FootbridgePlan.cs:25`), las dos públicas. La rama arregla justo ese defecto dos líneas más abajo (`FillCost`).
- Escenario: si cambia uno de esos ids, el panel pasa al texto genérico `tools.summary.cost.other` sin error de compilación.
- Arreglo: usar las constantes. Los dos tipos no están en la lista de `ArchitectureTests.cs`; si la prueba los rechaza, se añaden con su comentario (son solo ids).

## Las cuatro decisiones aplicadas
1. **Tierra necesaria en una sola cifra** (`terraforming_fill`): correcta. La regla 8 de terraformación dice que la tierra que llegará no se conoce al validar. Incluye los taludes, porque suma las celdas de los tramos. Se aparta de la letra de la regla 5 de la interfaz («por sustrato»): sigue como `[PREGUNTA]` para el usuario.
2. **En una celda compartida gana la cota más alta**: correcta. No depende del orden de los polígonos (test en los dos órdenes) y es simétrica a la zanja.
3. **Sin aviso de las celdas que ya están a la cota**: correcta. La regla 19 solo define «tramo sin excavar» para el modo lineal.
4. **Piedra solo si los taludes cortan roca**: sin efecto y mal descrita (hallazgo 1).

## ¿Es cierto que el hash de la partida no cambia?
Sí, por lectura del código:
- La rama no toca `data/`, `src/ModApi`, `src/Content` ni `tools/`.
- El evaluador se crea en un solo sitio de producción, `SessionRoads.PlanningOf`, para `RoadPlanning`, que usa la vista. Ningún proceso, manejador de comandos ni estado con hash lo llama, y SimCli tampoco.
- La zanja da las mismas celdas, partes y costes, y por tanto las mismas huellas: `Dig` solo cambia de tipo devuelto, y el `if` de la piedra no altera nada.
- La ficha dice que no se pasó el hash. `sesiones.md` lo pide, con las lentas de `SimCli` y `Session`, cuando cambia `src/Simulation`. No lo cuento como hallazgo porque el cambio no puede alterarlo, pero **no está medido**: lo confirma la batería completa de la principal.

## Lo revisado sin defecto
- **Criterios:** los nueve tienen test o cobertura citada, y las aserciones comprueban lo que dice cada criterio.
- **Contornos degenerados:** menos de 3 vértices no llega a `ShapeCells` (que lanzaría); `default` da un `Span` vacío; fuera del mapa se recorta.
- **Determinismo:** `SortedDictionary` por celda, aritmética entera, sin azar ni reloj. `Evaluate` y `CommandOf` resuelven las celdas con la misma función.
- **TDD:** `test` (`6eff37d22`, con una firma que devuelve un plano vacío) va antes que `feat` (`d43720a59`), y el fallo inicial cita aserciones. El `feat` corrige el orden de dos costes esperados: `Costs` va en orden ordinal, así que era un error del test.
- **Arquitectura:** sin Godot en `Simulation`, sin valores de diseño nuevos; `FillCost` está en un tipo ya permitido a la presentación.

## Descartado
- **`NotSupportedException` en las demás acciones y formas:** lo pide la ficha, tiene test, y la herramienta solo arma zanjas (`TerrainPlanController.cs:169-170`). El muro libre lo abre la 088d.
- **Líneas de más de 120 caracteres** tras el cambio de nombres (`:172`, `:176`, `:205`): `.editorconfig` no fija máximo y el archivo ya tenía otras.

## Para la principal
- **088d:** la ficha de la 089a le deja el literal `terraforming_wall:` de `CostTexts.cs:37`, pero la 088d no lo recoge en sus criterios. Hoy no se puede cerrar bien porque ningún evaluador da ese coste. Falta añadirle: «el prefijo es una constante del evaluador y `CostTexts` la usa».
- **Épica:** la fila de la 089a sigue en `Lista`.

## Para pasar a APROBADA
Arreglar 1 y 2 en la rama. Caben en la vía corta (menos de 20 líneas, sin cambio de comportamiento ni de datos): bastan los tests de `TerraformingPlanEvaluatorTests`, `CostTextsTests` y `ArchitectureTests`, y el repaso corto de la principal.
