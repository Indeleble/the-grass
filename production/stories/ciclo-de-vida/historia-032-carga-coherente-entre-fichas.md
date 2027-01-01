# Historia 032: La carga del ciclo de vida comprueba la coherencia entre fichas

> **Épica**: ciclo-de-vida · **Estado**: Implementada · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: menor 5 de `2026-12-19-ciclovida-recursos-revision-independiente.md` (r397): `LifecycleStateCodec.ReadSheet`/`Read` (`LifecycleStateCodec.cs:83-85, 112-132`) valida rangos de id pero no que la pareja sea recíproca y no uno mismo, que la madre de una gestación sea mujer y esté viva, ni que el padre sea hombre. `ConceptionStep.Run` (`ConceptionRoll.cs:56`) recorre por «id menor» suponiendo reciprocidad: un archivo dañado deja estados huérfanos en vez de rechazar la carga.
> **Especificación**: `colonos/ciclo-de-vida` y `partida/guardado` (aprobadas) · **ADR**: ADR-0012, ADR-0029

## Criterios de aceptación
- [x] CA-H032-1: al final de `Read` se comprueba: pareja recíproca y distinta de uno mismo; madre de una gestación mujer y viva; padre hombre; un fallo da «guardado dañado» con la sección (`InvalidDataException`), sin cambiar el estado.
- [x] CA-H032-2: tests por regla (pareja A→B con B→C; gestación con madre hombre; padre mujer) que fallan hoy por aserción; el guardado sano carga igual.
- [x] CA-H032-3: la comprobación de la carga no cambia el hash de una partida sana. (La simulación sí cambia en un caso, ver «Decisiones propias»: la gestación de una madre que muere a mitad de día.)

## Archivos
Producción: 1-2 (`LifecycleStateCodec.cs` y, si hace falta, un validador aparte). Recontar contra `main`.

## Dependencias
Depende de: ciclo-de-vida 026 (`Lista`, no hecha; esta historia no necesita su soak). Registro: `hallazgos-abiertos.md` (r397).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (La simulación cambia: la gestación se pierde al morir la madre, no al cierre del día. El soak actual no puede verlo, porque su línea base declara ausente `founders` y `settlers.lifecycle` es constante; se espera el mismo hash. Lo cubre `LifecycleDeathTests`.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Decisiones propias
- [Confirmado por el usuario, 2027-01-01] «Madre viva» rechazaba guardados sanos: la gestación de una mujer muerta a mitad de día seguía en la tabla hasta el cierre (TD-274). Ahora se pierde al morir ella (caso 2 de la especificación): `PregnancyTable` se suscribe a las muertes en `SessionStates`. Cambia el estado, y el hash, solo si muere una embarazada fuera del sorteo diario.
- La reciprocidad de la pareja se exige a los vivos: la ficha congelada de un difunto puede seguir apuntando a quien volvió a emparejarse. «No uno mismo» se exige a todas.
- El padre se comprueba en la gestación, no en las fichas de los hijos (el criterio no lo pide).
- Deuda pagada: TD-274; TD-127 (nombres en NFC; su parte (b) la cierra la 031).

## Archivos tocados
Producción (5): `LifecycleCoherence.cs` (nuevo), `LifecycleStateCodec.cs`, `PregnancyTable.cs`, `SessionStates.cs`, `LifecycleBinding.cs` (TD-127).

## Evidencias
**Fallo inicial**: `dotnet test tests/Simulation.Tests -m:1` filtrado a `LifecycleSaveTests|LifecycleDeathTests`:
- `Import_OfSheetsThatDoNotAgree_RejectsAndLoadsNothing` (6 casos): `Assert.Throws() Failure: No exception was thrown`.
- `ADeathInTheMiddleOfADay_EndsThePregnancyOfTheMother`: `Assert.False() Failure, Expected: False, Actual: True`.
- TD-127, `Load_ANameThatIsNotInFormC_IsRejectedByName` (3 casos): `Assert.Throws() Failure: No exception was thrown`.

**Verde final**: `dotnet test tests/Simulation.Tests -m:1` filtrado a `Settlers|Session|Content|Guardado|SimCli`, con las lentas -> 3488 pasan, 0 fallan; `dotnet format --verify-no-changes` de lo tocado limpio.

Tras traer `main` (2027-01-01): rápidas de la solución en verde (simulación: 12464 pasan, 0 fallan, 1 omitida); lentas de `Settlers`, `Session`, `Content` y `SimCli` en Release, 452 pasan, 0 fallan; `dotnet format` de lo tocado limpio; SimCli con río `--seed 1 --days 1`: 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, sin cambios.

## Revisión de código
Autorrevisión (2026-12-24), `tools/comprobar-premisas.ps1` sin hallazgos. APPROVED: la carga valida antes de aplicar (no cambia el estado al rechazar); las reglas viven en `LifecycleCoherence` y no engordan el códec; el orden de los suscriptores de muerte sigue siendo el de sus ids. Sin sugerencias.

Revisión independiente (`previa-r748-errores-ciclo.md`, 2026-12-24): sin defectos de comportamiento. Sus dos hallazgos, menores y de texto (esta ficha y el comentario de `SessionStates.cs`), están corregidos. Falta su repaso de los arreglos.
