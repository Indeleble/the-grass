# Historia 011: Reservas y tierra comprometida

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Bloqueada (no cabe en su lista de archivos; ver «Bloqueo»)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/terraformacion-011-reservas-de-tierra
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 4
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-07, CA-10c, CA-43, CA-44, CA-45, CA-58, CA-59, CA-60, CA-66, CA-70a, CA-70b, CA-93j, CA-93k, CA-93l, CA-93m, CA-93n
**Requisitos**: TR-terra-003
**ADR**: ADR-0004 (estado: aprobado); ADR-0003 (estado: aprobado)
**Resumen del ADR**: reservas exactas de todo o nada.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: orden por identificador de tramo; fuentes en el orden de la regla 4.
- Prohibido: reservar parte de un tramo.
- Límite: ninguna reserva de un acopio con agua.

## Criterios de aceptación
- [ ] CA-07, CA-10c: sin tierra, «esperando tierra»; la piedra no rellena.
- [ ] CA-43, CA-60: tierra con suelo arriba, siempre en las mismas celdas.
- [ ] CA-44, CA-59: todo o nada, del más cercano al más lejano.
- [ ] CA-45, CA-58: primero la tierra comprometida del encargo; los demás no la tocan.
- [ ] La comprometida se libera como dice la regla 4 (`dias_atasco_aviso` en tiempo de mundo).
- [ ] CA-66: de 12 m³ de piedra de un corte de roca, 10 quedan comprometidos con el muro de su encargo y los otros encargos no los toman.
- [ ] CA-70a y CA-70b: la tierra comprometida vive en el acopio más cercano con sitio y ocupa su capacidad; queda libre al pasar de `dias_atasco_aviso` días seguidos parada.
- [ ] CA-93j a CA-93n: un acopio con agua no se reserva ni entrega; una reserva hecha se mantiene sin salir; sin otra tierra, el relleno pasa a Esperando tierra (y el muro, a Esperando material).

## Notas de implementación
- La entrega al tramo usa un doble de transporte en los tests.
- `dias_atasco_aviso` es de obras (`stall_alert_days`): todavía no está en `data/`; se recibe como argumento (ver la 001).
- **Comprobado en el código (2026-12-13)**: ya existen `resources.reserve`, `resources.cancel_reservation`, `resources.release_commitment` y `resources.set_storage_availability` (con `CommitGroupId`), y los estados `WaitingForEarth` y `WaitingForMaterial` del tramo. Las reservas se hacen con esos comandos: terraformación no escribe los sitios de recursos.
- Los avisos que nombran CA-93k y CA-93m son de la épica de avisos; aquí solo el estado.

## Fuera de alcance
- Muros (012); avisos.

## Archivos
- src/Simulation/World/Terraforming/EarthReservations.cs
- src/Simulation/World/Terraforming/CommittedEarth.cs
- src/Simulation/World/Terraforming/Segments.cs
- tests/Simulation.Tests/World/Terraforming/EarthReservationTests.cs

## Bloqueo (2026-12-13, /dev-story; sin código escrito)

Hacen falta al menos tres archivos de `src/` que la lista no nombra:

- `World/Terraforming/ApplySegmentHandler.cs`: un relleno toma un solo sustrato y suelo del comando para todo el tramo; CA-43 y CA-60 piden capas y celdas distintas. Además, el corte aplicado es donde nace la tierra comprometida.
- `World/Terraforming/StockpileSurplus.cs`: deja todo el excavado libre. La parte comprometida (CA-45, CA-58, CA-66, CA-70a) debe nacer comprometida en esa misma operación; si pasa antes por libre, otro encargo puede tomarla.
- `Resources/StorageSites.cs`: no hay forma de comprometer en un almacenamiento. No existe `resources.commit`, `ResourceSites.TryCommit` es interno y `IStorageSites` solo ofrece `Enter` y `Move`.

**Decisión previa** (la nota «las reservas se hacen con esos comandos» no basta): `resources.reserve` es por sitio y variante. Un tramo con varias fuentes necesita varios comandos y, si uno se rechaza, queda reservado en parte, lo que la historia prohíbe.

- **A (recomendada):** un comando de terraformación cuyo manejador reserva y compromete por `IStorageSites` (ampliada con esas dos operaciones). Es atómico y escribe recursos con su propia interfaz, como hoy `Enter` y `Move`. Hay que cambiar la nota de la historia.
- B: un comando de lote en recursos (`resources.reserve_all`). Atómico, pero el estado del tramo se cambia en otro comando.
- C: emitir `resources.reserve` y cancelar si alguno falla. Deja un paso con reserva parcial.

**Partición propuesta:**

| Historia | Criterios | Archivos de `src/` |
|---|---|---|
| 011a: reservas de relleno desde acopios | CA-07, CA-10c, CA-43, CA-44, CA-59, CA-60, CA-93j, CA-93l | `EarthReservations.cs` (con su comando y su códec), `Segments.cs`, `WorkOrders.cs` (estado y hash), `ApplySegmentHandler.cs`, `Resources/StorageSites.cs` |
| 011b: tierra y piedra comprometidas | CA-45, CA-58, CA-66, CA-70a, CA-70b, CA-93k, CA-93m, CA-93n | `CommittedEarth.cs`, `Segments.cs`, `StockpileSurplus.cs`, `ApplySegmentHandler.cs`, `EarthReservations.cs`, `Resources/StorageSites.cs` |

A revisar al partir:

- CA-66 y CA-93m piden un muro que pide 10 m³, y `SegmentDefinition` no lleva material (los muros son la 012). La 011b necesita añadirlo, o esos dos criterios pasan a la 012.
- CA-93m exige que un acopio con agua tampoco se reserve por las existencias: alguien tiene que emitir `resources.set_storage_availability`, y hoy `Stockpiles.EvaluateWater` no emite nada.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-009-balance-de-tierra.md (implementada), production/stories/terraformacion/historia-010b-2a-sobrante-y-acopio-automatico.md (implementada) y production/stories/recursos-y-materiales/historia-008-reservas.md (hecha)
- Desbloquea: historias 012 y 015 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
