# Historia 068c: Un quiebro junto a un arco no se da por construible con las tiras pisándose

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Borrador (abierta por la sesión r797 desde la previa r802 de la 068; falta `/story-readiness`)
> **Capa**: Simulación (evaluación del plano)
> **Tipo**: Lógica
> **Estimación**: S-M
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 11
> **ADR**: ADR-0016 (aprobado), D4 (partición sin solapes)

## Contexto
**Origen**: barrido temporal de la 068 (20 000 trazos de los generadores, con rectas y arcos, anchos de 0,5 a 8 m). Con todos los contornos ya simples, quedan unos 1 030 planos **construibles** en los que dos piezas se pisan. No es de esta rama: con el código de `main` (`63ec7d7e`) salen igual.

**Causa leída**: `RoadPlanLimits.KinkReasonsOf` (`RoadPlanLimits.cs:68`) se salta todo vértice en el que una de las dos primitivas es un arco, así que un arco seguido sin tangencia de una recta o de otro arco no da `junction_angle` ni `min_radius`. 1 030 de los 1 032 casos tienen un vértice así. Los otros 2 tienen una cuerda de 1 mm entre dos puntos.

**Ejemplos (mm; flechas por primitiva)**:
- ancho 1 500: `(102001,99999) → (108000,100000) → (104000,104000)`, flechas `-18, 0`.
- ancho 500: `(120000,130000) → (140000,100000) → (110000,120000)`, flechas `-2033, 0`.
- cuerda de 1 mm, ancho 1 500: `(100000,106000) → (100000,104001) → (100000,104000) → (103999,99997)`, rectas.

**Caso añadido por la previa r991 de la 068d** (`production/informes/revisiones/previa-r974-068b.md`): un arco de unos 4 cm entre otros dos arcos deja pasar una esquina de hasta 16°. `StraightStroke.HidesACorner` solo mira si lo que tapa la esquina es una **recta**; un arco tan corto también gira con el redondeo. Llega en una orden escrita a mano o, muy raro, al borrar un tramo justo en el nodo entre los dos arcos de un quiebro suave y uno cerrado y seguir desde ahí. Queda un quiebro visible.

**Quién llega**: el jugador, en cuanto exista la [051](historia-051-modo-curva-opciones-y-gesto.md): al pasar de recta a tres puntos (CA-H051-3) el arco no sale tangente, y la [051b](historia-051b-los-quiebros-de-un-trazo-con-arcos.md) no redondea ese quiebro. Por eso va **antes de la 051**.

## Criterios de aceptación
- [ ] CA-H068c-1: un vértice con un arco y sin tangencia se juzga como el quiebro entre rectas, con las direcciones de las primitivas en el vértice: los dos ejemplos con arco dan un plano no construible con ese motivo (`junction_angle` o `min_radius`).
- [ ] CA-H068c-2: un arco tangente a lo anterior y a lo siguiente (lo que dibujan las herramientas), con el redondeo al milímetro, sigue construible y sus piezas no cambian.
- [ ] CA-H068c-3: la cuerda de 1 mm no cambia nada: el ejemplo da el mismo veredicto que el trazo sin el punto `(100000,104001)`, y nunca es construible con dos piezas pisándose. `[PREGUNTA: aplicada la recomendada]` (la causa de estos 2 casos no está analizada; no se descarta la cuerda como válida).

- [ ] CA-H068c-4: un arco de centímetros no esconde una esquina: con un arco de unos 4 cm entre dos arcos del radio mínimo y una esquina de 16° repartida en sus extremos, el plano no es construible, en un tramo y partido en dos o tres, al derecho y al revés.
- [ ] CA-H068c-5: lo que construye la 068d sigue igual. Quitar sin más la condición de «recta» de `HidesACorner` volvería a rechazar el nodo entre dos arcos que solo gira el redondeo: `NodeThatOnlyTheRoundingTurns_IsBuilt` y los barridos de `JointsWithinTheRoundingTests` siguen en verde sin tocarlos.

## Archivos (3 como mucho)
`src/Simulation/Geometry/StraightStroke.cs` (`HidesACorner`, CA-H068c-4), `src/Simulation/Roads/RoadPlanLimits.cs` y, si la dirección del arco en su extremo no sale de lo que ya hay, `src/Simulation/Geometry/ArcFromTangent.cs`.

## Dependencias
068 y 068d integradas. Antes de la 051. En serie con la [153](historia-153-partir-el-trazo-recto-y-los-nodos-del-trazo.md), que mueve código de `StraightStroke.cs`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
