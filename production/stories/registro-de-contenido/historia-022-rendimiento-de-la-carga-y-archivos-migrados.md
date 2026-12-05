# Historia 022: Rendimiento de la carga y errores de archivos migrados

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-contenido-cargador
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), datos inválidos bloquean crear partida
**Pruebas**: criterios de ADR-0007 («Criterios de validación», M9)
**Requisitos**: TR-datos-001, TR-datos-002
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: presupuesto de arranque de 2 s para el juego base y 500 ms por mod; migración en memoria.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: medir y anotar; errores con `archivo:línea [clave] motivo`.
- Prohibido: meter las medidas en la batería normal.
- Límite: 2 s para cargar y validar el juego base y 500 ms por mod (a confirmar).

## Criterios de aceptación
- [x] CA-RC022-1 (antes CA-RC011-4): GIVEN 1.000 entradas sintéticas WHEN se mide en la máquina de referencia THEN la carga queda por debajo de 2 s (medida anotada; fuera de la batería normal). — `ContentLoaderPerformanceTests.BaseGame_*`; cifras en Evidencias.
- [ ] CA-RC022-2 (antes CA-RC011-5): GIVEN ese juego base y la capa de un mod sintético con 1.000 cambios WHEN se mide THEN el mod añade menos de 500 ms a la carga (medida anotada; fuera de la batería normal). 1.000 cambios y medir lo que añade el mod sobre la carga sin él (confirmado por el usuario, 2026-12-05) — **APLAZADO por decisión del usuario (2026-12-05); no se da por cumplido**: con esquema plano cumple siempre; con ramas la primera carga (323 – 339 ms) y la mediana cumplen, y la peor ronda de 7 dio 537 – 564 ms en dos ejecuciones. La medida tiene ruido y su causa no se ha investigado. El límite sigue «a confirmar». Revisar con los primeros esquemas reales o el hardware objetivo, incluido el caso de varios mods. No se ha optimizado.
- [x] CA-RC022-3 (TD-073): el error de un archivo migrado indica que se migró desde la versión N. — `MigratedFileErrorTests`.

## Notas de implementación
- De la 024 (2026-12-05): cada rama de un esquema se evalúa por cada valor y su coste no está medido; incluir en la medida un esquema con ramas.
- El usuario permite (2026-12-05) que la historia pase de 6 archivos si hace falta.
- Cada capa recompone las aceptadas y revalida enteras las tablas que toca: el coste puede superar los 500 ms por mod (revisión de la 009). Si no se cumple, anotar la medida y consultar antes de optimizar.

## Fuera de alcance
- Optimizar la composición de capas sin consultar.

## Archivos
- src/Content/ContentLoader.cs
- src/Content/ErrorMessages.cs
- src/Content/JsoncDocument.cs
- src/Content/JsoncReader.cs
- src/Content/ParameterOwnership.cs
- src/Content/SchemaMigrations.cs
- tests/Simulation.Tests/Datos/ContentLoaderPerformanceTests.cs
- tests/Simulation.Tests/Datos/MigratedFileErrorTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~MigratedFileErrorTests"` → Con error 5, Superado 0.
```
Load_ErrorInAMigratedFile_SaysTheVersionItWasMigratedFrom("\"mucha\"")  String end does not match · Expected end: "; el archivo se migró desde «version_esquema» 1"
Load_ErrorInAMigratedFile_SaysTheVersionItWasMigratedFrom("0.0005")    String: "no es múltiplo de la unidad mínima" · Expected end: "; el archivo se migró desde «version_esquema» 1"
Load_ErrorInAMigratedFile_SaysTheVersionItWasMigratedFrom("999")       String: "demasiado pesado" · Expected end: "; el archivo se migró desde «version_esquema» 1"
Load_ErrorInAFileMigratedFromALaterVersion_SaysThatVersion             Expected end: "; el archivo se migró desde «version_esquema» 2"
Load_ErrorsInAMigratedAndACurrentFile_OnlyMarksTheMigratedOne          Assert.Contains() · Not found: "se migró desde"
```
CA-RC022-1 y 2 son medidas sobre código que ya existe (`ContentLoaderPerformanceTests`, `Explicit`): no tienen fallo inicial.

**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → 2305 + 55 pasan, 0 fallan · build sin warnings · `dotnet format --verify-no-changes` OK.
Segundo rojo, de la revisión: `Load_ErrorInAMigratedFileOfTwoTables_…` daba `ArgumentException: An item with the same key has already been added. Key: recursos/todo.jsonc` (commit `3d83316`, arreglado en `5bd81c1`).

**Arreglo de la revisión: «parámetro repetido» y archivo citado migrado** (test `6e2c8e0`, implementación `a183425`).
Fallo inicial: `Check_ParameterRepeatedFromAMigratedFile_SaysThatOneWasMigrated` → con error 1 (el archivo citado migrado desde la versión 1: el motivo no lo decía), superado 1 (el citado sin migrar).
Verde final al cierre: `dotnet test TheGrass.sln` → 2310 (Simulation) + 55 (Presentation) superados, 0 con error · build sin warnings · formato sin cambios.

