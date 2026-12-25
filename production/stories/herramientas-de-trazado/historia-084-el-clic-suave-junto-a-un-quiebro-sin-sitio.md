# Historia 084: El clic suave junto a un quiebro sin sitio (TD-529)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista, en espera de que la 079b esté integrada y limpia (2026-12-25, r788: recontada contra `main` `af97825f`: 3 archivos de producción; tras la 068 por orden del plan, sin archivos comunes)
> **Capa**: Simulación
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
**Origen**: TD-529 (hallazgo m6 del repaso de r457, `previa-r457-caminos-039.md`), disparador cumplido por la 078. Un clic suave que cae justo donde empieza el arco del quiebro vecino se acepta como construible sin sitio; a 1 mm más se rechaza.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11; `logistica/caminos`, regla 2.

**Cómo está hoy** (leído, sin ejecutar): `StraightStroke.RoundWhatTheArcsBend` salta el vértice cuando `built.Before == built.At` o `built.After == built.At` (`StraightStroke.cs:185-186`), y `RoadPlanLimits.KinkReasonsOf` no mira ninguna unión en la que una de las dos primitivas es un arco (`RoadPlanLimits.cs:68-71`). El giro queda concentrado en la unión recta-arco. Una orden de un mod lo consigue escribiendo la recta y el arco a mano.

## Criterios de aceptación
- [ ] CA-H084-1: el caso de la herramienta: un quiebro de 90° con tramos largos y un clic de 1° puesto exactamente a la distancia a la que empieza su arco (el alcance de `Fillet.Round` con el radio mínimo de `data/`), redondeado con `StraightStroke.Round`, da `min_radius` en el evaluador. El test comprueba antes que el mismo trazo con el clic 1 mm más lejos ya se rechaza. Fallo inicial: es construible.
- [ ] CA-H084-2: una orden con una recta y un arco escritos a mano cuya unión no es tangente (fuera de la tolerancia de la curva) da `min_radius`, en los dos órdenes (recta-arco y arco-recta).
- [ ] CA-H084-2b (con la 079, que manda un tramo por cada par de nodos): el trazo de CA-H084-1 pasado por `StrokeNodes.Split` sigue dando `min_radius`, y también escrito al revés. El arranque del arco es un nodo generado (`StrokeNodes.cs:71-79`; el clic de 1° no es nodo de clic, `:50`), así que la recta y el arco quedan en dos tramos y mirar dentro de un tramo no basta. Se rechaza la unión de una recta y un arco no tangentes en un punto donde acaban exactamente dos tramos del plano con giro suave (`StraightStroke.IsGentleTurn`, el nodo de curva de la 078 y el «nodo del plano» de CA-H079-7b); el motivo va en los dos tramos. El test parte el trazo él mismo con `StrokeNodes`, ya en `main`, así que no depende de que la 079 esté integrada. Fallo inicial: es construible.
- [ ] CA-H084-3: las uniones recta-arco tangentes, con el redondeo al milímetro, siguen sin motivo: los planos construibles de los tests de 038/039/040/047/051/057 no cambian.
- [ ] CA-H084-4: hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00).

`[PREGUNTA: aplicada la recomendada: se rechaza en el evaluador (`RoadPlanLimits`), que cubre la herramienta y los mods; no se quita el arco en `Round`]`
`[PREGUNTA: aplicada la recomendada: entre dos tramos solo cambia la unión recta-arco de CA-H084-2b; la de dos rectas (el clic como nodo) y las esquinas sin giro suave las sigue decidiendo la regla de uniones (078). La geometría no distingue un nodo generado de un clic, así que un trazo que continúa un arco con un giro suave no tangente también se rechaza]`

## Archivos
Producción: 3 (≤ 5).
- `src/Simulation/Roads/RoadPlanLimits.cs` (mirar las uniones recta-arco contra la tangente del arco, dentro de un tramo y entre dos)
- `src/Simulation/Roads/RoadPlanEvaluator.cs` (`:204`: pasar el plano entero a `ReasonsOf`; lo reclama `r691-079b`)
- `src/Simulation/Geometry/StraightStroke.cs` (compartir la medida de alineación, hoy `IsAligned`, privada)

Si CA-H084-3 pidiera cambiar cómo ajustan los modos curva (`StrokeFitting.cs`) o cómo se parten los nodos (`StrokeNodes.cs`): parar y avisar.

## Dependencias
La 079b integrada y limpia (`RoadPlanEvaluator.cs`). No depende de la 079, en cualquier orden. Antes de la 068b (comparten `StraightStroke.cs` y `RoadPlanLimits.cs`).

## Deuda
Paga TD-529. Pasar `tools/comprobar-deuda.ps1` al empezar.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
