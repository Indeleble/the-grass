# Historia 147: El motivo de un borrado rechazado, en los dos idiomas

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Hecha (2026-12-27) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: partida de la 145 (con los textos salía en 6 archivos)
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), reglas 8 y 15 · **ADR**: ADR-0027 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Presentation · **APIs de Godot**: ninguna · **Cambia la simulación**: no.

## Criterios de aceptación
- [x] CA-H147-1: `RoadRejectionTexts` tiene una función aparte para las órdenes de borrado (los códigos de `EditRoadRejections` y `BuildRoadRejections` usan los mismos números): `no_such_target` da `tools.rejected.erase.no_such_target` y `not_editable` da `tools.rejected.erase.not_editable`. Ningún borrado rechaza con `not_buildable` (solo mover y partir): cae en `tools.rejected.other`.
- [x] CA-H147-2: sin motivo da `tools.rejected.withdrawn`; `ResultChanged`, `tools.rejected.result_changed`; un código desconocido (de un mod), `tools.rejected.other`.
- [x] CA-H147-3: las dos claves nuevas existen, con texto, en inglés y en español. La función de construir no cambia.

## Archivos (3)
`src/Presentation/Tools/RoadRejectionTexts.cs`, `data/locale/en/tools.po`, `data/locale/es/tools.po`.
Tests: `tests/Presentation.Tests/Tools/RoadRejectionTextsTests.cs`.

## Fuera de alcance
Enseñarlo en el panel (145, 142); los motivos de Editar junto al cursor (140, 141).

## Dependencias
Ninguna. Comparte los `.po` con la 141 y la 142: se integra antes.

## Rendimiento
Sin impacto esperado.

## Evidencias
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadRejectionTexts" -m:1` con `OfErase` sin implementar y sin las claves: 8 fallan, 21 pasan.
- Los seis `AnErasing…`: `System.NotImplementedException : The method or operation is not implemented.`
- `EveryTextOfTheQueueAndTheRejection_IsInEachLanguage` con las dos claves nuevas: `'tools.rejected.erase.no_such_target' has no text in 'en'.` y la misma aserción para `…erase.not_editable`.

**Verde final** (2026-12-27):
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation.Tests 2641 pasan; Simulation.Tests 10593 pasan, 1 omitido; 0 fallan.
- Lentas en Release: `Simulation.Tests`, `~Content`: 381 pasan; `Presentation.Tests`, `~Tools`: 4 pasan. Solo cambian textos de `data/locale`: sin las de SimCli, Session ni hash.
- `dotnet format --verify-no-changes`: sin cambios.

**Fuera de la ficha:** `tests/Simulation.Tests/Architecture/ArchitectureTests.cs`, reclamado por la sesión.
- `Presentation_ReadsNoWorkingStateOfTheSimulation` falló con `OfErase`: `EditRoadRejections` se añade a la lista, como ya estaba `BuildRoadRejections` (códigos sin estado).
- TD-368 pagada (la deuda está en ese archivo): prueba de que ni el proyecto de Game ni `Directory.Build.props` declaran un `<Using>` de la Simulación. Fallo inicial: `AUsingOfTheSimulation_IsDetectedInAProject`, `Assert.Equal() Failure: Collections differ`, `Actual: []` (2 casos). La prueba de antes solo veía un `global using` de un fuente si nombraba algo por debajo de la raíz; tras la revisión previa (m1 y m2) ve también la raíz sola y el nombre parcial `Simulation.X`, y la del proyecto las listas con `;` y `global::`. Fallo inicial de ese arreglo: 4 casos, `Assert.Equal() Failure: Collections differ`, `Actual: []`; verde: `ArchitectureTests`, 54 de 54. El otro caso anotado (un nombre escrito con su `using` en vez de con alias) sigue fallando a propósito.


## Revisión de código
Fecha: 2026-12-27 · Veredicto: APPROVED (autorrevisión; falta la revisión independiente) · Archivos: `RoadRejectionTexts.cs`, los dos `tools.po`, `RoadRejectionTextsTests.cs`, `ArchitectureTests.cs`
Sin hallazgos abiertos.

[PREGUNTA: aplicada la recomendada] Textos de los dos motivos (en: «Turned down: something you wanted to delete is no longer there» / «… cannot be removed now»; es: «Rechazado: algo de lo que querías borrar ya no existe» / «… no se puede quitar ahora»). Valen para borrar un tramo, varios o un camino entero.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: se ve en la 142)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta el 2026-12-27 el cierre de las 20 y las tres decisiones aplicadas (borrado: solo se unen tramos en los puntos tocados; profundidad en ladera desde el terreno del punto de unión; la cuña exterior entre dos anchos queda sin rellenar). Capturas aceptadas: 141, 088e2, 100b y 142.
