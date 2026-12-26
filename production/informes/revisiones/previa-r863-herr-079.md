# Revisión previa: r863-herr-079 (`main...sesion/r863-herr-079`, `05ae099d`)

> **Fecha**: 2026-12-26 · **Sesión**: r868 (solo lectura, sin compilar ni subagentes) · **Pasadas**: 1.ª completa
> **Historias**: herramientas 079b-5 (el trozo que sale de una unión no se reutiliza) y ficha de la 079 (recuento y bloqueo)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 1

La deuda es H3. H1 es una regresión de la rama y H2 un hueco de sus tests.

## Filtro sin modelo (worktree de la rama)
- `comprobar-premisas.ps1` sin hallazgos; `comprobar-historia.ps1 -Rama`, 2 historias sin problemas; `validar-docs.ps1`, 0 errores y 0 avisos.
- `comprobar-deuda.ps1`: EXACTAS TD-467 (historia 075) y TD-497 (historia 090), ambas de esfuerzo M y con historia.
- El test va antes que la implementación (`84354e32`, `60966908`). No he pasado tests ni build: la ficha da 12.691 rápidas y 0 fallos.

## Hallazgos

### H1 · medio · abierto: un trazo que sale de la unión y sigue junto al camino ya no lo reutiliza, y se rechaza
`src/Simulation/Roads/RoadPlanTopology.cs:311-312` y `:319-341`. `IsABranchOf` solo mira el ángulo con que el trozo **sale** del nodo. Si después se pone paralelo a menos de `s`, va a lo largo del camino y la regla 11 (`especificacion.md:257`) manda reutilizarlo.

Lo he ejecutado con los ensamblados Debug ya compilados, por reflexión: los de la rama (15:54, con este código de `src/`) y los de `main` de las 10:51, con el `FindReused` anterior. Camino R y trazo de 1,5 m, radio de 3 m, desde X en mitad de R:

| Trazo | Antes | Rama |
|---|---|---|
| Un tramo: 2,2 m a 35°, arco de 35°, 20 m paralelos a unos 1,8 m | `Adjusted`, `reused_road`; se aplica | `NotBuildable`, `overlap` |
| Un tramo: 1,5 m a 45°, arco de 45°, 20 m paralelos a unos 1,9 m | `Adjusted`, `reused_road`; se aplica | `NotBuildable`, `overlap` |
| Un tramo: 0,7 m a 35°, arco, 12 m paralelos a unos 0,9 m, y sale a 5° | `Adjusted`, `reused_road`; se aplica | `NotBuildable`, `overlap` |
| Dos tramos: 3,7 m a 25° hasta N; arco de 25° y 18 m paralelos | los dos `reused_road`; se aplica | `overlap` y `reused_road`; se rechaza |
| Dos tramos: 3,1 m a 30° hasta N; arco de 30° y 18 m paralelos | los dos `reused_road`; se aplica | `overlap` y `reused_road`; se rechaza |

- La ficha dice «Es el criterio de CA-H075-0, adelantado» (`historia-079b-5:20`), pero no lo es. CA-H075-0 reutiliza el tramo si **contiene una cuerda** con ángulo menor que el mínimo.
- La forma de dos tramos es la que mandará la 079. X→N se separa como rama y N→M sigue tomándose por R, así que X→N queda como cabo suelto.
- No se corrompe el estado: el plano sale en rojo. La 075 no lo cubre a tiempo, porque espera a la 079.

**Arreglo propuesto**, en el mismo archivo y con test antes:
1. Un trozo solo es rama si ninguna de sus cuerdas va con R por debajo del ángulo mínimo (el criterio de CA-H075-0). Cubre los casos de un tramo y quizá haga innecesaria la excepción de «los dos extremos en el camino».
2. Para los de dos tramos, mirar también los trozos que lo continúan por nodos nuevos: es rama si la cadena llega a separarse `s` o más de R antes de ir paralela.
3. Tests: las cinco filas de la tabla. Los casos a 2,7 y 3 m de CA-H079b5-1 y 2 deben seguir en verde.

