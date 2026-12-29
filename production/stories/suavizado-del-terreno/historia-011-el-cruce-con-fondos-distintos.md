# Historia 011: En un cruce con fondos distintos, las dos zanjas se ven enteras

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Lista
> **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017, ADR-0010 (aprobados)
> **Origen**: `production/informes/revisiones/previa-r1097-tallado.md`, «Para una historia». **Antes de la 007.**

## Criterios de aceptación
- [ ] Una forma vale también donde el suelo está por debajo de su fondo, si allí vale otra forma más honda y la casilla no se ha rellenado desde que quedó a su cota. Test antes.
- [ ] La publicación da las casillas rellenadas por cada encargo (tramos `Fill` terminados, también de cierre). No cambian el guardado ni el hash.
- [ ] Tests: cruce con fondos distintos en los dos órdenes y en un mismo encargo; rellenar y volver a cavar más estrecho (también más hondo); cancelar a medias y terminar más estrecho.

## Archivos (4)
`PublishedEarthworks`, `WorkOrders.Excavations`, `WorkOrders`, `DugField`

## Dependencias
003.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
