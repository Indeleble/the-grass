# Revisión de criterios: 052a, 052b, 061, 063 y 065 (r507)

> Sesión r507-fichas-criterios (Opus, como `qa-tester`, sin compilar) · 2026-12-20 · Contra `main` en `aa0c4b7d`. La 066 y la 067 (rama r505, sin integrar) no se citan como integradas.

## Comunes
- **Hash del día 1**: la 052a y la 052b citaban `f0111ffd7b28c296`, que es el de `baseline-s1-d30.json:22`. El vigente es `b8dd4e089ab7259d` (`sesiones.md`, previas r491 y r503). Corregido.
- **Orden nuevo**: 066 → 067 → 065 → 061. La 061 y la 065 comparten `RoadPlanEvaluator.cs`, y la 061 necesita la 066 (`PlanCrossings`). `[PREGUNTA aplicada]`: la 065 primero, porque es el defecto que ve el usuario.
- Sin ciclos: 052a → 052b; 062 → 063; 066 → 067 → 065 → 061.

## 052a (4 archivos, sin cambios)
- Criterios con entradas en metros y cifras a mano: secuencia de 7 ediciones, contador = 10 piezas en la T cercana y 1 en la lejana, tres planos para el hash de I7.
- El modelo de pieza real es `Strip`/`Junction`/`Bend`/`Footbridge` con `Index`: un nodo de 2 ramas da `Bend` y un extremo libre no da pieza. El texto anterior hablaba de «plataforma o extremo libre».
- «Iguales» se compara en `Mm2`, no por índice de vértice.
- **CA-H052a-7 nuevo**: piezas por trozo y borde sin recalcular. Lo exigía la 052b («los mismos resultados que la red del estado») y la 052a no lo daba.
- CA-H052-5: no regresión (`WriteState` no escribe piezas).
- **Dudoso**: el constructor público sin reglas lo usan 10 archivos de test. `[PREGUNTA aplicada]`: se conserva, con una propiedad `HasPieces`; pedir piezas lanza.
- CA-H052-3 sale a mano de la definición de la 052. Si la implementación da otra cifra, la sesión para.

## 052b (3 archivos)
- Tests con entradas concretas: tramo a caballo de x = 64 y la T de CA-H052a-7.
- «Misma referencia sin cambios» y el hash: no regresión (`RoadNetworkPublisher.cs:42-49`).
- `[PREGUNTA aplicada]`: si la red no tiene piezas, se publican vacías.

## 061 (2 a 4 archivos; antes 4)
- **Premisa falsa (CA-H061-3, TD-478)**: el límite y la malla ya usan la misma primera cuerda (`RoadPlanJunctions.cs:243-258` y `JunctionBuilder.cs:733-750`, `SagittaMm = 0`). Pasa a no regresión.
  - `[PREGUNTA aplicada]`: TD-478 se cierra como «no se da». Una salida por la tangente sería otra historia (M), solo si el usuario la pide.
  - **Para la principal**: actualizar TD-478 en `deuda-tecnica.md:484`.
- CA-H061-5 (TD-468): `PlanCrossings` y `PlanOverlaps` ya lo cubren según el código. Pasa a no regresión: si pasa, TD-468 se cierra.
- CA-H061-1 y CA-H061-2: con entradas concretas (la C-A-B-E de la previa; S, P, Q a 1,5 m) y la aserción que falla hoy.
- **Dudoso**: si el evaluador deja confirmar el plano C-A-B-E. Previsto: probar sobre `RoadPlanRamps.Over`.
- Título: «Tres detalles» pasa a «Detalles» (ahora son 4 asuntos).

## 063 (5 archivos; antes «3-4 a recontar»)
- Falta `PlanDrawing.cs`: usa `PreviewWorker.Shared` en un campo (`:50`). `RoadPlanController.cs` no cambia. Son 5, el tope.
- Líneas corregidas: `:179` y `:198`, no `:181` y `:183`.
- Las causas de CA-3 están comprobadas: `Post` lanza tras `Dispose`, y `IsCalculating` se queda en verdadero si la cola se vacía.
- CA-4 tiene una aserción observable: `token.WaitHandle` lanza `ObjectDisposedException`.
- CA-5: test xUnit con `IsAlive`. El recuento de hilos en el juego queda pendiente del usuario.
- CA-1 sin test (Godot): se comprueba con un Grep en la revisión.

## 065 (4 archivos + 2 de idioma)
- **Premisa falsa 1**: la U no sirve. Tras la 039 (arcos de 3 m), las patas a 3 m no caben y, a 6 m o más, no se solapan (2R > ancho). Se sustituye por el triángulo de `caminosmal4` y un lazo casi cerrado, con cifras a mano.
  - Que el triángulo sea una sola tira (sin `Bend`) es justo lo que confirma el diagnóstico. El test lo comprueba primero.
- **Premisa falsa 2**: `RoadPlanLimits` no ve piezas y el evaluador no llama a `RoadPlanPieces`. `[PREGUNTA aplicada]`: la detección va en `PlanOverlaps` (`RoadPlanEvaluator.cs`), con un test que cruza las dos detecciones.
  - Archivos: entran `RoadPlanEvaluator.cs` y `RoadPlanReasons.cs`; salen `RoadPlanLimits.cs` y `PlanMarkModel.cs`, que ya convierte la excepción en `PiecesFailure` (`:257-269`).
- **Contradicción interna corregida**: CA-1 pedía `AssertNoEdgesMeet`, que mira entre piezas, mientras la decisión aplicada acepta el solape doble. Ahora pide un ayudante por contorno.
- CA-3: las dos entradas ya se rechazan hoy por `node_spacing`. La aserción es que aparezca la razón nueva.
- CA-2: aserción exacta: menos de `n − 2` triángulos implica excepción.
- **Dudoso**: la geometría exacta tras `StraightStroke.Round` no está ejecutada. La ficha manda parar si no sale una sola tira.

## Duplicados y contradicciones entre fichas
- La 065 CA-4 y la 067 CA-3 ya se remiten entre sí.
- La 061 CA-5 (dos tramos del plano) y la 066 (un trazo consigo mismo) no se pisan.
- No quedan contradicciones abiertas.

Veredicto: las cinco fichas quedan `Lista`. Para la principal: TD-478 y TD-468 (según el resultado de la 061), y la tabla de la épica con el orden 065 → 061.
