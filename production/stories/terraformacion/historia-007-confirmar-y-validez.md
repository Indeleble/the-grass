# Historia 007: Comando de confirmar y validez del encargo

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r77-terraformacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 11 y 16
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-17a, CA-18, CA-29e, CA-30b, CA-30c, CA-30d, CA-61 (la consulta), CA-93a
**Requisitos**: TR-terra-004
**ADR**: ADR-0003 (estado: aprobado); ADR-0001 (estado: aprobado), D7 (canal en las caras); ADR-0029 — raíz de composición (**sin escribir**)
**Resumen del ADR**: un comando valida sin mutar y se aplica en la fase 1 en el orden total.
**Versión del ADR**: ver cabecera del ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: motivo de rechazo con ID estable en inglés (glosario).
- Prohibido: validar con la lámina de agua del momento.
- Límite: jugador, mod y modo de validación usan el mismo comando.

## Criterios de aceptación
- [x] CA-17a y CA-18: no construible si la huella toca un edificio o comparte celda con otro encargo sin terminar. — `Confirm_TheBatterAloneTouchesABuilding_…`, `Confirm_SharingACellWithAnUnfinishedOrder_…`, `Confirm_TouchingAnUnfinishedOrder…`, `Confirm_OverAFinishedOrder_…`
- [x] CA-30b y CA-30d: identificadores en el orden de secuencia; el segundo solapado se rechaza sin cambiar el estado. — `Confirm_InAnyOrderOfArrival_…` (6 órdenes), `Confirm_TwoOverlappingInOneStep_…`
- [x] CA-30c: mod y jugador, mismo resultado y mismo motivo. — `Confirm_FromAModAndFromThePlayer_…`
- [x] CA-61: consulta de huellas sin terminar para quien coloque edificios o acopios. — `TryGetUnfinishedAt_…` (la consulta; rechazar el edificio es de construcción/edificios)
- [x] CA-29e: una cara con acequia bloquea el cambio de columna de sus dos celdas, con motivo de obra hidráulica; sin la acequia se admite. La acequia es un doble del canal por cara de la rejilla (`rejilla-del-terreno/historia-008`): obras hidráulicas aún no tiene comando. — `Confirm_ChangingACellOfAFaceWithAChannel_…`
- [x] CA-93a: el agua visible hoy (fuera del mapa estático) no invalida un corte: con agua y sin ella, misma clase, mismos motivos y mismo coste. — `Validation_ReadsNothingOfTheWater` (la validación no recibe ningún lector del agua) y `Evaluate_ACut_…`

## Notas de implementación
- Edificios, acopios y obras hidráulicas se preguntan por la ocupación de la rejilla; el doble de test los coloca.
- `ConfirmWorkOrder.cs` declara `terraforming.confirm` (ID propuesto, va al glosario) y su `Register(CommandTypeRegistry)`; el códec va aparte. Registrarlos en SimCli y en el juego es de ADR-0029.

## Fuera de alcance
- Caminos y «respetar caminos» (014).

