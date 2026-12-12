# Historia 008b: `needs.shelter` y el cambio de día de las jornadas como proceso

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r38-montaje
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b (incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (aprobada), refugio diario y regla 5b (la jornada pedida rige desde el día siguiente)
**Requisitos**: TR-ciclo-005
**ADR**: ADR-0029 (aprobado), D4 y D10 historia 8 (parte b)
**Resumen del ADR**: `needs.shelter` pasa a ser proceso de cierre del día, después de `lifecycle.daily`, y alguien llama a `DayScheduleBook.StartNewDay()` al cambiar de día.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: C5 (parte diaria); TD-232 (ampliada: `StartNewDay`)
**Comprobado en el código (2026-12-12)**: `ShelterAssignment` declara el descriptor `needs.shelter` (cierre del día, después de `lifecycle.daily`) y tiene `Run(ReadOnlySpan<SettlerId> living)`, pero no es `IStepProcess` (`ShelterAssignment.cs:27-37`). Nadie llama a `DayScheduleBook.StartNewDay()` (`SetWorkdayCommand.cs:24`).

## Criterios de aceptación
- [ ] CA-MON008b-1: `needs.shelter` es un `IStepProcess` con su descriptor actual; en cada cierre de día asigna refugio a los vivos (en orden de id) como `ShelterAssignment.Run`.
- [ ] CA-MON008b-2: GIVEN un `needs.set_workday` aplicado el día d THEN el horario del edificio cambia al empezar d+1 y no antes; sin peticiones, `StartNewDay` no cambia nada.
- [ ] CA-MON008b-3: un colono sorteado para morir ese día (lista de `lifecycle.daily`) no recibe plaza.
- [ ] CA-MON008b-4: con `IHousingPlaces` neutro (sin viviendas) nadie recibe plaza y no hay error.
- [ ] Determinismo: hash igual tras 10 días con dos órdenes de alta distintos.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: `StartNewDay` lo llama el mismo proceso `needs.shelter`, al final del cierre del día, porque ambos son el cierre diario de necesidades; sin identificador de proceso nuevo]`.
- `[PREGUNTA: aplicada la recomendada: los sorteados para morir llegan por un lector de solo lectura que expone `lifecycle.daily` (007); si 007 no lo expone, se añade aquí sin tocar su lógica]`.

## Fuera de alcance
- Registro en la raíz y lista dorada (010a).

## Archivos
- src/Simulation/Settlers/Needs/ShelterProcess.cs (nuevo) o `ShelterAssignment.cs`
- src/Simulation/Settlers/Needs/SetWorkdayCommand.cs (solo si `DayScheduleBook` necesita exponer algo)
- src/Simulation/Settlers/Lifecycle/LifecycleDailyProcess.cs (lector de los sorteados, si 007 no lo dejó)
- tests/Simulation.Tests/Settlers/Needs/ShelterProcessTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~ShelterProcessTests|FullyQualifiedName~Drawn_AfterADayClose"`, 8 fallan y 1 pasa (`Descriptor_IsThatOfNeedsShelter`, ya declarado).
- 7 de `ShelterProcessTests`: `System.NotImplementedException` en `ShelterProcess.Run`.
- `Drawn_AfterADayClose_HoldsThoseDrawnToDie`: `Expected: [SettlerId { Value = 2 }]  Actual: []`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 007 (arista hacia `lifecycle.daily` y lista de sorteados); 006.
- Desbloquea: 010a.
- En paralelo con: nada del grupo 3.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
