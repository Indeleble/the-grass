# Historia 012: Muros de contención como entidad

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Bloqueada (no cabe en 6 archivos; partición propuesta abajo, 2026-12-13)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/terraformacion-012-muros
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-28, CA-48, CA-51, CA-57, CA-66, CA-72, CA-93m
**Requisitos**: TR-terra-002
**ADR**: ADR-0008 (estado: aprobado), D4 y D9; ADR-0006 (estado: aprobado)
**Resumen del ADR**: el muro es una entidad con segmentos por celda y sube la cota efectiva que ve el agua.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: material todo o nada, en el orden de fuentes de la regla 9.
- Prohibido: deterioro (fuera del MVP).
- Límite: `max_wall_height_m`.

## Criterios de aceptación
- [ ] CA-28: el muro va antes que los tramos que tocan su línea.
- [ ] CA-48: apoyo de muro: casos (a)–(e), con `wall_without_support` y sus excepciones.
- [ ] CA-51: el exceso sobre la altura máxima lleva talud dentro del área en un relleno.
- [ ] CA-57: la reserva de madera toma acopios y existencias.
- [ ] CA-72: un muro cuya altura pasa de 1 m a 2 m a lo largo de 10 celdas tiene, por segmento de una celda, su cota de base y de coronación, y su huella son esas celdas.
- [ ] CA-66: de 12 m³ de piedra de un corte de roca, 10 quedan comprometidos con el muro de su encargo y los otros encargos no los toman.
- [ ] CA-93m: el muro no reserva piedra de un acopio con agua; sin otra, pasa a Esperando material, y con 10 m³ en otro acopio sin agua los reserva de ese.

## Notas
- D36 (2026-12-13): un muro sin piedra **no frena los cortes** que la producen (excepción de la regla 3 del orden).
- D37 (2026-12-13): la rejilla nunca se ve. Los segmentos por celda (CA-72) son de la simulación; lo que se dibuje del muro sigue la forma que dibujó el jugador (terraformación, CA-98).

- CA-66 y CA-93m vienen de la antigua 011 (D57). El comando de terraformación de la 011a reserva también el material del muro, todo o nada, y la piedra usa la comprometida de la 011b.
- `[PREGUNTA: aplicada la recomendada]` CA-93m, «tampoco a través de las existencias»: aquí se cumple en la reserva del muro, que salta los acopios con agua. Que ningún otro consumidor los reserve pide emitir `resources.set_storage_availability` según el agua del acopio, que hoy no emite nadie; queda para el cableado (ADR-0029).
- El aviso de CA-93m es de la épica de avisos; aquí solo el estado.

## Bloqueo y partición propuesta (2026-12-13, sesión r115-tierra)
Comprobada contra `main`: la lista de «Archivos» no basta, hacen falta unos 15 de `src/`.
- Ningún encargo puede llevar un muro: faltan `ConfirmWorkOrder.cs`, su códec y su manejador, `WorkOrderValidation.cs` y `WorkOrders.cs`.
- CA-51 y CA-48 cambian `TargetSurface.cs` y `Batters.cs`; un muro terminado exige `ApplySegmentHandler.cs`, que hoy solo aplica cortes y rellenos.
- CA-66 exige `StockpileSurplus.cs`, que hoy no compromete piedra.
- No hacen falta `src/Simulation/Session/*` ni `src/Content/BaseGameContent.cs`.

Propuesta: tres historias seguidas, en este orden (archivos de `src/Simulation/World/Terraforming/`, sin contar tests).

| Parte | Criterios | Archivos (6 como máximo) |
|---|---|---|
| 012-1: muro en el encargo, estado y orden | CA-72, CA-28 | `Walls`, `ConfirmWorkOrder`, `ConfirmWorkOrderCodec`, `ConfirmWorkOrderHandler`, `WorkOrderValidation`, `WorkOrders` |
| 012-2: muro terminado, apoyo y talud sobre el muro | CA-48, CA-51 | `WallSupport`, `ApplySegmentHandler`, `WorkOrderValidation`, `ConfirmWorkOrder`, `TargetSurface`, `Batters` |
| 012-3: material y piedra comprometida | CA-57, CA-66, CA-93m | `ReserveEarth`, `EarthReservations`, `CommittedEarth`, `Segments`, `StockpileSurplus`, `ApplySegmentHandler` |

Las historias 012b, 015, 019 y 020 pasan a depender de las tres.

A resolver al crearlas:
- `[PREGUNTA]` Cuánto sube un muro de contención la cota efectiva de sus celdas (ADR-0008, D6). La regla 9 y los criterios no lo dicen. Recomendada: hasta la coronación del segmento (coronación menos superficie, nunca negativo). Es de 012-2.
- CA-48, excepción «de su lote o de un encargo del mismo camino»: todavía no hay lotes (019) ni encargos de camino (014a). En 012-2 solo se puede probar la del propio encargo.
- Riesgo en 012-3: si CA-57 (existencias de la colonia) pide una consulta nueva en `Resources`, serían 7 archivos y CA-57 iría aparte.

## Fuera de alcance
- Retirada de muros al cancelar (015); paredes de roca (013); demolición (012b).

## Archivos
- src/Simulation/World/Terraforming/Walls.cs
- src/Simulation/World/Terraforming/WallSupport.cs
- src/Simulation/World/Terraforming/Segments.cs
- src/Simulation/World/Terraforming/ReserveEarth.cs
- src/Simulation/World/Terraforming/EarthReservations.cs
- src/Simulation/World/Terraforming/CommittedEarth.cs
- tests/Simulation.Tests/World/Terraforming/WallTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-011b-tierra-comprometida.md y production/stories/rejilla-del-terreno/historia-007-cota-efectiva.md
- Desbloquea: historias 012b, 015, 019 y 020 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
