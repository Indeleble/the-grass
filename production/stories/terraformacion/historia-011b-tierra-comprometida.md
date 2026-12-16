# Historia 011b: Tierra y piedra comprometidas

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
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
- [x] CA-45, CA-58: primero la tierra comprometida del encargo; los demás no la tocan.
- [x] CA-70a y CA-70b: la tierra comprometida vive en el acopio más cercano con sitio y ocupa su capacidad; queda libre al pasar de `dias_atasco_aviso` días seguidos parada, y no mientras espere un corte pendiente.
- [x] CA-93n: la comprometida en un acopio con agua no se reserva; el relleno pasa a Esperando tierra y la reserva cuando el acopio se seca.
- [x] La comprometida se libera como dice la regla 4 (cuando no quedan rellenos sin reserva; el plazo va en tiempo de mundo). La cancelación es de la 015.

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
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~CommittedEarthTests"` con firmas vacías. Los casos de la liberación fallan con `System.NotImplementedException`; los de compromiso, por aserción porque lo cortado nace libre (p. ej. `Cut_CommitsWhatTheFills…`: esperado 50000000 comprometido, obtenido 0).
**Verde final** (lo rellena /dev-story): `dotnet build` sin warnings; `dotnet format --verify-no-changes` sin cambios; rápidas (`--filter "Category!=Slow"`) 7231 + 1245 en verde; lentas de terraformación (12) y recursos (1) en verde. Soak: no se pasa (por encargo; anotado como desviación).

**Decisiones propias**:
- `[PREGUNTA: aplicada la recomendada]` «Primero la comprometida» vale dentro de cada clase de tierra (con suelo o sin él): si la que se pide de una clase solo está libre en un acopio, se toma de ahí antes de enterrar suelo comprometido (regla 4, «un dique no entierra la tierra fértil»). Lo que sobre se libera al reservarse el último relleno.
- `[PREGUNTA: aplicada la recomendada]` Se compromete por volumen, en el orden en que el corte deja el material, sin mirar qué clase pedirá cada relleno.
- `[PREGUNTA: aplicada la recomendada]` La tierra de un encargo se libera por atasco solo si **todos** sus rellenos sin reserva llevan parados más de los días y no le queda ningún corte sin terminar. Las obras dicen por tramo cuánto llevan parados seguidos (`terraforming.release_stalled_earth`, con `stall_alert_days`).
- La piedra no se compromete todavía: ningún tramo la pide (012).
- Recursos ya tenía comprometer, liberar y reservar lo comprometido; `IStorageSites` solo los expone.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: CommittedEarth, EarthReservations, Segments, StockpileSurplus, ApplySegmentHandler, ReserveEarth, StorageSites (hecha por la propia sesión)
1. `StockpileSurplus.Deposit` pasaba de 40 líneas — Consecuencia: compromiso y reparto mezclados — Propuesta: arreglado en 925aa040.
2. Vaciar un acopio solo traslada lo libre (`StockpileCommands`, `FreeAt`): lo comprometido, como ya lo reservado, se queda, contra la regla 5 — Consecuencia: el acopio no llega a vaciarse ni a retirarse mientras el encargo lo tenga — Propuesta: deuda (disparador: 015; necesita `StockpileCommands.cs`, fuera de los 7 archivos, y mover también los registros de los tramos).
3. Si un acopio tiene un hueco que no es múltiplo de 400 cm³, el compromiso se parte y `EarthReservations` redondea cada parte hacia abajo — Consecuencia: un relleno puede necesitar 400 cm³ libres de más o esperar — Propuesta: deuda (la misma de la revisión 011a, n.º 1).

## Dependencias
- Depende de: production/stories/terraformacion/historia-011a-reservas-desde-acopios.md
- Desbloquea: historias 012 y 015 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