### H2 · menor · abierto: CA-H079b5-4 se marca cumplido sin comprobar la segunda mitad
`tests/Simulation.Tests/Roads/CurveNodeBesideACrossingTests.cs:212`. El criterio pide que por debajo del ángulo mínimo «la clase y los motivos» sean los de hoy, y el test solo mira que esté `reused_road`. Un motivo de más, como `overlap`, pasaría. Falta comparar la clase y el conjunto exacto de motivos.

### H3 · menor · abierto: la ficha de la 079 se recuenta contra `07349c36`, pero describe código que ya no existe
`historia-079-el-plano-manda-un-tramo-por-cada-par-de-nodos.md`:
- `:26` y `:28` (CA-7b) citan `SectionEnds.Resolve`, `EndOf` y `withThePlan: false`, que la 074 quitó. El caso (d) y la regla de los dos modos hay que redactarlos con `Propose`, `OnThePlan` y `PlanEndGroups`.
- `:57` pide comprobar, al empezar, que el nodo del plano no entra en los grupos de `PlanEndGroups`. El recuento no dice si se hizo.
- `:50` conserva la lista antigua de archivos, que contradice la nueva (`PlanGhost.cs` y `RoadPlanController.cs`). Conviene borrarla.
- `:77` da el hash `b8dd4e089ab7259d`; el vigente es `1622e6deff71784a` (`baseline-s1-d10.json`).

## Recuento de la 079: correcto, 6 archivos hoy y 4 con la 041
- **`RoadPlanAssembler.cs`**: sí. La separación ya llega en `StraightStrokeLimits.Junctions.MinNodeSpacingMm`, por `StrokeLimitsOf(0)`, tanto en `PlanCut.AssemblerOf` como en `RoadPlanController.cs:177`. `PlanGhost.cs` y `RoadPlanController.cs` no cambian.
- **`SectionEnds.cs` y `RoadPlanJunctions.cs`**: sí. `TangentBranch` es privado y CA-7b necesita la misma tangente.
- **`FittedPlan.cs`**: sí. `Of` exige que el último tramo empiece en un clic, e `IsASideOf` que los dos extremos lo sean.
- **`PlanMarkModel.cs` y `PlanMarkBuilder.cs`**: sí. `MarkOf` recibe el número de marca y lee `evaluation.Parts` con él, que va por tramo.
- **`PlanEndGroups.cs`**: por lectura no hace falta tocarlo. Un nodo del plano puede conservar su `JoinedEnd` y prescindir de `Network` e `Interior`; el grupo toma entonces el punto dibujado.
- CA-H079-10 puede añadir `RoadPlanTopology.cs`: serían 5, dentro del límite.

## Hacer antes la 041: de acuerdo
- Está `Lista`, con 5 archivos y sus dependencias (039 y 040) hechas. No depende de la 079, así que no hay ciclo.
- Arregla un defecto que ya se da hoy: un trazo con un punto enganchado se manda en varios tramos y descoloca las marcas siguientes.
- Partir CA-7 y CA-7b en otra historia no evita la 041, como dice la ficha.
- Las dos tocan `RoadPlanAssembler.cs`: van en serie.

## Visto y descartado
- `Shares` pasa a `internal` en vez de copiarse: correcto. TD-497 (historia 090) ya prevé partir esa clase.
- La medida del ángulo es la de las uniones (`AxisBranch`, `CheckAngles`), con su tolerancia. No hay valores de diseño en el código ni iteración sin orden.
- El hash y el soak no cambian: SimCli no construye caminos.

## Para la principal
- Orden: arreglar H1 a H3 en la rama, repaso, integrar la 079b-5, después la 041 y después la 079.
- Tabla de la épica al integrar: 079b-5 `Implementada`; 079 `Bloqueada (041)`, con la 041 y la 079b-5 en sus dependencias.
- La 075 debe citar `IsABranchOf` al desbloquearse: su recuento dice que `FindReused` conserva la condición de antes.
