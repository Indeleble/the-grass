# Historia 009: Escritura en temporal y renombrado

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Hecha — 2026-12-06. Desbloqueada el 2026-12-06 al aprobarse ADR-0025 (TR-guardado-007): carpeta, nombre de archivo, limpieza de temporales y ensamblado (`Content`, `src/Content/Saves/`) decididos. La parte de `project.godot` (carpeta de usuario propia) y el barrido al arrancar son de `Game`: historia aparte, por crear.
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-guardado-009
> **Versión del manifiesto**: 2026-12-03c (al ejecutarse `/dev-story` se pone al día con la 2026-12-06) [PREGUNTA: aplicada la recomendada — la regla del manifiesto (temporal y renombrado, sin rutas en `Simulation`) no cambia; la principal confirma la versión]
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), regla 24 y caso 10
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-32, CA-36
**Requisitos**: TR-guardado-007
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D7; ADR-0025 — Archivos de guardado (estado: aprobado, 2026-12-06)
**Resumen del ADR**: el archivo se escribe en un temporal junto al destino y se vuelca a disco antes de renombrar (`AtomicFileWrite`); `Commit` solo si el coordinador dio el guardado por correcto; `IsSaveFile` y el saneado del nombre; carpeta `%APPDATA%\The Grass\saves`, extensión `.tgsave`; el barrido de temporales huérfanos solo borra el patrón exacto y no entra en subcarpetas.
**Versión del ADR**: 2026-12-06 (ADR-0025)
**Ensamblado**: Content (`src/Content/Saves/`, carpeta nueva autorizada por ADR-0025), usado por `Game` y SimCli
**APIs de Godot**: Ninguna en esta historia (la carpeta de usuario del proyecto es de `Game`)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: temporal y renombrado; `Simulation` recibe un `Stream`.
- Prohibido: rutas o carpetas en `Simulation`.
- Límite: —

## Criterios de aceptación
- [x] CA-36: GIVEN la escritura interrumpida a la mitad WHEN se vuelve a arrancar THEN el guardado anterior carga y el archivo a medias no aparece. — `AtomicFileWriteTests.Dispose_WithoutCommit_KeepsPreviousSaveAndDeletesOwnTemporary`, `DeleteOrphanTemporaries_RemovesOnlyTheExactTemporaryPatternAndSkipsSubfolders`, `SaveFilesTests.IsSaveFile_OnlyNamesEndingInTheExtension`
- [x] CA-32 (parte de archivo): GIVEN un destino que falla por falta de espacio THEN no se borra ningún archivo y el anterior sigue intacto. — `Dispose_AfterFailureInTheCoordinator_DoesNotDeleteOtherFilesNorTranslateTheException`, `Commit_FailPolicyWithExistingDestination_ThrowsLeavesItIntactAndRemovesTemporary` (el fallo se simula con una excepción del coordinador; la falta real de espacio no se reproduce)
- [x] Determinismo: no toca la simulación (`src/Content/Saves/`, sin referencias desde `Simulation`).
- [x] Rendimiento: sin impacto (el coste del volcado a disco se mide en la historia 015).

## Notas de implementación
- La causa del fallo para el mensaje (TR-guardado-011) y `partida_id` (TR-guardado-009) son de la épica de Presentación del guardado.

## Fuera de alcance
- Lista de partidas, rotación y nombres visibles: Presentación.

## Archivos
Recontados al ejecutar: 5 de 6 fuera de tests, no hace falta partir la historia.
- `src/Content/Saves/ExistingFilePolicy.cs`
- `src/Content/Saves/AtomicFileWrite.cs`
- `src/Content/Saves/TemporaryFileName.cs` (interno: nombre y patrón exacto del temporal)
- `src/Content/Saves/SaveFileNameSanitiser.cs` (interno: saneado y recorte por bytes)
- `src/Content/Saves/SaveFiles.cs` (`NewFileName`, `IsSaveFile`, `DeleteOrphanTemporaries`)
- Tests: `tests/Simulation.Tests/Saves/AtomicFileWriteTests.cs`, `tests/Simulation.Tests/Saves/SaveFilesTests.cs`

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~Saves"` — todos los tests de `AtomicFileWriteTests` y `SaveFilesTests` fallan con `System.NotImplementedException : The method or operation is not implemented.` (firmas vacías de `AtomicFileWrite`, `SaveFiles`), la razón esperada.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation.Tests 2619 pasan, 0 fallan; Presentation.Tests 55 pasan, 0 fallan · `dotnet build` 0 advertencias · `dotnet format TheGrass.sln --verify-no-changes` sin cambios. Commits: test 7ea89d2 → feat 6b7bba2. Sin refactor. Soak: N/A (no cambia el comportamiento de `Simulation`).

## Dependencias
- Depende de: ADR-0025 (aprobado)
- Desbloquea: guardado mínimo en el juego (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — N/A, no cambia `Simulation`.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, nada visible.
- [x] /revisar-codigo aprobado. — APPROVED WITH SUGGESTIONS (ver abajo).

## Revisión de código
Fecha: 2026-12-06 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Content/Saves/*`, `tests/Simulation.Tests/Saves/*`
1. `NewFileName` delega en el llamador la comparación sin distinguir mayúsculas (el predicado `isTaken` recibe el nombre completo) — Consecuencia: si `Game` pasa una comparación ordinal, en Windows dos guardados `A` y `a` chocan al renombrar (falla el guardado nuevo, sin daño) — Propuesta: arreglar ahora en la historia de `Game` que construya el predicado (anotarlo en ella)
2. El patrón del temporal exige destino `.tgsave`; un `AtomicFileWrite` hacia otra extensión deja huérfanos que el barrido no limpia — Consecuencia: ninguna hoy (todos los guardados son `.tgsave`) — Propuesta: descartar
3. La falta real de espacio en disco no se reproduce en los tests (se simula con una excepción del coordinador) — Consecuencia: ninguna prevista, el comportamiento es el mismo camino de `Dispose` sin `Commit` — Propuesta: descartar
4. La durabilidad del renombrado ante un corte de luz sigue sin verificar (ADR-0025 D3) — Consecuencia: tras un corte, el destino podría seguir apuntando al archivo anterior; nunca a uno truncado — Propuesta: deuda (disparador: medir con la historia 015)

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 4 de 4 · **Desviaciones**: ninguna (5 archivos fuera de tests; versión del manifiesto sin actualizar: `[PREGUNTA: aplicada la recomendada]`, la regla de la capa no cambia) · **Evidencias**: Simulation.Tests 2619 y Presentation.Tests 55 en verde, build 0 advertencias, format limpio; soak N/A
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (lean, misma sesión) · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- Token del temporal = GUID de 32 dígitos hexadecimales en minúscula (`TemporaryFileName.cs`) · se queda, 2026-12-06 (aplicada la recomendada; el ADR solo dice `<token>`)
- Prefijo `_` también para nombres reservados seguidos de punto, y recorte a 200 bytes incluyendo contador y extensión (`SaveFileNameSanitiser.cs`, `SaveFiles.cs`) · se queda, 2026-12-06 (aplicada la recomendada, según el ADR)
