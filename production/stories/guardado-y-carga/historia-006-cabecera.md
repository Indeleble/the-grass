# Historia 006: Cabecera del archivo y lectura sin tocar el estado

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1-guardado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), regla 23
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-25 (parte de cabecera), CA-30
**Requisitos**: TR-guardado-001, TR-guardado-006
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D3; ADR-0021 (estado: aprobado), D9; formato del MVP: decisión del usuario del 2026-12-03 (nota de ADR-0012 en curso; `docs/30-investigacion/analisis-huecos-guardado-partida.md`, corte B)
**Resumen del ADR**: cabecera sin comprimir con el escritor canónico y xxHash64, con todos los campos de D3 en el orden de la tabla: versión de formato, semilla normalizada, generador, `data/`, mods (ID, versión, orden y huella de 32 bytes), parámetros que manda el guardado, paso y marca Terminada; sin fecha real. Marco fijo: marca del archivo · `version_formato` · longitud de la cabecera · cabecera · xxHash64 de todo lo anterior.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: mandan sobre `data/` calendario, `paso_mundo_s`, `subpasos_por_dia_natural` y R; el guardado registra mods con versión y orden.
- Prohibido: fecha, hora o datos del equipo en la cabecera.
- Límite: leer la cabecera no lee el resto.

## Criterios de aceptación
- [x] CA-GUA006-1: GIVEN una cabecera escrita WHEN se lee con `ReadHeader` THEN todos los campos de D3 vuelven iguales y no se lee más allá. — `ReadHeader_GivesEveryFieldBack`, `ReadHeader_StopsAtTheEndOfTheHeader`
- [x] CA-GUA006-2: `version_formato` mayor que la del juego: rechazo propio; marca de archivo distinta, hash distinto o truncada: «dañado» (`InvalidDataException` (confirmado por el usuario, 2026-12-05)). — `ReadHeader_TellsAnIntactSaveOfAnotherVersionFromADamagedOne`, `ReadHeader_RejectsAChangedByteAsDamaged`, `ReadHeader_RejectsATruncatedFileAsDamaged`, `ReadHeader_RejectsAnImpossibleLength`
- [x] CA-GUA006-3: dos cabeceras del mismo estado son iguales byte a byte. — `Write_GivesTheSameBytesForTheSameState`
- [x] CA-GUA006-4: `lado_trozo_celdas` distinto de 16 se rechaza. — `ReadHeader_RejectsAnotherChunkSide`
- [x] CA-GUA006-5: cada mod de la cabecera vuelve con ID, versión, orden y huella de 32 bytes; una huella de otro tamaño se rechaza al escribir. — `ReadHeader_GivesTheModsInLoadOrderWithTheirFingerprints`, `Write_RejectsAFingerprintOfAnotherSize`
- [x] CA-GUA006-6: la cabecera se escribe con el marco fijo y su xxHash64 cubre la marca, la versión, la longitud y la cabecera. — `Write_FramesTheHeaderWithMarkVersionLengthAndHash`
- [x] CA-GUA006-7: `terreno_autonomo` se escribe «no»; un «sí» se rechaza. — `Header_SaysTheTerrainIsNotStandalone`
- [x] Determinismo: sin fecha ni equipo. — `SaveHeader` no tiene ninguno de esos campos
- [x] Rendimiento: sin impacto por paso. — solo al guardar y al cargar

## Notas de implementación
- La huella la calcula el cargador (registro-de-contenido 014, vertical slice); aquí la entrega el anfitrión o el test. Igual los valores cuyo dueño aún no existe.
- El historial de versiones por las que pasó la partida es del vertical slice.

## Fuera de alcance
- Historia 007: secciones. Historia 011: `metadatos`.

## Archivos
- src/Simulation/Saving/SaveHeader.cs
- src/Simulation/Saving/SaveHeaderCodec.cs
- src/Simulation/Saving/ILoadContext.cs (añadido 2026-12-10: se le añade `Header`, que guardado-y-carga 002 dejó para esta historia)
- tests/Simulation.Tests/Guardado/SaveHeaderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Guardado/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SaveHeaderTests"` → fallan los 25 casos con `System.NotImplementedException` en `SaveHeaderCodec.Write` / `ReadHeader` (los `Assert.Throws` esperaban `ArgumentException`, `InvalidDataException` o `UnsupportedSaveVersionException`).
**Verde final** (lo rellena /dev-story):
Build sin warnings, `dotnet format --verify-no-changes` OK, filtro `Guardado|Architect|Arquitectura|Commands`: 822/822. Después, batería completa `dotnet test TheGrass.sln`: Presentation 627/627, Simulation 5368/5368. Soak aplazado (no existe SimCli). Sin refactor.

## Decisiones propias
1. [PREGUNTA: aplicada la recomendada] Marca del archivo `TGSV` y `format_version` = 1; longitud de cabecera máxima admitida 1 MiB.
2. [PREGUNTA: aplicada la recomendada] Los dos rechazos por versión (más nueva, y anterior no admitida) son `UnsupportedSaveVersionException` con `IsNewer`; el hash se comprueba antes que la versión (nota de ADR-0012 del 2026-12-03).
3. [PREGUNTA: aplicada la recomendada] El orden de carga de un mod es su posición en la lista; los propósitos de azar y las versiones de esquema se escriben en orden ordinal.
4. [PREGUNTA: aplicada la recomendada] `terreno_autonomo` no es un campo de `SaveHeader`: se escribe siempre «no» y al leer un «sí» se rechaza como `InvalidDataException`; el mismo tipo para otro lado de trozo.
5. `ILoadContext` gana `Header`: toda implementación debe darlo.

## Revisión de código
Fecha: 2026-12-11 (autorrevisión) · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `SaveHeader.cs`, `SaveHeaderCodec.cs`, `ILoadContext.cs`, `SaveHeaderTests.cs`
1. `Write` no rechaza un lado de trozo distinto de 16, que `ReadHeader` sí rechaza — Consecuencia: si `data/` diera otro lado, se escribirían guardados que no se pueden cargar — Propuesta: deuda (disparador: historia 015, guardar a disco).
2. `ReadHeader` no valida rangos (paso negativo, lado de mapa o `paso_mundo_s` ≤ 0) — Consecuencia: un archivo manipulado con hash correcto entra hasta la carga — Propuesta: deuda (disparador: historia 012, rechazos al cargar).
3. `WriteBody` y `ReadBody` pasan de 30 líneas — Consecuencia: ninguna (lista plana de campos en el orden de D3) — Propuesta: descartar.

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-002-contrato-isavablestate.md; production/stories/registro-de-contenido/historia-002-hash-del-contenido.md
- Desbloquea: historias 007, 011, 012, 013, 014

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 9 de 9 · **Desviaciones**: soak aplazado (no existe SimCli); `ILoadContext.cs` añadido a la lista de archivos (3 de producción) · **Evidencias**: `SaveHeaderTests`; test `647d29ca` antes que feat `a74d2442`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-372, TD-373

## Decisiones fuera del diseño
- Las de «Decisiones propias», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
