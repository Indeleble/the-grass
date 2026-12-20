# Historia 060: Partir un tramo conserva su encargo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (espera a la integración de la 057)
> **Capa**: Simulación
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: deuda TD-496 (disparador cumplido: su historia, caminos 011, está Hecha) confirmada por la previa de la 057 (`production/informes/revisiones/previa-r459-caminos-057.md`). `RoadNetwork.Split` no pasa el encargo (la obra en curso) a las dos partes: partir un tramo con un encargo vivo lo pierde y la obra no se puede cancelar. Es un defecto de estado de la partida (guardado y hash).
**Especificación**: `logistica/caminos` (aprobada), reglas de obra y de edición «partir tramo». **ADR**: el de la red de caminos y el del guardado (los citados en la ficha caminos 011).
**Ensamblado**: Simulation.

## Criterios de aceptación
- [ ] CA-H060-1: partir un tramo que tiene un encargo vivo deja el encargo repartido entre las dos partes (o referido a la parte que corresponde), con el mismo total de obra pendiente; cancelar el encargo después de partir libera ambas partes. Test que falle por aserción antes de la implementación.
- [ ] CA-H060-2: ninguna de las dos partes puede quedar con un encargo huérfano ni duplicar la reserva de materiales; conservación de recursos intacta.
- [ ] CA-H060-3: guardar y cargar tras partir un tramo con encargo da el mismo estado y el mismo hash que sin recargar. Un guardado anterior carga igual (test de compatibilidad).
- [ ] CA-H060-4: el hash del día 1 (SimCli) no cambia en la partida base.

## Archivos
Producción: 2-3 (a recontar contra `main`).
- src/Simulation/Roads/RoadNetwork.cs (`Split` pasa el encargo)
- el archivo del encargo/obra que lo posee (a localizar con `tools/contexto-historia.ps1 011`)
- src/Simulation/Roads/EditRoadHandlers.cs si el reparto lo exige

## Fuera de alcance
La partición por índice (057), la rampa y la separación (061).

## Dependencias
- Depende de: 057 integrada (comparte `EditRoadHandlers.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
