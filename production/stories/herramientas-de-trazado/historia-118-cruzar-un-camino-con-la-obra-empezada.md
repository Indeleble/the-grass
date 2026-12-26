# Historia 118: Cruzar un camino con la obra empezada

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Bloqueada (espera a la [114](historia-114-cruzar-un-camino-con-la-obra-sin-terminar.md) y a terraformación [014b-4](../terraformacion/historia-014b-4-restos-partidos-y-bordes-absorbidos.md); contar los archivos al desbloquearla)
> **Capa**: Simulación · **Tipo**: Integración · **Estimación**: M · **Modelo**: Opus (núcleo)
> **Origen**: hallazgo J2 de `production/informes/revisiones/hallazgos-abiertos.md`; resto de la 114 (revisión previa r812, M1)
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 11; `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), reglas 11 y 12 · **ADR**: ADR-0003 (aprobado) D7, ADR-0016 (aprobado) D8
> **Cambia la simulación**: sí
> **Última actualización**: 2026-12-26

## Contexto
La 114 admite cruzar un camino solo si su obra no ha empezado. Con la obra empezada, cancelar su encargo lo pasa a Cerrando y encarga taludes (`CancelWorkOrderHandler`), y la especificación pide no encargar los cierres que cubren los encargos nuevos. La operación de sustitución la entrega la 014b-4, que no toca `src/Simulation/Roads/`: su llamada desde caminos es esta historia.

## Criterios de aceptación
Tests antes que la implementación, con los encargos reales.
- [ ] CA-H118-1: con A `UnderConstruction`, un plano B que lo corta en X o en T es construible y `roads.build` se aplica. (Aserción que falla hoy: `Applied` es falso.)
- [ ] CA-H118-2: el encargo de A se sustituye por los de sus partes con la operación de la 014b-4; las celdas terminadas no se vuelven a encargar.
- [ ] CA-H118-3: ningún borde que cubre un encargo nuevo recibe tramo de cierre ni queda como escalón (terraformación CA-88a, CA-88b y CA-50g, con el camino real).
- [ ] CA-H118-4: un relleno de A a la espera de tierra cruzado por B no deja un cierre vivo que cambie la cota de una parte.
- [ ] CA-H118-5: todo plano que `Validate` acepta se aplica sin excepción, también cuando un talud de cierre caería donde B.
- [ ] CA-H118-6: la vista previa sobre la captura y la validación sobre el estado dan la misma huella.
- [ ] CA-H118-7: A `Blocked` y A que es la obra nueva de un tramo En reemplazo siguen rechazados.
- [ ] CA-H118-8: mover un nodo con la obra de un tramo empezada se aplica, y su encargo se sustituye con la misma operación (límite de la [122](historia-122-mover-un-nodo-con-la-obra-sin-empezar.md)).
- [ ] CA-H118-9: al quitar un tramo, el vecino con la obra empezada que le había cedido taludes o compartía nudo con él queda con las cotas que tendría sin él (límite de la [123](historia-123-quitar-un-tramo-no-deja-a-su-vecino-sin-taludes.md) y la [125](historia-125-quitar-un-ramal-deja-a-los-demas-con-sus-cotas.md)).
- [ ] CA-H118-10: al unirse a un nodo, o mover un ramal suyo, con la obra de sus tramos empezada, cada celda de la plataforma queda en su plano (límite de la [124](historia-124-el-nudo-queda-en-el-plano-de-su-plataforma.md)).

## Fuera de alcance
- Editar un tramo en obra con confirmación (CA-48 de caminos, `construccion/obras`).

## Archivos (previsión; contar con la 014b-4 integrada)
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Roads/BuildRoadHandler.cs
- src/Simulation/Roads/RoadTerraformingRequest.cs
- src/Simulation/Roads/RoadSectionsAgain.cs
- src/Simulation/Roads/EditRoadHandlers.cs

Si pasa de 5, se parte antes de ponerla `Lista`: cruzar (CA-H118-1 a 7) por un lado y mover, quitar y unirse (CA-H118-8 a 10) por otro.

## Dependencias
- [114](historia-114-cruzar-un-camino-con-la-obra-sin-terminar.md) y terraformación [014b-4](../terraformacion/historia-014b-4-restos-partidos-y-bordes-absorbidos.md) (que espera a la 014b-2).

## Evidencias
**Exigido**: test xUnit antes que la implementación, con la aserción que falla.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
