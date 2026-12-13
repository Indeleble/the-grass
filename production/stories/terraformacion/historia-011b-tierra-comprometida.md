# Historia 011b: Tierra y piedra comprometidas

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Bloqueada (no cabe en sus 6 archivos: hace falta un séptimo, `ReserveEarth.cs`; ver «Bloqueo»)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/terraformacion-011b-tierra-comprometida
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 4 y 5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-45, CA-58, CA-70a, CA-70b, CA-93n
**Requisitos**: TR-terra-003
**ADR**: ADR-0004 (estado: aprobado); ADR-0003 (estado: aprobado)
**Resumen del ADR**: reservas exactas de todo o nada.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: primero la comprometida del encargo, por identificador del corte.
- Prohibido: que otro encargo reserve lo comprometido.
- Límite: ninguna reserva de un acopio con agua.

## Criterios de aceptación
- [ ] CA-45, CA-58: primero la tierra comprometida del encargo; los demás no la tocan.
- [ ] CA-70a y CA-70b: la tierra comprometida vive en el acopio más cercano con sitio y ocupa su capacidad; queda libre al pasar de `dias_atasco_aviso` días seguidos parada, y no mientras espere un corte pendiente.
- [ ] CA-93n: la comprometida en un acopio con agua no se reserva; el relleno pasa a Esperando tierra y la reserva cuando el acopio se seca.
- [ ] La comprometida se libera como dice la regla 4 (cuando no quedan rellenos sin reserva; el plazo va en tiempo de mundo). La cancelación es de la 015.

## Notas de implementación
- La parte que piden los rellenos sin reserva nace comprometida en la misma operación que deposita el corte (`StockpileSurplus`): no pasa antes por libre. `IStorageSites` se amplía con comprometer, liberar y reservar lo comprometido.
- El grupo de compromiso es el encargo. Los lotes de terraza (019) y los grupos de camino (014a) lo amplían.
- La comprometida se guarda por variante, así que la piedra del corte usará el mismo mecanismo cuando exista la demanda de un muro (012).
- La liberación por atasco es un comando de `CommittedEarth.cs`; desde cuándo está parado el tramo se guarda y entra en el hash. `dias_atasco_aviso` es de obras (`stall_alert_days`): todavía no está en `data/`; se recibe como argumento (ver la 001).
- `[PREGUNTA: aplicada la recomendada]` CA-58 dice que «ningún acopio recibe esos 50 m³» y CA-70a y la regla 4 dicen que lo comprometido espera en el acopio con sitio más cercano. Se lee como «ningún acopio los recibe libres».
- `[PREGUNTA: aplicada la recomendada]` CA-66 (piedra comprometida con un muro) y CA-93m (material de un muro y acopio con agua) pasan a la 012: piden un muro que demanda material, y `SegmentDefinition` aún no lo lleva.

## Fuera de alcance
- Muros y su material (012); cancelar (015); avisos.

## Archivos
- src/Simulation/World/Terraforming/CommittedEarth.cs
- src/Simulation/World/Terraforming/EarthReservations.cs
- src/Simulation/World/Terraforming/Segments.cs
- src/Simulation/World/Terraforming/StockpileSurplus.cs
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- src/Simulation/Resources/StorageSites.cs
- tests/Simulation.Tests/World/Terraforming/CommittedEarthTests.cs

## Bloqueo (comprobación previa, 2026-12-13, sesión r110-tierra)
- **Séptimo archivo.** La 011a dejó el manejador de `terraforming.reserve_earth` en `src/Simulation/World/Terraforming/ReserveEarth.cs`, que pasa a `EarthReservations` solo las celdas del relleno. Para tomar primero lo comprometido hace falta pasarle también el encargo, y liberar lo que sobre cuando ya no queden rellenos sin reserva: hay que tocar ese archivo, que no está en la lista. Los otros seis siguen haciendo falta. Recomendado: admitir `ReserveEarth.cs` como séptimo.
- **«Por identificador del corte».** Recursos solo sabe el grupo (el encargo), no de qué corte vino. Propuesta: cada tramo de corte guarda en `Segments` lo que comprometió (sitio, variante, cantidad) y entra en el hash.
- **CA-70b.** `[PREGUNTA]` Un relleno «parado por un muro sin material» sigue Pendiente (no hay estado de parado y los muros son la 012). ¿Quién dice que está parado y desde cuándo? Recomendado: obras lo dice en el comando de liberación, y el test usa un doble.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-011a-reservas-desde-acopios.md
- Desbloquea: historias 012 y 015 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
