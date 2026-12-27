# Revisión previa de `sesion/r928-099` (herramientas 099)

Fecha: 2026-12-27 · Sesión: r931-previa-r928 · Alcance: `git diff main...sesion/r928-099` (`450464755`..`110b4f2e4`, 7 commits)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (vía corta, 2026-12-27): `25b879eae` renombra `StableHash` a `PlanHash` y `577cffe64` completa la ficha; 50/50 tests de `TerraformingPlan` según la sesión. Aprobada.

El comportamiento es correcto y no choca con la 100. Queda un hallazgo menor, un nombre, que cabe en la vía corta.

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama`: sin problemas.
- `comprobar-premisas.ps1` en el worktree de r928 (`World/Terraforming` y `Presentation/Tools`): sin hallazgos.
- `comprobar-deuda.ps1 -Rama`: ninguna EXACTA. TD-479, TD-503 y TD-511 son de CARPETA; esta rama no toca acopios ni lectores, así que su disparador no se cumple.
- Árbol de r928 limpio; `git merge-tree` con `main`, sin conflictos.
- No se ha compilado ni pasado ningún test (lo pide el encargo). El fallo inicial, el verde final y el hash son los que anota la ficha.

## Hallazgos

### m1 · menor · la clase auxiliar se llama como el hash estable del proyecto · ABIERTO
- `src/Simulation/World/Terraforming/TerraformingPlan.cs:91`: `file static class StableHash`, con `Combine` (multiplicar por 31, 32 bits).
- Ya existe `TheGrass.Simulation.Randomness.StableHash` (`src/Simulation/Randomness/StableHash.cs:7`), que es xxHash64 y está fijado por la ADR-0005 para ids, propósitos y semilla.
- Escenario: quien lea `StableHash.Combine` en este archivo, o busque los usos de `StableHash`, lo toma por el de la ADR. Y si el archivo necesita algún día `StableHash.OfText`, la clase local tapa la otra y no compila, aunque se añada el `using`.
- Arreglo: renombrarla, por ejemplo a `PlanHash` (la declaración y sus usos en las líneas 42, 45, 48, 79 y 82). Commit `refactor(...)`, sin cambio de comportamiento ni test nuevo.

## Comprobado y sin hallazgo
- **Determinismo.** La igualdad compara por elemento y el hash no usa `System.HashCode`. El `premisas-ok` de la línea 82 está justificado: llama al `GetHashCode` propio del trazo. `Dig` sigue acumulando en un `SortedDictionary` con `Math.Min`, así que el orden de los trazos no cambia las celdas (probado en los dos órdenes).
- **Trazos sin puntos.** `AsSpan()` de un array `default` da un tramo vacío: ni la igualdad ni el hash fallan, igual que antes.
- **Guardado.** `TerraformingPlan` solo se usa en la vista previa y en Presentation. `ConfirmWorkOrderCommand` lleva celdas con su cota y no cambia; tampoco su códec ni su versión.
- **Hash del estado y huella.** La huella se calcula sobre el encargo resuelto. Con un solo ancho y una sola profundidad, `Dig` recibe los mismos valores que antes. Cuadra con el `1622e6deff71784a` anotado en el día 1 12:00; no hace falta soak.
- **Evaluador.** Ancho 0, «tramo sin excavar» y «no cambia nada» van por trazo. El `checked` del fondo se conserva.
- **Dibujo.** `TrenchMarks` usa el ancho de cada trazo y `Ghost` el del último. La caché de `Of` compara planos enteros, así que un cambio de tamaño en un trazo la invalida.
- **Tests anteriores.** Solo cambia cómo construyen el plano. La aserción del `Level` del plano pasa a CA-H099-1, por trazo.
- **TDD.** `450464755` trae las firmas y los tests con todos los trazos leyendo el primero; `4ddf2ec18` lo implementa. Los fallos anotados son de aserción y su número cuadra con los tests.
- **Alcance.** Los 5 archivos de producción previstos. Sin Godot, sin valores de diseño e identificadores en inglés.
- **`ArchitectureTests`.** Añadir `TerraformingStroke` a lo que Presentation puede leer es necesario: es un campo del plano, que ya estaba permitido.

## Choque con `sesion/r922-100`
- **No chocan.** `git merge-tree` entre las dos ramas, sin conflictos, y no comparten ningún archivo. La 100 toca `PlanHistory`, `PlanStroke`, `ToolPlan` y `TrenchOptions`, y no nombra `TerraformingPlan`: tampoco veo choque al compilar (leído, no compilado).
- Las dos juntas siguen sin dar el resultado final: `Assemble` y `PlanOf` aún ponen el valor vigente a todos los trazos. Lo cierra la 100b.
- La 099 sola se comporta como hoy, así que se puede integrar sin esperar a la 100. La 100 sí espera a la 100b.

## Lo que deja a la 100b
- Tipos que encajan: `StrokeSize(WidthMm, Depth)` de la 100 pasa a `TerraformingStroke(Points, WidthMm, Level)`. `Size` es nulo solo en trazos de un punto, que `Assemble` y `TakeDrawing` ya filtran.
- `TerrainPlanController.Strokes()` devuelve solo puntos: la 100b tiene que llevar también el `Size`, y `ChunksOf` sigue con el ancho vigente (CA-H100b-7).
- El fantasma no debe usar el `Size` del trazo en curso, sino el valor vigente (CA-H100b-8). Basta con el plano que le pasa `TrenchSight`; no hace falta tocar `TrenchMarks.cs`. Siguen siendo 2 archivos de producción.

## Deuda que queda apuntada
Ninguna de esta rama.

## Para la principal
- Tras m1, basta un repaso corto del diff. La sección «Revisión de código» de la ficha está pendiente de este informe: hay que completarla al aprobar.
- **Ficha 089b, línea 22:** cita `TerraformingPlan(Fill, Area, polígonos, 0, cota)`, la forma antigua. Con la 099, la cota va en el `Level` de cada `TerraformingStroke`. Conviene corregirla al integrar.
- **Ficha 088d2, línea 21:** el ancho y el `Level` 0 del muro pasan a ser del trazo. El criterio sigue valiendo.
- **Decisión del usuario pendiente**, ya aplicada en la ficha: la unidad es el trazo, no el segmento.
