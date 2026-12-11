# Historia 007: Secciones, pie, índice y cola

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r2-guardado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), «Pendiente de arquitectura»
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-40; criterios de ADR-0012 (validación 2)
**Requisitos**: TR-guardado-002, TR-guardado-006
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D4; formato del MVP: decisión del usuario del 2026-12-03 (nota de ADR-0012 en curso; `docs/30-investigacion/analisis-huecos-guardado-partida.md`, corte B y TR-guardado-008)
**Resumen del ADR**: cabecera · metadatos · secciones de estado en orden de `SystemId` · secciones fuera del hash (`registro-ordenes`, `presentacion`) · pie con hashes · índice · cola de tamaño fijo.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: secciones en orden de `SystemId`, índice al final; `Simulation` recibe un `Stream`.
- Prohibido: guardar índices derivados o publicaciones.
- Límite: escritura en un solo pase.

## Criterios de aceptación
- [x] CA-GUA007-1: GIVEN secciones de varios sistemas WHEN se escriben y leen en un `Stream` en memoria THEN el orden y el contenido son los de D4 y el pie lleva el hash total y por sistema. — `WrittenAndRead_KeepsTheContentAndTheHashes`, `Written_FollowsTheOrderOfTheDecision`
- [x] CA-GUA007-2: archivo sin cola válida: truncado, rechazo. — `ATruncatedFile_IsRejected`
- [x] CA-GUA007-3: `presentacion` ausente o dañada: la carga sigue y se informa; `registro-ordenes` dañado: registro vacío y se informa. — `ADamagedPresentation_IsLeftOutAndReported`, `ADamagedCommandLog_IsLeftOutAndReported`, `AMissingPresentation_IsReported`
- [x] CA-GUA007-4: dos secciones con el mismo ID fallan al escribir (`InvalidOperationException` (confirmado por el usuario, 2026-12-05)). — `TwoSectionsWithTheSameId_CannotBeWritten`
- [x] CA-GUA007-5: el índice guarda la posición absoluta de cada sección, de modo que un `metadatos` dañado (longitud incluida) no impide encontrar las demás. — `ADamagedMetadataBlock_DoesNotHideTheSections`
- [x] Determinismo: dos guardados del mismo estado dan los mismos bytes. — `TwoSavesOfTheSameContent_GiveTheSameBytes`
- [x] Rendimiento: sin impacto por paso.

## Notas de implementación
- `Simulation` no interpreta los bytes de `presentacion`. La sección `terreno-instantanea` es de la épica del terreno (vertical slice) y el contenido de `mod:<id>`, de la historia 016.

## Fuera de alcance
- Historia 008: bloques verificados. Compresión: vertical slice.

## Archivos
- src/Simulation/Saving/SaveFileWriter.cs
- src/Simulation/Saving/SaveFileReader.cs
- src/Simulation/Saving/SectionIndex.cs
- tests/Simulation.Tests/Guardado/SaveFileLayoutTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Guardado/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test --filter FullyQualifiedName~SaveFileLayoutTests`: los casos fallan con `System.NotImplementedException` (`SaveFileWriter.Write`, `SaveFileReader.Read`).
**Verde final** (lo rellena /dev-story): 18/18 de `SaveFileLayoutTests`; 1071/1071 con los filtros `Guardado|Loop|Commands|Architecture`; `dotnet format --verify-no-changes` en verde. La batería completa se pasa al final de la sesión.

## Desviaciones
- [PREGUNTA: aplicada la recomendada] Los IDs de las secciones fuera del hash son `command-log` y `presentation` (ADR-0026).
- [PREGUNTA: aplicada la recomendada] `metadatos` es una región propia del índice, sin verificar en esta capa: su marco (historia 011) lo verifica. El pie lleva su xxHash64 en el índice; si falla, el archivo es dañado.
- [PREGUNTA: aplicada la recomendada] La cola son 16 bytes: posición del índice y su xxHash64.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: SaveFileWriter, SaveFileReader, SectionIndex
1. El escritor retiene en memoria cada sección completa antes de escribirla — Consecuencia: ninguna en el MVP (las secciones ya vienen en memoria) — Propuesta: descartar.

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-006-cabecera.md; production/stories/guardado-y-carga/historia-004-continuidad-en-memoria.md
- Desbloquea: historias 008, 010, 015

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 5 de 5, más determinismo y rendimiento · **Desviaciones**: soak aplazado (no existe SimCli) · **Evidencias**: `SaveFileLayoutTests`; test `e006aada` antes que feat `c5a35cd9`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (pasada tras integrar la ronda 2: 6096 de Simulation y 697 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó, APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: ninguna (la sugerencia 1 se descarta)

## Decisiones fuera del diseño
- Las de «Desviaciones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
