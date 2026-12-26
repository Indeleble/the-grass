# Historia 022: Lo fusionado llega a la vista sin esperar otro paso

> **Épica**: publicacion-a-la-vista · **Estado**: Hecha (2026-12-26) · **Capa**: Base · **Tipo**: Lógica · **Estimación**: S
> **Rama**: sesion/r844-veg-030 · **Última actualización**: 2026-12-26
> **Origen**: tanda B7 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-336 (está en `PublicationPool.cs`, que toca la 021).
> **ADR**: [ADR-0010](../../../docs/40-decisiones/adr-0010-publicacion-a-la-vista.md) (aprobado), D2
> **Hash**: no cambia. **Visible**: si la vista se retrasa más de 7 pasos y el juego se pausa, la pantalla llega al último paso.

## Defecto comprobado en el código
Sin búfer libre, los pasos se fusionan en el de la simulación, que solo salía con el paso siguiente. En pausa no hay paso siguiente: la vista se quedaba en el último encolado.

## Criterios de aceptación
- [x] CA-H022-1: al devolver la vista un búfer, lo que esperaba en el de la simulación sale en la siguiente toma, sin otro paso. — `Without_a_reader_the_first_steps_queue_up_and_the_rest_merge_in_the_simulation_buffer`
- [x] CA-H022-2: el paso que viene después lleva solo lo suyo; ningún suceso se repite ni se pierde, tampoco con dos hilos. — `The_step_after_the_merged_ones_left_carries_only_its_own_events`, `A_view_on_another_thread_receives_every_event_once_and_in_order`
- [x] CA-H022-3: un paso a medio escribir nunca sale. — `A_step_being_written_does_not_leave_when_the_view_gives_a_buffer_back`
- [x] CA-H022-4: una publicación completa que sale así no se envía dos veces, y una petición posterior no se confunde con ella. — `WhenItLeavesWithoutAStep_ItIsNotSentTwice`, `ARequestMadeAfterTheEarlierOneLeft_IsNotTakenForIt`

## Archivos (3)
`src/Simulation/Publication/PublicationPool.cs`, `PublisherRegistry.cs`, `FullSnapshot.cs`.

## Evidencias
**Fallo inicial** (2026-12-26, filtro `Publicacion`, rápidas): 5 fallan de 130. CA-H022-3 y la segunda de CA-H022-4 ya pasaban: protegen lo que el cambio podía romper.

```
PublicationPoolTests.The_step_after_the_merged_ones_left_carries_only_its_own_events
  Assert.Equal() Failure: Collections differ
  Expected: [[8, 9, 10, 11, 12], [13]]  Actual: [[8, 9, 10, 11, 12, ...]]
FullSnapshotTests.WhenItLeavesWithoutAStep_ItIsNotSentTwice
  Assert.True() Failure  Expected: True  Actual: False
```

**Verde final** (2026-12-26): `dotnet build` 0 avisos (Debug y Release); rápidas: Simulation 9972 y Presentation 2492, 0 fallan, 1 omitida. Lentas de `Publicacion`, `Publication`, `Session` y `Vegetation`: 47 pasan, 5 omitidas (presupuestos de tiempo). SimCli `--seed 1 --days 1`: 12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`; el hash no cambia. `dotnet format` sin cambios.

## Revisión de código
Autorrevisión (2026-12-26). Veredicto: APROBADA (falta la independiente).
- El búfer cambia de manos dentro del cerrojo y solo si no se está escribiendo; `Open` y `Submit` marcan ese tramo en el mismo cerrojo.
- El hilo de simulación sigue sin esperar nunca a la vista (D2).
- Si un publicador lanza a mitad de un paso, el búfer sigue marcado como a medio escribir y no sale.

## Dependencias
021.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio
