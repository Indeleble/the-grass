# Historia 006: Encargos y tramos como estado

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r74-terraformacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 2, 11 («Sin marcas en el terreno») y «Estados y transiciones»
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): la parte de estado de CA-03 y CA-36
**Requisitos**: TR-terra-002, TR-terra-004
**ADR**: ADR-0005 y ADR-0006 (estado: aprobado), tablas de entidades
**Resumen del ADR**: encargos y tramos son entidades con identificador estable, hasheables y exportables.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo el dueño escribe; transiciones solo las de las tablas.
- Prohibido: marca por celda de la herramienta o de la obra.
- Límite: sin asignaciones por paso en reposo.

## Criterios de aceptación
- [x] Cada transición de las tablas de encargo y de tramo tiene un test; una transición que no está en la tabla se rechaza. — `An_order_takes_only_the_transitions_of_its_table`, `A_segment_takes_only_the_transitions_of_its_table`, `A_started_order_finishes_only_when_every_segment_has_finished`, `A_closing_order_is_cancelled_when_every_segment_has_finished_or_been_abandoned`
- [x] Los identificadores se asignan en el orden de creación y el estado entra en el hash. — `Identifiers_are_given_in_the_order_of_creation`, `The_same_history_gives_the_same_hash_and_each_difference_changes_it`, `Where_a_blocked_order_came_from_enters_the_hash`
- [x] CA-36 (parte de estado): un encargo sin cambios pasa a Terminado con trabajo 0. — `An_order_without_changes_is_finished_with_no_work`

## Fuera de alcance
- Comandos (007), aplicar al terreno (008).

## Archivos
- src/Simulation/World/Terraforming/WorkOrders.cs
- src/Simulation/World/Terraforming/Segments.cs
- src/Simulation/World/Terraforming/SegmentState.cs
- tests/Simulation.Tests/World/Terraforming/WorkOrderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WorkOrderTests"`, con solo las firmas:
```
System.NotImplementedException : The method or operation is not implemented.
Con error! - Con error:    29, Superado:     0, Omitido:     0, Total:    29
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation 7526 pasan, 0 fallan; Presentation 1119 pasan, 0 fallan. `dotnet build` sin warnings y `dotnet format --verify-no-changes` sin cambios.

## Decisiones y desviaciones
Sesión sin usuario: cada una es la recomendada aplicada.
- `[PREGUNTA: aplicada la recomendada]` Las dependencias (004, entidades 001) no estaban `Hecha` sino implementadas; se siguió adelante.
- `[PREGUNTA: aplicada la recomendada]` Los tramos tienen identificador propio de su tabla (ADR-0006) y el orden de servicio entre encargos es (identificador de encargo, identificador de tramo): `AppendInServiceOrder`.
- `[PREGUNTA: aplicada la recomendada]` Un encargo sin tramos nace Terminado al crearse; «Confirmado sin empezar → Terminado» no se puede pedir aparte.
- `[PREGUNTA: aplicada la recomendada]` `AddClosingSegment` (solo en Cerrando, solo corte o relleno) se añade aquí para que las filas de la tabla sobre tramos de cierre tengan efecto; calcular los cierres es de la 015.
- `[PREGUNTA: aplicada la recomendada]` Las condiciones «Cuándo» que dependen de otros sistemas (material reservado, agua, primer efecto) no se comprueban: quien pide la transición responde de ellas. Sí se comprueban las que dependen de este estado (tarea del tramo, cierre, tramos terminados o abandonados).
- `[PREGUNTA: aplicada la recomendada]` Cambiar el estado de un encargo no cambia el de sus tramos.
- `WorkOrders` implementa `IHashableState`, pero no está registrado en la sesión de juego (`src/Simulation/Session`, de otra sesión): lo hará la historia que lo monte.
- Sin soak (indicación del encargo).

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `WorkOrders.cs`, `Segments.cs`, `SegmentState.cs`, `WorkOrderTests.cs`
1. Cancelar o pasar a Cerrando un encargo no cancela sus tramos sin terminar. — Consecuencia: tras cancelar sin empezar, sus tramos siguen Pendientes y se sirven en `AppendInServiceOrder`. — Propuesta: deuda (disparador: historia 015).
2. Los tramos de un encargo Bloqueado aceptan En ejecución y Terminado. — Consecuencia: si obras no mira el estado del encargo, avanzaría una obra bloqueada. — Propuesta: deuda (disparador: historia 025).
3. `WorkOrders` no está en el hash de la partida. — Consecuencia: al crear encargos en una partida, no entrarían en el hash ni en el soak. — Propuesta: deuda (disparador: historia 007 o la que lo monte en la sesión).

## Dependencias
- Depende de: production/stories/terraformacion/historia-004-tramos-y-orden.md y production/stories/entidades/historia-001-tabla-e-identidad.md
- Desbloquea: historias 007 y 010 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin soak, por indicación del encargo.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia nada visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