**Medidas de carga** (2026-12-05, Release, JIT por niveles por defecto, un proceso por método, sin otras sesiones de la principal en marcha). Máquina: Intel Core i7-13700HX (16 núcleos, 24 hilos), 32 GB, Windows 11 Home 10.0.26300, .NET 8.0.34.
Contenido sintético: 500 recursos y 500 recetas (2 insumos con `x-ref` y masa). «Con ramas»: `oneOf` de 4 ramas por receta y `anyOf` de 2 en un campo de cada recurso. Mod: 1.000 cambios (500 altas y 500 parches, mitad por tabla), en dos archivos que se leen dentro de la medida. 7 rondas; «primera» es la primera carga del proceso.

| Medida | Primera | Mediana (6 siguientes) | Mín – máx (6 siguientes) | Límite |
|---|---|---|---|---|
| Juego base, plano | 257,9 ms | 139,9 ms | 119,0 – 162,7 ms | 2.000 ms |
| Juego base, con ramas | 274,1 ms | 212,8 ms | 170,2 – 220,2 ms | 2.000 ms |
| Mod, plano (lo que añade) | 178,9 ms | 272,1 ms | 145,1 – 358,6 ms | 500 ms |
| Mod, con ramas, ejecución 1 | 322,7 ms | 342,5 ms | 241,1 – **537,4** ms | 500 ms |
| Mod, con ramas, ejecución 2 | 339,4 ms | 293,7 ms | 189,4 – **564,4** ms | 500 ms |

Lo que añade el mod es una resta de dos cargas y la carga sin mod varía mucho de ronda a ronda (61 – 209 ms después de la primera), así que la cifra tiene ese ruido. La causa de las rondas lentas no se ha investigado. En la primera ronda del mod, el camino del juego base ya está compilado, porque antes se carga sin mod.
Para repetirlas: compilar en Release y ejecutar el exe de `Simulation.Tests` con `-explicit only -method TheGrass.Simulation.Tests.Datos.ContentLoaderPerformanceTests.<nombre> -showLiveOutput`.

## Desviaciones
- Se desarrolló sobre la 021 sin cerrar, en la misma rama: permiso del usuario (2026-12-05). La 021 se cerró antes que esta.
- Archivos distintos de los previstos (aceptado por el usuario): `JsoncDocument.cs` (la clase salió de `JsoncReader.cs`), `ContentLoader.cs`, `ParameterOwnership.cs` (arreglo de la revisión), y tests en `MigratedFileErrorTests.cs` en vez de `SchemaMigrationTests.cs` (necesitan E/S y aquel archivo ya pasa de 400 líneas). 8 archivos entre código y tests, con permiso del usuario.
- CA-RC022-2 aplazado: no se cumple en la ronda más lenta con ramas; anotado sin optimizar. `Mod_BranchedSchema` puede fallar al ejecutarlo a propósito.
- Sin `/story-readiness` previo registrado.
- Sin `/soak-test`: no cambia `Simulation`.

## Decisiones propias
- El motivo acaba en «; el archivo se migró desde «version_esquema» N», en todos los errores cuyo archivo se haya migrado: esquema, referencias, validadores cruzados y tipado (`ErrorMessages.InMigratedFile`, `ContentLoader.SayingWhichWereMigrated`).
- Se añade en el cargador: quien llame a `SchemaValidator` o `ValidationPipeline` por su cuenta no lo ve.
- N es la versión que traía el archivo, no la del último paso.
- Las medidas exigen el límite a la peor de las 7 rondas, no a la mediana (`ContentLoaderPerformanceTests`).
- Reparto del contenido sintético y de los 1.000 cambios descrito arriba.

## Dependencias
- Depende de: historias 011 y 021 de esta épica (production/stories/registro-de-contenido/)
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. N/A: `src/Simulation` no cambia.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. N/A.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 (COMPLETE WITH NOTES) · **Criterios**: 2 de 3 (aplazados: CA-RC022-2, por decisión del usuario) · **Desviaciones**: 8 archivos con permiso, distintos de los previstos (aceptado); sin `/story-readiness` (aceptado); sin soak (no aplica) · **Evidencias**: `MigratedFileErrorTests`, medidas de `ContentLoaderPerformanceTests` (tomadas antes de los dos arreglos de la revisión, no repetidas), 2310 + 55 tests en verde
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS en la sesión de desarrollo, sin cambios obligatorios; el arreglo posterior del parámetro repetido, repasado por la sesión de cierre con los mismos criterios, sin cambios obligatorios · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Medir con 1.000 cambios lo que añade el mod sobre la carga sin él (CA-RC022-2) · se queda, confirmada por el usuario, 2026-12-05
- CA-RC022-2 aplazado y límite de 500 ms por mod «a confirmar» · decisión del usuario, 2026-12-05. Decisión posterior (2026-12-05): el límite de 500 ms por mod se juzga con la primera carga; el criterio lo marcará la historia que ajuste el test
- (confirmado por el usuario, 2026-12-05) Las de «Decisiones propias» sin marca previa (texto y alcance de «el archivo se migró desde…», qué es N, reparto del contenido sintético) · se quedan; el límite exigido a la peor ronda se sustituye: se juzga con la primera carga
- (confirmado por el usuario, 2026-12-05) Si el archivo citado por «parámetro repetido» se migró, el motivo añade «, que se migró desde «version_esquema» N» (`ErrorMessages.RepeatedParameter`, `ParameterOwnership`) · se queda
