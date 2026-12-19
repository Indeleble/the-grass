# Historia 032: La carga del ciclo de vida comprueba la coherencia entre fichas

> **Épica**: ciclo-de-vida · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: menor 5 de `2026-12-19-ciclovida-recursos-revision-independiente.md` (r397): `LifecycleStateCodec.ReadSheet`/`Read` (`LifecycleStateCodec.cs:83-85, 112-132`) valida rangos de id pero no que la pareja sea recíproca y no uno mismo, que la madre de una gestación sea mujer y esté viva, ni que el padre sea hombre. `ConceptionStep.Run` (`ConceptionRoll.cs:56`) recorre por «id menor» suponiendo reciprocidad: un archivo dañado deja estados huérfanos en vez de rechazar la carga.
> **Especificación**: `colonos/ciclo-de-vida` y `partida/guardado` (aprobadas) · **ADR**: ADR-0012, ADR-0029

## Criterios de aceptación
- [ ] CA-H032-1: al final de `Read` se comprueba: pareja recíproca y distinta de uno mismo; madre de una gestación mujer y viva; padre hombre; un fallo da «guardado dañado» con la sección (`InvalidDataException`), sin cambiar el estado.
- [ ] CA-H032-2: tests por regla (pareja A→B con B→C; gestación con madre hombre; padre mujer) que fallan hoy por aserción; el guardado sano carga igual.
- [ ] CA-H032-3: sin cambio de hash en partidas sanas.

## Archivos
Producción: 1-2 (`LifecycleStateCodec.cs` y, si hace falta, un validador aparte). Recontar contra `main`.

## Dependencias
Depende de: ciclo-de-vida 026 (hecha). Registro: `hallazgos-abiertos.md` (r397).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: solo carga)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
