# Historia 016b-3: La tierra de los cortes del mismo cierre

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 016b-2)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-15

## Contexto
Parte de la historia 016b (ver [índice](historia-016b-cablear-los-cierres.md)). Decisión D121 del usuario (2026-12-15): la reserva de tierra de un cierre cuenta la de los cortes del mismo cierre aunque no estén terminados; no se cambia la regla (el corte va primero, su tierra va al acopio y el relleno la reserva).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 12
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-74 (cableado), CA-75, CA-41b, CA-05d
**Requisitos**: TR-terra-008, TR-terra-002
**ADR**: ADR-0008 (estado: aprobado); ADR-0006 (estado: aprobado)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: primero los cierres que cortan, después los que rellenan.
- Prohibido: un cierre que espere tierra.
- Límite: Cerrando siempre termina.

## Criterios de aceptación
- [ ] CA-74 (cableado): un relleno de cierre cuya tierra viene de un corte del mismo cierre se encarga con la 016b-2 sin reserva y la obtiene al terminar el corte, sin pasar por Esperando tierra.
- [ ] CA-41b: un cierre que rellena con tierra del acopio reserva toda su tierra en el paso de la cancelación y nunca está en Esperando tierra.
- [ ] CA-75: con 50 m³ reservados por el encargo en un acopio que sin esa reserva estaría vacío, y un borde que necesita 50 m³, la reserva se devuelve antes y el cierre reserva esos 50 m³.
- [ ] CA-05d: con colonos ilimitados ningún encargo queda en Cerrando.

## Notas de implementación
- `ReserveEarthHandler.IsAwaiting` y `CommittedEarth.LiveSegmentsOfGroup` excluyen hoy los encargos en Cerrando: hay que admitir sus tramos de cierre (rellenos) para que un corte de cierre guarde su tierra para ellos y el relleno la reserve.
- `EarthReservations` ya tiene `AvailableEarthCm3` (016b-2); esta historia hace que la reserva de un relleno de cierre cuente la tierra de los cortes del cierre.
- Si pasa de 6 archivos de `src`, partir otra vez.

## Archivos
- src/Simulation/World/Terraforming/EarthReservations.cs
- src/Simulation/World/Terraforming/ReserveEarth.cs
- src/Simulation/World/Terraforming/CommittedEarth.cs
- src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs
- tests/Simulation.Tests/World/Terraforming/CancelClosingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**:
**Verde final**:

## Dependencias
- Depende de: 016b-2.
- Desbloquea: 016c, 022, 023, 025.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
