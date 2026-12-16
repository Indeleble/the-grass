# Historia 016b-3: La tierra de los cortes del mismo cierre

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r188-tierra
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
- [x] CA-74 (cableado): un relleno de cierre cuya tierra viene de un corte del mismo cierre se encarga con la 016b-2 sin reserva y la obtiene al terminar el corte, sin pasar por Esperando tierra.
- [x] CA-41b: un cierre que rellena con tierra del acopio reserva toda su tierra en el paso de la cancelación y nunca está en Esperando tierra.
- [x] CA-75: con 50 m³ reservados por el encargo en un acopio que sin esa reserva estaría vacío, y un borde que necesita 50 m³, la reserva se devuelve antes y el cierre reserva esos 50 m³.
- [x] CA-05d: con colonos ilimitados ningún encargo queda en Cerrando.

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
**Fallo inicial**: `CancelClosingTests.Reserve_AClosingFillWhoseEarthComesFromAClosingCut_IsServedWhenTheCutIsDone` (commit b9df3a66): tras terminar el corte del cierre, `terraforming.reserve_earth` del relleno sirve 0 (esperado 1), porque `ReserveEarthHandler` rechazaba los encargos en Cerrando y `LiveSegmentsOfGroup` no contaba sus rellenos, así que el corte no guardaba tierra para ellos.
**Verde final**: rápidas 9397/9397 (1423 Presentation + 7974 Simulation), lentas de Terraforming 12/12; build sin warnings y `dotnet format` limpio. CA-41b y CA-75 y CA-05d quedan cubiertas por `Cancel_AClosingFillWithEarthInAStockpile_ReservesItAtOnce` y `Cancel_WhenTheOrderHeldTheOnlyEarth_TheClosingFillReservesIt` (pasaban ya con la 016b-2 y quedan como guardas); el soak no se ha pasado: ver informe.

## Dependencias
- Depende de: 016b-2.
- Desbloquea: 016c, 022, 023, 025.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-15 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: CommittedEarth.cs, ReserveEarth.cs, ClosingBatters.cs, ClosingSurroundings.cs, UnderwaterProcess.cs, CancelClosingTests.cs
1. `ClosingBatters.OwnersOf` reparte las celdas entre bordes antes de saber cuáles se rechazan, así que un borde que queda como escalón abierto aún se queda sus celdas — Consecuencia: otro borde puede perder celdas que nadie cierra; cambiaría los volúmenes del plan, es de diseño — Propuesta: deuda (disparador: cuando un test de CA-93 lo muestre o se decida en `/propagate-design-change`; [PREGUNTA] a la principal)
2. `CauseOf` y `Close` de 5 y 4 parámetros, y el umbral de agua duplicado entre `ClosingSurroundings` y `UnderwaterProcess` — Consecuencia: dos umbrales podían divergir — Propuesta: arreglado en f23c9990

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
