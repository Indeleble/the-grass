# Historia 084: El clic suave junto a un quiebro sin sitio (TD-529)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (2026-12-25, r788: recontada contra `main` `af97825f`: 2 archivos de producción; tras la 068 por orden del plan, sin archivos comunes)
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
- [ ] CA-H084-3: las uniones recta-arco tangentes, con el redondeo al milímetro, siguen sin motivo: los planos construibles de los tests de 038/039/040/047/051/057 no cambian.
- [ ] CA-H084-4: hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00).

`[PREGUNTA: aplicada la recomendada: se rechaza en el evaluador (`RoadPlanLimits`), que cubre la herramienta y los mods; no se quita el arco en `Round`]`
`[PREGUNTA: aplicada la recomendada: solo uniones dentro de un tramo de la orden; donde el clic es un nodo entre dos tramos decide la regla de uniones (078)]`

## Archivos
Producción: 2 (≤ 5).
- `src/Simulation/Roads/RoadPlanLimits.cs` (mirar las uniones recta-arco contra la tangente del arco)
- `src/Simulation/Geometry/StraightStroke.cs` (compartir la medida de alineación, hoy `IsAligned`, privada)

Si CA-H084-3 pidiera cambiar cómo ajustan los modos curva (`StrokeFitting.cs`) o cómo se parten los nodos (`StrokeNodes.cs`): parar y avisar.

## Dependencias
Ninguna de código. Antes de la 068b (mismos dos archivos).

## Deuda
Paga TD-529. Pasar `tools/comprobar-deuda.ps1` al empezar.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
