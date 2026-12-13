# Historia 011b: Tierra y piedra comprometidas

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (desbloqueada: D58 y D59)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r112-tierra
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
- La liberación por atasco es un comando de `CommittedEarth.cs`; que un relleno está parado y desde cuándo lo dicen las obras en el comando (D59): terraformación no lo guarda. `dias_atasco_aviso` es de obras (`stall_alert_days`): todavía no está en `data/`; se recibe como argumento (ver la 001).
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
- src/Simulation/World/Terraforming/ReserveEarth.cs (séptimo, admitido: D58)
- tests/Simulation.Tests/World/Terraforming/CommittedEarthTests.cs

## Decisiones del usuario (2026-12-13)
- **D58**: se admite `ReserveEarth.cs` como séptimo archivo.
- **D59**: que un relleno está parado, y desde cuándo, lo dicen las obras en el comando de liberación (CA-70b); el test usa un doble.
- **Por corte**: cada tramo de corte guarda en `Segments` lo que comprometió (sitio, variante, cantidad) y entra en el hash.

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
