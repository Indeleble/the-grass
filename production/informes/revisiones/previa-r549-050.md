---
titulo: Revisión previa de la rama sesion/r549-050 (historia 050)
sistema: interfaz/herramientas-de-trazado
estado: borrador
fecha: 2026-12-21
relacionados:
  - production/stories/herramientas-de-trazado/historia-050-el-plano-guarda-arcos-y-anclas.md
  - production/stories/herramientas-de-trazado/historia-043-iman-punto-resuelto-y-anclas.md
---

# Previa de r549 (historia 050): el plano guarda arcos y anclas

Revisor: r551-previa-050 (Opus, solo lectura). Diff `main...sesion/r549-050` (3 commits, `4596d47b..97bf2d74`).

## Paso 1: filtro sin modelo
- `tools/comprobar-premisas.ps1 -Rama sesion/r549-050`: sin hallazgos.
- `tools/comprobar-deuda.ps1 -Rama sesion/r549-050`: la rama no toca deuda abierta.
- Batería: no se ejecuta (solo lectura). Último registro completo `2026-12-19-bateria-b.md` (PASS, anterior a la rama); la ficha da la rápida en verde en `c34d0dff` (Presentation 2064, Simulation 8942) y la lenta de `Tools` 4/4.

## Paso 2: revisión
- **Archivos**: los 5 de producción declarados (`PlanStroke`, `ToolPlan`, `PlanHistory`, `PlanConfirmation`, `RoadPlanAssembler`) y 1 test nuevo. Solo `Presentation/Tools`, sin Godot ni valores de diseño nuevos.
- **TDD**: `test(...)` `4596d47b` antes que `feat(...)` `c34d0dff`. Las firmas compilan con `NotImplementedException`. Hay 3 de 23 casos que fallan por aserción: `AStrokeOfPointsAlone_…` da `Anchor[] []`, que es la aserción que pide CA-H050-2 («el trazo terminado no tiene anclas»), `ARoundedStraightStroke_…` y `AnArcOverHalfATurn_…`. Los otros 20 fallan por la excepción. Cumple la práctica 7, porque se anota la aserción y no es un «no compila».
- **CA → test**: CA-1 a CA-6 tienen cada uno su test (lista en la ficha, comprobada contra `PlanArcsAndAnchorsTests.cs`). CU-03 se comprueba con 10 m y 5,5 m, por dentro y por fuera (`:207-230`).
- **Regresión de los trazos de solo puntos**: `PlanStroke(points)` da anclas `default` y rectas (`PlanStroke.cs:30-35`). `StrokesSeen` da lo mismo que antes para un trazo sin arcos (`PlanConfirmation.cs:160`). `Rounded` deja el modo `Straight`, el mismo redondeo y los mismos `Adjusted`, y las anclas valen `default` (`RoadPlanAssembler.cs:69-88`). Los tests de `ToolPlanTests` y `PlanConfirmationTests` siguen en verde (ficha).
- **Deshacer, rehacer y retroceder por clic**:
  - Un arco es un `PointPlaced` con su `PlanSpan`, así que vale un paso.
  - `RemoveLast` quita el tramo solo si queda uno por cada punto restante (`PlanStroke.cs:91-99`), y un primer punto no deja tramo huérfano.
  - `StrokeReopened` guarda el índice y la referencia (`PlanHistory.cs:23-36`). He seguido a mano estos casos y todos vuelven al estado exacto: reabrir A, cerrar, reabrir B y deshacer tres veces; reabrir y después un `PlanReturned` (`Insert` en un índice ≤ `Count`, porque los planos devueltos se añaden al final); deshacer el cierre de un trazo reabierto sin puntos nuevos y retroceder un punto (encuentra `StrokeReopened`, `:94-95`).
- **`Reopen` con un trazo en curso**: lanza `InvalidOperationException` (`ToolPlan.cs:103-106`). No deja hueco: la excepción salta antes de `Do`, así que ni cambia el plano ni sube la versión. Unir el trazo en curso al extremo de otro es la 069 (decisión 4), y el imán (043) tiene que distinguir los dos casos antes de llamar.
- **Inmutabilidad y determinismo**:
  - `PlanStroke` copia sus colecciones, que son de solo lectura, y valida los recuentos (`:40-50`).
  - Se compara por referencia, como antes y como está documentado. `PlanSpan` es un `record struct` y se compara por valor.
  - No hay hash ni orden de diccionario que salga del método. El `Dictionary` de `Rounded` solo se consulta.
- **`PlaceArc`**:
  - Primero comprueba el espaciado con el fin ya redondeado, así que la cuerda mide ≥ `min_node_spacing_m` y no hay arco degenerado. Después comprueba que la flecha no pase de media cuerda (`ArcSampling.ChordCount`): la media vuelta exacta se acepta y por encima lanza `ArgumentOutOfRangeException`.
  - El signo indica el lado. Con flecha 0 queda una recta, coherente con `IsArc`.
  - No comprueba el radio mínimo. Es correcto: lo resuelve la herramienta (051) con la marca `IsAdjusted`, y el evaluador lo valida.
- **Las cuatro decisiones `[PREGUNTA: aplicada la recomendada]`**: son razonables y ninguna contradice `pruebas.md` en lo que la 050 produce hoy. Matiz en la 2, abajo.
- **Menor aceptado por la sesión (trazo cerrado, `TryAdd` por posición)**: es real, pero no tiene consecuencia. Si el inicio y el final están en la misma posición, la misma red y el mismo punto dan la misma ancla (CA-H043-7), así que el final hereda la que le tocaba. No es un hallazgo.

## Hallazgos
Ninguno serio, medio ni menor en el código de la rama.

## Notas para otras historias (no son defectos de la 050; las anota la principal)
1. **Un quiebro enganchado a un nodo se pierde al redondear (aviso de la sesión, decisión 3)**:
   - Escenario (con la 043): en un trazo recto, un clic intermedio enganchado al nodo N de la red. `StraightStroke.Round` sustituye ese quiebro por un arco con dos puntos de tangencia, y su ancla desaparece (`RoadPlanAssembler.cs:79-83`). El camino pasa junto a N sin unirse a él, y sin ningún aviso, lo que choca con CU-04 y CU-07.
   - Por qué no es de la 050: hoy no llega ninguna ancla real y el redondeo es de la 039. Además, la regla depende de la decisión de curvas del 2026-12-21: dos nodos por curva generada y la menor curva.
   - Propuesta: añadir un criterio a la **043** (junto a CA-H043-5). «Un punto intermedio con ancla parte el trazo, o no se redondea: el plano se une a ese nodo o tramo; test con un quiebro de 90° enganchado a un nodo.» Anotarlo también en `hallazgos-abiertos.md` como nota con destino la 043, para que no se pierda.
2. **Decisión 2 frente a I6 (`pruebas.md:293`)**:
   - En un trazo con algún arco, `AsPlaced` manda tal cual los quiebros entre rectas, y también la unión no tangente entre una recta y un arco (`RoadPlanAssembler.cs:57-66`). I6 exige que todo quiebro se redondee con el radio mínimo.
   - Hoy no hay consecuencia, porque nadie llama a `PlaceArc`. La 051 será la primera.
   - Propuesta: un criterio en la **051**: «el trazo en modo curva no deja quiebros sin redondear (I6): la herramienta redondea o marca ajustado antes de colocar; test de recta–arco–quiebro–recta». Si no, el ensamblador tendrá que redondear también esos quiebros, y eso es un cambio de la 051, no de esta rama.

Veredicto: APROBADA
Hallazgos abiertos: 0
