# Historia 011: Reservas y tierra comprometida

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras la 010b-2a)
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

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-009-balance-de-tierra.md (implementada), production/stories/terraformacion/historia-010b-2a-sobrante-y-acopio-automatico.md (pendiente) y production/stories/recursos-y-materiales/historia-008-reservas.md (hecha)
- Desbloquea: historias 012 y 015 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
