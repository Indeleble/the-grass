# Revisión previa: sesion/r531-070 (historia 070)

> **Fecha**: 2026-12-21 · **Revisor**: r532-previa-070 (Opus, solo lectura) · **Diff**: `main...sesion/r531-070` (3 commits, `cb368ac0..943bf9d4`)
> **Historia**: `production/stories/herramientas-de-trazado/historia-070-una-rama-en-arco-sale-por-la-tangente.md`

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Rama sesion/r531-070`: sin hallazgos.
- `tools/comprobar-deuda.ps1 -Rama sesion/r531-070`: EXACTA TD-478 (la que cierra esta historia) y TD-467 (`RoadPlanTopology.cs`, reutilización por trozo; la rama solo añade un campo a `EdgeOf`, el disparador no se cumple). Las CARPETA (TD-481, 493-495, 498, 499, 501, 502, 526, 529) no tocan lo cambiado; TD-495 es la razón de la regla de `InnerPointsOf` y sigue abierta igual.
- Batería: último registro `production/informes/baterias/2026-12-19-bateria-b.md` (PASS, anterior a la rama); la ficha cita la batería rápida en verde (Simulation 8929, Presentation 2039) y las lentas de `Roads`. No se ha ejecutado `dotnet` (sesión de solo lectura).

## Lo comprobado sin defecto
- **TDD**: `cb368ac0 test(...)` antes de `70978ed4 feat(...)`. El fallo inicial anota aserciones (`Assert.Null … overlap`, `Assert.Single`, `Expected: 34 Actual: 28`), no «no compila».
- **CA-H070-1..3**: cada uno con test; el test de la 061 que fijaba el `overlap` pasa a `…_IsBuildable` con los dos casos (2 m/10 m, 2,5 m/40 m). CA-H070-4: evaluador y malla leen la misma rama de `PlanJunctionSet.BranchesAt`; el test lo fija contra una rama en arco hecha a mano (±3 mm).
- **Nombre y lógica**: la rama ya no es un punto de la primera cuerda sino el arco (o la línea) más largo que siguen los vértices, y `BranchAxis.HeadingOf` saca de él la tangente (`Tangent.AtEndOf`): «sale por la tangente» es correcto.
- **Criterio de parada** (`AxisBranch.cs:24`): para en el primer vértice que no encaja o en el primer punto del trazo de `InnerPointsOf` (puede acabar en él, no pasarlo). `along` monótono más `Holds` impiden saltar la vuelta del arco; `SagittaThrough` rechaza más de media circunferencia.
- **Uniones existentes**: una rama de dos vértices (recta o pieza corta) no entra en el bucle y queda igual (`axis[1]`); las curvas de la tira (`AddBend`) no cambian. Cambia, a propósito, un tramo de la red partido de un arco (TD-495) y una línea con un punto que no gira: pasan a leerse como un arco o una línea larga.
- **Tira** (`RoadPlanPieces.cs:440-474`): el anillo une el punto de corte con el primer vértice interior que queda fuera de la plataforma; no deja huecos (el borde de corte es el mismo que el de la plataforma). Una diferencia de longitudes de menos de 1 mm entre el eje del plano y el de la rama, que se vuelve a muestrear, solo puede dejar o quitar un vértice pegado al corte: es invisible y no abre el anillo. No es defecto.
- **Tolerancia de 3 mm** (`AxisBranch.cs:16`): valor técnico con su comentario, válido para vértices de un mismo muestreo (ver M1 para los que no lo son).
- **Determinismo**: `HashSet`/`Dictionary` solo para consultar; `double` con `DetMath.Sqrt` y `GeoRound`; sin `HashCode`.
- **Hash del día 1**: la ficha lo dice bien: la partida base no emite `BuildRoad` y SimCli da `b8dd4e089ab7259d`.
- **Decisiones `[PREGUNTA: aplicada la recomendada]`**: las tres son razonables. Encaja con `project_curvas_automaticas_decision`: con nodos al principio y al final de cada curva, cada arco va de un nodo a otro y la rama lo toma entero. Sin contradicción.
- **CA visual**: la captura queda pendiente para el usuario (decisión 4); no se da por hecha.

## Hallazgos

### M1 (medio): una rama que empieza en un cruce a mitad de un arco se queda en dos cuerdas
`AxisBranch.cs:16` y `:24-31`, con `RoadPlanTopology.cs:371` (`Crossing`). Un nodo de cruce (o una T sobre el interior de un arco) cae donde se cortan dos **cuerdas**, no sobre el arco: puede quedar hasta 10 mm dentro (`ArcSampling.ToleranceMm = 10`). `ArcThrough` ajusta el arco por el nodo, el vértice del medio y el último, y exige que todos queden a 3 mm o menos. Con el nodo a mitad de una cuerda (10 mm fuera), el primer vértice intermedio que no es el del medio se separa unos 5 mm del arco ajustado ya con cuatro vértices: por ejemplo, en el arco de 2,5 m sobre 40 m (cuerdas de unos 2,5 m), el vértice 1 se separa unos 5,3 mm. Así que `Of` corta en `end = 2`.
- **Escenario**: una recta del plano cruza por el medio el arco de 2 m sobre 10 m (cuerdas de unos 0,76 m). Las cuatro ramas del cruce son arcos de unos 1,1 m, todavía más cortos que el núcleo de una unión de cuatro: vuelve el `overlap` de TD-478, justo en el caso que la propia ficha señalaba como riesgo, y no hay test que lo cubra.
- **Arreglo propuesto**: (1) un test con un cruce a mitad del arco de 2 m sobre 10 m, construible, con la rama hasta el final del arco o del trozo; (2) no exigir el ajuste en el vértice 0 cuando el nodo no es un vértice del muestreo, o admitir para él la tolerancia de cuerda de `ArcSampling` (el valor no se copia: se lee de allí o se comenta el porqué). El mismo caso, al revés, pasa en el extremo lejano: la rama hacia un cruce se queda una cuerda corta (solo afecta al largo).

### m1 (menor): el comentario de la clase dice «del eje solo»
`AxisBranch.cs:10`: «It is read off the sampled axis alone», pero `Of` recibe además los puntos del trazo (`strokePoints`), que deciden dónde para. Escenario: quien lea el comentario puede creer que una rama no depende del trazo y quitar `InnerPointsOf`; ya pasó con TD-495, cuyos dos tests rompió la primera versión. Arreglo: «read off the sampled axis, stopped at the points of its stroke».

## Veredicto
Veredicto: CON DEFECTOS
Hallazgos abiertos: 2

Orden de arreglo: M1 con su test antes (TDD); m1 en un commit aparte. Después, repaso solo de lo cambiado.
