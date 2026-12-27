# Historia 068d: Una recta de milímetros entre dos curvas no da solape

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Implementada (2026-12-27, r974)
> **Rama**: sesion/r974-068b
> **Capa**: Simulación (nodos de curva del plano)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27

## Contexto
**Origen**: «Límites conocidos» de la [068b](historia-068b-las-curvas-de-dos-quiebros-juntos-bajan-del-radio-minimo.md) y deuda solucionable de `production/informes/revisiones/previa-r974-068b.md`. Llega con la herramienta.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 (nodo único entre dos curvas seguidas); `logistica/caminos`, reglas 1 y 2. ADR-0016 (nota del 2026-12-21: nodo de curva).

**Causa**: `StrokeNodes` pone el único nodo entre el arco y la recta. En una recta de 11 mm el redondeo al milímetro gira el rumbo 3,4°, más que un giro suave (unos 3°). `SmoothJoin.IsOne` no lo toma por nodo de curva, el nodo pasa a ser una unión de dos ramas y su plataforma no cabe: `overlap`. `RoadPlanLimits` ya acepta esa misma unión como tangente (`StraightStroke.AreTangent`, que cuenta el redondeo). No es el contacto de la 079b: el eje no se pisa.

## Criterios de aceptación
Caso (mm): `(80000,100000) → (100000,100000) → (101275,102208) → (101275,122208)`, camino de tierra.
- [x] CA-H068d-1: ese plano, partido por `StrokeNodes`, se construye sin motivos, al derecho y al revés (fallo inicial: `overlap`). — `MillimetreLineBetweenTwoCurves_IsBuilt`
- [x] CA-H068d-2: lo mismo con giros de 20° a 80° en los dos sentidos, cualquier rumbo y una recta de 1 a 40 mm entre dos curvas de radio completo (barrido con semilla fija). — `MillimetreLinesBetweenTwoCurves_AreNeverRejected` (4.000 trazos, giros de 20° a 80°)
- [x] CA-H068d-3: las piezas de esos planos tienen contorno simple. — `PiecesWithAMillimetreLineBetweenTwoCurves_HaveSimpleContours`
- [x] CA-H068d-4: un solape real se sigue rechazando con `overlap`: otro camino pegado a esas curvas sin nodo común, y el propio trazo que vuelve junto a sí mismo. — `RoadBesideTheCurves_StillOverlaps`, `StrokeThatComesBackBesideItself_StillOverlaps`
- [x] CA-H068d-5: una esquina de verdad entre una recta y un arco sigue siendo una unión, no un nodo de curva. — `CornerBetweenALineAndAnArc_IsANodeOfACurveOnlyWithinTheRounding`
- [x] CA-H068d-6: hash del día 1 sin cambios (12:00, `1622e6deff71784a`). — medido, igual

## Archivos (2)
- `src/Simulation/Roads/RoadPlanJunctions.cs`: `SmoothJoin` cuenta el redondeo, y el corte del nodo toma el rumbo del lado más largo.
- `src/Simulation/Roads/SectionEnds.cs`: usa el mismo criterio.

## Fuera de alcance
Los clics a menos de 2 m, que la herramienta no deja poner (068b, «Límites conocidos»).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~MillimetreLine" -m:1`): 4 fallan, 5 pasan.
```
MillimetreLineBetweenTwoCurves_IsBuilt: Assert.Empty() Failure: Collection: ["overlap", "overlap"]
MillimetreLinesBetweenTwoCurves_AreNeverRejected: 589 of 4000
CornerBetweenALineAndAnArc_IsANodeOfACurveOnlyWithinTheRounding(11, True): Expected: True, Actual: False
```
Los tests del solape real pasaban antes y siguen pasando.

**Verde final**:
- Rápidas de la solución: Simulation 10.873 (1 omitido) y Presentation 3.093; 0 fallan. `dotnet format` limpio en las carpetas tocadas.
- Lentas en Release: `Geometry` 44 y `Roads` 30; 0 fallan.
- SimCli Release, semilla 1, día 1: 12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`, los de la línea base.

**Límite conocido**: con clics a menos de 2 m, un giro suave (4° a 15°) junto a uno cerrado sigue dando `overlap`. Medido tras el arreglo, tramos de 0,5 a 2,5 m cada 5 cm: el peor es 4° y 140°, hasta 1,95 m. La herramienta separa los clics 2 m, así que no llega. Va al registro de deuda.

**Decisiones propias**: ninguna de diseño. El criterio de tangencia es el que `RoadPlanLimits` ya aplicaba.

**Deuda**: TD-497 (EXACTA, M) ya tiene historia, la 090.

## Revisión de código
Pendiente de la revisión independiente previa a la integración.
