---
titulo: Revisión previa de sesion/r617-preparar (fichas 079, 081, 081a, 081b, 082)
sistema: herramientas-de-trazado
estado: borrador
fecha: 2026-12-22
relacionados: [production/stories/herramientas-de-trazado/historia-079-el-plano-manda-un-tramo-por-cada-par-de-nodos.md, production/stories/herramientas-de-trazado/historia-081a-intro-y-segundo-clic-confirman.md, production/stories/herramientas-de-trazado/historia-081b-volver-con-esc-y-clic-derecho-en-el-valle.md, production/stories/herramientas-de-trazado/historia-082-los-planos-que-se-cruzan-se-dibujan-enteros.md]
---

# Revisión previa: sesion/r617-preparar

Revisor: r619-previa-fichas (solo lectura, sin dotnet). Diff `main...sesion/r617-preparar`: 5 fichas, sin código.

## Comprobado
- **Causa de la 082:** correcta. `AxisSelfOverlap.cs:51` da `nearer = −1` con el vértice sobre la cuerda; `IsNearer` compara `squared < distance²` (`:69`), así que con 1 mm de margen la cuerda propia del vértice (`:55`, termina en el propio punto) siempre «está más cerca» y descarta el par. `SectionResolver.cs:190-191` excluye los cruces en un vértice; `RoadPlanEndJoins.cs:36` (`other != index`). Las líneas citadas de `RoadPlanAssembler`, `RoadPlanEvaluator:312-315`, `RoadPlanPieces:297-314` y `SectionEnds:116-158` cuadran.
- **Recuentos:** 079 = 4, 081a = 5, 081b = 4, 082 = 1 (≤ 5). Las referencias de la 081a/b existen: `RoadToolNode.cs:229`, `RoadToolInput.cs:53`, `RoadMagnet.cs:169,209`, `RoadScenarioRunner.cs:205-207` (simula Intro), `ToolSelector.cs:113-121` (`undoesPoints: escape`). Hallazgo de r617 confirmado: nadie llama a `ToolSelector.Back` ni maneja `Key.Escape` en `src/` (solo `KeyCodeMap.cs:16`).
- **Regla 4 y 2b (e403722c):** 081a-1/2/4 y 081b-1/2/3 dicen lo mismo que `especificacion.md:177`, `:232` y `:108-114` (clic derecho hasta el paso 3; en arrastre no hace nada).

## Hallazgos

1. **Medio — 082, CA-H082-2 contradice la especificación.** `especificacion.md:524`: «Si el trazo libre se cruza consigo mismo: se crea un nodo X». La ficha convierte el cruce exacto por un vértice en `self_overlap` (No construible), consagrando la recomendada aplicada de `SectionResolver.cs:171-172` en vez de lo que dice la regla. Escenario: trazo en Z cuyo tercer tramo pasa exactamente por un vértice del primero → la spec pide nodo X; la 082 lo rechaza. Arreglo: CA-2 pide el nodo X (quitar la excepción de `IsWithinBoth` para el vértice interior, `SectionResolver.cs` como segundo archivo) o se marca `[PREGUNTA]` para el usuario y CA-2 se aparta hasta que responda.
2. **Medio — 082, el arreglo propuesto no cubre la pieza cerrada.** Con «un vértice sobre una cuerda no vecina a ≤ 1 mm es contacto, sin mirar más», una pieza cerrada (primer vértice = último, nodo único; `RoadPlanTopology.cs:192`) da par (último vértice, cuerda 0, `along = 0`) y también (vértice 0, cuerda n−2). El evaluador no lo nota (`min_ring` tapa `SelfOverlap`, `RoadPlanEvaluator.cs:305`), pero `CutWhereItPassesBesideItself` (`RoadPlanPieces.cs:304`) sí corta y cambia lo que se dibuja. Arreglo: CA-H082-4 añade un lazo cerrado sobre su propio inicio (min_ring) y dice qué se espera; la regla de contacto excluye el vértice que coincide con un extremo de la cuerda cuando es el mismo punto del eje cerrado.
3. **Menor — 079, la capa.** Toca `SectionEnds.cs` (Simulation, regla de uniones) y sigue «Capa: Presentación»; la 082 sí se pasó a Núcleo por lo mismo. Por la regla de especialistas, criterios de núcleo pasan `qa-tester` antes de `Lista`. Arreglo: capa «Presentación y Núcleo (CA-7b)» y anotar si CA-7b necesita esa pasada.
4. **Menor — 081a, falta un caso de la regla 4.** `especificacion.md:177` excluye también el clic que «completa un gesto armado (regla 2c)»; CA-H081a-3 solo cubre el doble clic. Arreglo: añadirlo a CA-3 o a «Fuera de alcance» con la historia del gesto (048).

## Sin hallazgo
- CA-H079-7b y 7c son comprobables y coherentes con la regla 11 (P3, `:251`); 7c deja el aviso nuevo como `[PREGUNTA]`, bien.
- Las [PREGUNTA] al usuario (pregunta 1-3 del informe de r617) no cuentan.

## Repaso (2026-12-22, commit `2a5a6ed3`)
Repasado solo ese commit (079, 081a, 082; sin código).
- **M1 cerrado:** CA-H082-2 pide el nodo X por el vértice interior (`especificacion.md:524`), retira la recomendada de `SectionResolver.cs:171-172`, distingue el cruce del simple contacto (que sigue en CA-1) y añade el archivo (producción: 2, ≤ 5).
- **M2 cerrado:** CA-H082-4 añade el lazo cerrado sobre su inicio con la exclusión en el eje cerrado y un test que fija `min_ring` sin corte.
- **m3 cerrado:** 079 pasa a «Presentación y Núcleo» y exige `qa-tester` para CA-7b antes de repartirla.
- **m4 cerrado:** CA-H081a-3 recoge el gesto armado (regla 2c) y remite a la 048 si no hay caso hoy.
- Extra correcto: la 082 espera a la 078 por `AxisSelfOverlap.cs`; y la `[PREGUNTA]` aplicada del imán desactivado en 081a-2 está marcada.

Veredicto: APROBADA
Hallazgos abiertos: 0