## Archivos
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrderCodec.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrderHandler.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/WorkOrders.cs (huella de cada encargo, en su estado y su hash)
- tests/Simulation.Tests/World/Terraforming/ConfirmWorkOrderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter FullyQualifiedName~ConfirmWorkOrderTests`, solo con firmas: `Con error: 28, Superado: 1, Total: 29`; fallan con `System.NotImplementedException : The method or operation is not implemented.` El que pasa (`Validation_ReadsNothingOfTheWater`, CA-93a) es estructural: comprueba qué recibe la validación, y la firma ya lo fija.
**Verde final** (lo rellena /dev-story): `dotnet build` sin warnings, `dotnet format --verify-no-changes` sin cambios y `dotnet test TheGrass.sln`: Simulation 7635/7635; Presentation 1128/1129, con `PatternValidatorTests.ExamplePattern_ValidatesInUnder50MicrosecondsOnAverage` (tiempos, ajeno) en verde al repetirlo solo. La primera batería falló en `CommandRulesTests` (el comando declaraba `Register`): corregido con `ConfirmWorkOrder.Register`.

## Desviaciones y decisiones
- [PREGUNTA: aplicada la recomendada — el trabajo de cada tramo se calcula al confirmar con F1 y los términos de tierra de F3; todo corte cuenta como tierra] La roca (factor y profundidad) necesita la referencia de generación: la pone la 013, que tiene que cambiar `WorkOrderValidation.Definition`. Muros (012) y plantas (024) tampoco suman todavía. La 009 sustituye el cálculo de volúmenes por `SegmentVolumes`.
- [PREGUNTA: aplicada la recomendada — un edificio es una celda con `CellOccupancy.NoBuilding`] Quien escriba la ocupación no puede poner ese bit en un acopio (regla 5: un acopio no impide la obra). Un pozo o shaduf que lo ponga se rechazará con el motivo de edificio.
- [PREGUNTA: aplicada la recomendada — sin huella de confirmación todavía] Aún no hay vista previa de la que nazca el comando; la añade la 021 (ADR-0003 D7).
- `WorkOrders` sigue fuera del hash de la partida: `SessionStates.RequireSavable` exige que todo estado del hash se pueda guardar y los encargos no se guardan hasta la 022. Lo monta `montaje/historia-020` (terraformación en la raíz) con la 022, que también registra el comando, el códec y el manejador.
- El comando admite jugador, sistema (modo de validación) y mod. Motivos (`ReasonCode`): 1 `not_on_map`, 2 `building_in_footprint`, 3 `hydraulic_work`, 4 `overlaps_work_order`, 5 `batter_does_not_land`, 6 `slope_too_steep`; van al glosario junto a `terraforming.confirm`.
- El resultado del comando aplicado es el identificador del encargo. Un área vacía o con celdas repetidas es un comando mal formado (deuda de la 004).
- El registro está en la clase `ConfirmWorkOrder`, no en el comando: ADR-0003 D1 no admite métodos propios en un comando.
- El test de pendiente excesiva se corrigió después de la implementación (dos celdas en línea no forman triángulo): commit propio `test(terraformacion-007)`.
- Sin soak (`SimCli` todavía sin terraformación; decisión del usuario del 2026-12-04).

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `ConfirmWorkOrder.cs`, `ConfirmWorkOrderCodec.cs`, `ConfirmWorkOrderHandler.cs`, `WorkOrderValidation.cs`, `WorkOrders.cs`, `ConfirmWorkOrderTests.cs`
1. La consulta de solape recorre todos los encargos, también los terminados, por cada celda de la huella. — Consecuencia: confirmar se encarece según se acumulan encargos. — Propuesta: medir con SimCli (historia 023).
2. `WorkOrders.Create` admite no recibir huella. — Consecuencia: un encargo creado sin ella (los de camino, 014a) no bloquearía solapes. — Propuesta: deuda (disparador: historia 014a; hacerla obligatoria).
3. El coste de un corte en roca sale como el de tierra. — Consecuencia: trabajo menor que el de F3 en cuanto se monte la obra. — Propuesta: deuda (disparador: historia 013).
4. El comando del jugador no lleva huella de confirmación. — Consecuencia: con vista previa, se aplicaría un resultado distinto del visto. — Propuesta: deuda (disparador: historia 021).

## Dependencias
- Depende de: production/stories/terraformacion/historia-005-talud-sobre-la-rejilla.md, production/stories/terraformacion/historia-006-encargos-como-estado.md, production/stories/comandos/historia-012-huella-de-confirmacion.md, production/stories/rejilla-del-terreno/historia-008-canales-por-cara.md y production/stories/rejilla-del-terreno/historia-009-entidades-sobre-la-rejilla.md
- Desbloquea: historias 008, 012, 014a y 021 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
