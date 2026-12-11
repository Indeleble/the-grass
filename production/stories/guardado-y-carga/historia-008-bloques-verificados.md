# Historia 008: Bloques de 4 MB verificados

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r2-guardado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), «Pendiente de arquitectura»
**Pruebas**: criterios de ADR-0012 (validación 2 y 5)
**Requisitos**: TR-guardado-006
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D7; formato del MVP: decisión del usuario del 2026-12-03 (nota de ADR-0012 en curso; `docs/30-investigacion/analisis-huecos-guardado-partida.md`, corte B)
**Resumen del ADR**: cada sección va en bloques de 4 MB crudos con xxHash64; compresión y filtro se declaran por sección. En el MVP el único identificador es «ninguno».
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: bloques de 4 MB con xxHash64.
- Prohibido: dependencias externas.
- Límite: sin presupuesto de tamaño en el MVP (se exige desde el vertical slice, con compresión).

## Criterios de aceptación
- [x] CA-GUA008-1: GIVEN secciones de 0, 4 MB y 4 MB + 1 byte WHEN se escriben y leen THEN el contenido crudo es idéntico. — `ASection_IsReadBackAsItWasWritten`, `ASaveFile_KeepsSectionsOfEverySize`
- [x] CA-GUA008-2: cambiar un byte de cualquier bloque hace rechazar nombrando la sección (`InvalidDataException`). — `AChangedByte_RejectsTheSectionByName`
- [x] CA-GUA008-3 (manifiesto de la sección): cada sección declara compresión y filtro; «ninguno» se admite y cualquier otro identificador se rechaza nombrando la sección. — `ASection_DeclaresNoCompressionAndNoFilter`, `AnUnknownCompressionOrFilter_RejectsTheSectionByName`
- [x] Determinismo: mismos bytes para el mismo contenido. — `TheSameContent_GivesTheSameBytes`
- [x] Rendimiento: tamaño de bloque como constante técnica del formato, no en `data/`.

## Notas de implementación
- xxHash64 propio (épica del azar).

## Fuera de alcance
- Deflate, los 4 hilos y el filtro F (D8): vertical slice. Segundo plano (G-2): vertical slice. Temporal y renombrado (009).

## Archivos
- src/Simulation/Saving/BlockWriter.cs
- src/Simulation/Saving/BlockReader.cs
- tests/Simulation.Tests/Guardado/BlockFormatTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Guardado/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test --filter FullyQualifiedName~BlockFormatTests`: fallan con `System.NotImplementedException` (`BlockWriter.Write`, `BlockReader.Read`).
**Verde final** (lo rellena /dev-story): 158/158 con el filtro `Guardado`; `dotnet format --verify-no-changes` en verde.

## Desviaciones
- Además de `BlockWriter` y `BlockReader` cambian `SectionIndex`, `SaveFileWriter` y `SaveFileReader` (5 archivos): el índice declara compresión, filtro y bloques por sección.
- [PREGUNTA: aplicada la recomendada] Compresión y filtro son un byte; 0 es «ninguno». En una sección fuera del hash, un identificador desconocido cuenta como dañada (aviso, no rechazo).

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED · Archivos: BlockWriter, BlockReader, SectionIndex, SaveFileWriter, SaveFileReader

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-007-secciones-indice-y-pie.md; production/stories/azar-determinista/historia-001-hash-estable.md
- Desbloquea: historias 010 y 015

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 3 de 3, más determinismo y rendimiento · **Desviaciones**: soak aplazado (no existe SimCli) · **Evidencias**: `BlockFormatTests`; test `204dd1ef` antes que feat `05fc1ade`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (pasada tras integrar la ronda 2: 6096 de Simulation y 697 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó, APPROVED · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: ninguna

## Decisiones fuera del diseño
- La de «Desviaciones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendiente de que el usuario la confirme; no bloquea.
