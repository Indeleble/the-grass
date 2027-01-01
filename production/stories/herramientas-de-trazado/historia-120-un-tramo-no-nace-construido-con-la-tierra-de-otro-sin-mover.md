# Historia 120: Un tramo no nace construido con la tierra de otro sin mover

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Lista (114 hecha; archivos contados el 2027-01-01)
> **Capa**: Simulación · **Tipo**: Lógica · **Estimación**: S · **Modelo**: Opus (núcleo)
> **Origen**: TD-508 de `production/informes/deuda-tecnica.md`; revisión previa r812, m1
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 6 (primero el encargo, después la superficie) · **ADR**: ADR-0016 (aprobado) D8
> **Cambia la simulación**: sí
> **Última actualización**: 2026-12-25

## Contexto
Un tramo cuyas celdas ya planea entero otro encargo no tiene tierra propia: `BuildRoadHandler.Order` no le pide encargo (`Segments.Count == 0`) y la obra pone su superficie al instante, antes de que se mueva esa tierra. Con la 114, partir un camino sin empezar y encargar sus partes y B puede llegar a este caso.

## Criterios de aceptación
Tests antes que la implementación.
- [ ] CA-H120-1: un tramo cuyas celdas planea entero un encargo sin terminar no está `Built` mientras ese encargo no termine. (Aserción que falla hoy: está `Built` en el primer paso.)
- [ ] CA-H120-2: cuando termina, el tramo pasa a `Built`.
- [ ] CA-H120-3: cancelar ese tramo no cancela el encargo del otro.
- [ ] CA-H120-4: si el encargo del que depende se cancela, el tramo pide el suyo; no queda `Built` sobre el terreno sin cambiar. `[PREGUNTA: aplicada la recomendada: pide el suyo]`
- [ ] CA-H120-5: guardar y cargar en medio de la espera da el mismo hash que la partida sin guardar.

## Archivos (5 de producción, contados el 2027-01-01 leyendo el código, sin ejecutarlo)
- src/Simulation/Roads/RoadWorkProgress.cs (hoy da la obra por terminada si el tramo no tiene encargo: tiene que esperar, y pedir el suyo si el otro se cancela)
- src/Simulation/Session/SessionRoads.cs (le pasa lo que ahora necesita)
- src/Simulation/World/Terraforming/RoadWorkOrders.cs (el puerto: «¿planea alguien estas celdas?»)
- src/Simulation/World/Terraforming/WorkOrders.Roads.cs (`IsPlannedByRoad`, el de la TD-508)
- src/Simulation/Roads/RoadSectionsAgain.cs (solo si `RequestsInPlaceOf` no sirve tal cual para pedir el encargo del tramo)

Sin estado nuevo: la espera se deduce de los encargos, así que el guardado no cambia. Si hiciera falta estado, se para y se recuenta.

## Dependencias
- [114](historia-114-cruzar-un-camino-con-la-obra-sin-terminar.md) (hecha).

## Evidencias
**Exigido**: test xUnit antes que la implementación, con la aserción que falla.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
