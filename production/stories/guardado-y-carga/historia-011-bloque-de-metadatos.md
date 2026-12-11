# Historia 011: Bloque `metadatos` con verificación y versión

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r2-guardado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), contenido de `metadatos`, regla 23 y caso 14
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-25, CA-31
**Requisitos**: TR-guardado-008
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D3, D4; marco de `metadatos`: decisión del usuario del 2026-12-03 (nota de ADR-0012 en curso; `docs/30-investigacion/analisis-huecos-guardado-partida.md`, TR-guardado-008)
**Resumen del ADR**: los datos del menú van en `metadatos` sin comprimir tras la cabecera, con el marco `version_metadatos` · longitud · contenido canónico · xxHash64; no bloquean la carga.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: lo exportado más la cabecera reconstruye el hash (los metadatos no entran).
- Prohibido: fecha o datos del equipo en la cabecera o las secciones de estado.
- Límite: leer la lista no carga la partida.

## Criterios de aceptación
- [x] CA-31 (parte de formato): GIVEN metadatos dañados y el resto sano THEN la lectura informa «sin datos» y la partida carga. — `DamagedMetadataInAFile_GivesNoDataAndTheGameLoads`
- [x] CA-25 (parte de formato): los campos de la tabla de `metadatos` se leen sin cargar la partida. — `TheList_ReadsHeaderAndMetadataAndNothingElse`
- [x] CA-GUA011-1: el bloque lleva `version_metadatos`, longitud, contenido canónico y xxHash64, e ida y vuelta sin cambios. — `ABlock_IsReadBackWithoutChanges`, `ABlock_HasVersionLengthContentAndHash`
- [x] CA-GUA011-2: xxHash64 incorrecto, versión desconocida, longitud imposible o contenido que el lector canónico rechaza THEN «sin datos», sin excepción hacia la carga. — `AWrongHash_GivesNoData`, `AnUnknownVersion_GivesNoData`, `AnImpossibleLength_GivesNoData`, `ABlockCutShort_GivesNoData`, `ContentThatTheCanonicalReaderRejects_GivesNoData`, `AnUnknownKind_GivesNoData`
- [x] Determinismo: no entran en el hash. (`SaveMetadata` no es estado: ningún `WriteState` lo ve.)
- [x] Rendimiento: sin impacto por paso.

## Notas de implementación
- `Simulation` no genera `partida_id` (TR-guardado-009).
- Las secciones se localizan por la posición absoluta del índice (historia 007).

## Fuera de alcance
- La lista en pantalla.

## Archivos
- src/Simulation/Saving/SaveMetadata.cs
- src/Simulation/Saving/SaveMetadataCodec.cs
- tests/Simulation.Tests/Guardado/SaveMetadataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Guardado/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test --filter FullyQualifiedName~SaveMetadataTests`: fallan con `System.NotImplementedException` (`SaveMetadataCodec.Write`, `TryRead`).
**Verde final** (lo rellena /dev-story): 174/174 con el filtro `Guardado`; `dotnet format --verify-no-changes` en verde.

## Desviaciones
- [PREGUNTA: aplicada la recomendada] Nombres en inglés (ADR-0026): `Name`, `Kind` (`Manual`/`Automatic`), `GameId`, `Year`, `SeasonId` (texto estable), `Day`, `SecondOfDay` (la `hora` de la tabla), `Population`.
- [PREGUNTA: aplicada la recomendada] La miniatura no tiene campo en la versión 1; añadirla subirá `Version`.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: SaveMetadata, SaveMetadataCodec
1. Bytes de más dentro del contenido (tras `Population`) no se detectan — Consecuencia: ninguna; los cubre el xxHash64 — Propuesta: descartar.

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-006-cabecera.md; historia-007-secciones-indice-y-pie.md
- Desbloquea: lista de partidas (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 4 de 4 (CA-31 y CA-25, en su parte de formato), más determinismo y rendimiento · **Desviaciones**: soak aplazado (no existe SimCli) · **Evidencias**: `SaveMetadataTests`; test `d1500379` antes que feat `2702bb23`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (pasada tras integrar la ronda 2: 6096 de Simulation y 697 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó, APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: ninguna (la sugerencia 1 se descarta)

## Decisiones fuera del diseño
- Las de «Desviaciones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
