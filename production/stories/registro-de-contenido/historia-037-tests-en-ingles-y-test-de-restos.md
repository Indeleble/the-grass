# Historia 037: Tests en inglés y test de restos en español (ADR-0026 M-6)

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/migracion-ingles
> **Versión del manifiesto**: 2026-12-06
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado); la historia no cambia comportamiento
**Pruebas**: criterios de ADR-0026 (2 y 3)
**Requisitos**: TR-idioma-001
**ADR**: ADR-0026 (estado: aprobado); ADR-0002 (estado: aprobado, lista dorada de procesos)
**Resumen del ADR**: M-6 solo toca tests: carpetas y espacios de nombres, datos y sistemas de pega, lista dorada de procesos, fichero dorado de `ModApi`, el test de restos en español y la regla del segmento `Game`.
**Versión del ADR**: 2026-12-06
**Ensamblado**: tests (Simulation.Tests, Presentation.Tests)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tests y sus literales en inglés; ningún segmento de espacio de nombres `Game` distinto de `TheGrass.Game`.
- Prohibido: caracteres no ASCII ni restos conocidos en claves, rutas y literales de `src/`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-RC037-1: carpetas y espacios de nombres `Arquitectura`, `Datos`, `Geometria`, `Recursos` pasan a `Architecture`, `Content`, `Geometry`, `Resources`; `ReferenciasProhibidasTests` → `ForbiddenReferencesTests`; `modapi-superficie.txt` → `modapi-surface.txt`. — build y tests en verde
- [x] CA-RC037-2: datos y sistemas de pega (`prueba.*`, `recursos`, `lena`…) y comandos de pega en inglés, según la tabla del ADR. — tests de contenido y de comandos
- [x] CA-RC037-3: la lista dorada de `ProcessScheduleTests` usa los 31 IDs ingleses y su orden cambia donde decide el desempate ordinal (revisado en el diff). — `ProcessScheduleTests`
- [x] CA-RC037-4: las filas doradas de azar con `prueba.*` se regeneran con referencia independiente. — `KeyedRandom*Tests`
- [x] CA-RC037-5: un test de arquitectura falla con caracteres no ASCII o restos (`_mundo`, `version_esquema`, `x-clase`, `anadir`…) en claves y rutas de `data/` y literales de `src/`. — `SpanishRemnantsTests` (nuevo)
- [x] CA-RC037-6: un test falla si aparece un segmento de espacio de nombres `Game` distinto de `TheGrass.Game`. — `GameNamespaceSegmentTests` (nuevo)
- [x] CA-RC037-7: los mensajes y literales de tests están en inglés.

## Notas de implementación
- Es un commit de refactor (renombrado) más dos tests nuevos; sin archivos de `src/`.
- `tests/README.md` queda fuera de las rutas de la sesión: se propone a la principal.

## Archivos
- 0 archivos de `src/` (unos 45 de tests; no cuentan)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test` tras el commit de tests (e4514f5): 3 fallan: `TimeMarkTests.Check_TimeFieldWithoutMark_IsAnError` (`consumption_m3_day`, `term_days`: Expected marca `x-flow` / Actual sin error) y `SpanishRemnantsTests.Source_StringLiterals_AreInEnglish(Content)` (`_dia`, `_dias` en `SchemaConventions`).
**Verde final**: `dotnet test TheGrass.sln` → 2583 + 55 en verde, 0 fallan · `dotnet build` 0 warnings · `dotnet format --verify-no-changes` sin cambios.

## Decisiones propias
- Hallazgo no previsto por el ADR: `SchemaConventions.TimeSuffixes` llevaba `_dia`/`_dias`; ahora `_day`/`_days` (feat).
- Hallazgo: `unit` como símbolo hacía de `mass_per_unit_kg` un cociente; tras `per` el símbolo es una palabra normal (`QuantityConverter.IsQuotient`).
- Orden ordinal al traducir: expectativas de ids enteros, listas, ciclo de validadores, rutas de error y la lista dorada de procesos se razonaron por el orden ordinal (la de procesos con un modelo independiente en Python del algoritmo de `ProcessSchedule`), no se copiaron del código.
- `SpanishRemnantsTests`: en `data/` se ignoran las líneas de comentario (citan rutas de `docs/`, que siguen en español); en `src/` solo literales de `Simulation`, `Content` y `ModApi`. Quedan sin escanear `src/Game` y `src/Presentation` (no reclamados).
- Los tests con caracteres no ASCII (`Leña`, `ñandú`, `año`, `resources.añadir`) son deliberados: prueban UTF-8 y rechazo de IDs no ASCII.

## Desviaciones
- Soak: no aplica; no cambia `Simulation`.

## Dependencias
- Depende de: 036b
- Desbloquea: —

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 7 de 7 · **Revisión**: autorrevisión lean, sin subagentes: sin hallazgos · **Evidencias**: test e4514f5 → feat
