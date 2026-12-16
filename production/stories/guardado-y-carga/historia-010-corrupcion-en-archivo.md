# Historia 010: Rechazo de archivos corruptos o truncados

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r3-guardado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), regla 25 y casos 13 y 14
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-30, CA-40; criterios de ADR-0012 (validación 5)
**Requisitos**: TR-guardado-010 (parte «dañado»)
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D13, D14
**Resumen del ADR**: bloque, índice, cabecera, validación o hash del pie distintos rechazan la carga nombrando la sección, salvo las secciones fuera del hash.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: comprobar el hash del pie en toda carga.
- Prohibido: reparar o cargar a medias.
- Límite: —

## Criterios de aceptación
- [x] CA-30: GIVEN un archivo con la cabecera ilegible WHEN se intenta cargar THEN sale el rechazo sin tocar la partida en curso. — `UnreadableHeader_*`
- [x] CA-40: GIVEN la sección de presentación dañada THEN entra, informa de que falta y el hash de estado coincide. — `DamagedPresentation_LoadsAndSaysItIsMissing`
- [x] CA-GUA010-1: con un archivo válido, para cada sección: byte cambiado, truncado en cada frontera y ids desordenados dan rechazo con el nombre de la sección. — `ChangedByteInASection_*`, `FileCut*`, `UnorderedContentIds_*`, `SectionCutShortWithAValidBlockHash_*`; ids de entidad en `TableLoadTests`. Un archivo truncado se rechaza sin nombre de sección (ver decisiones).
- [x] Determinismo: cargar es exacto.
- [x] Rendimiento: sin impacto.

## Notas de implementación
- Cámara por defecto, avisos y diálogos son de Presentación.

## Fuera de alcance
- Historia 012: versiones.

## Archivos
- src/Simulation/Saving/BlockReader.cs
- src/Simulation/Saving/FormatVersionCheck.cs
- tests/Simulation.Tests/Guardado/CorruptionTests.cs, ContentSystems.cs, AtomicLoadTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (commit 3c236caa): `ChangedByteInASection_IsRejectedByName` en las 4 secciones: `Expected: "stock" · Actual: null` (`LoadResult.Section`). Los otros 24 casos ya pasaban: el rechazo lo daban las historias 005, 007 y 008.
**Verde final** (commit 554f927d; batería completa al cerrar la sesión): 6198 + 697 tests en verde, build sin warnings, format sin cambios.
**Soak**: aplazado (sin línea base).

## Desviaciones y decisiones
- `[PREGUNTA: aplicada la recomendada]` Un archivo truncado se rechaza como «cortado», sin sección: el índice que las localiza va al final y se ha perdido.
- Los archivos reales no son los previstos: el nombre de la sección sale del lector de bloques (`InvalidDataException` es sellada, así que viaja en `Exception.Data`).

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED · Archivos: BlockReader, FormatVersionCheck

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-005-carga-que-construye-un-mundo-nuevo.md; production/stories/guardado-y-carga/historia-007-secciones-indice-y-pie.md; production/stories/guardado-y-carga/historia-008-bloques-verificados.md
- Desbloquea: historia 015

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
