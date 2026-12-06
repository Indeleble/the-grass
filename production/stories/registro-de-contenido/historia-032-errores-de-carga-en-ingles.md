# Historia 032: Errores de carga en inglés (ADR-0026 M-1)

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/migracion-ingles
> **Versión del manifiesto**: 2026-12-06
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), parámetros que valida `WorldTimeBinding`
**Pruebas**: criterios de ADR-0026 («Criterios de validación», 4) y ADR-0007
**Requisitos**: TR-idioma-001, TR-datos-004
**ADR**: ADR-0026 — Identificadores técnicos en inglés (estado: aprobado); ADR-0007 (estado: aprobado)
**Resumen del ADR**: R8: los errores técnicos de carga de datos se escriben solo en inglés y con comillas simples `'…'`; ortografía británica (R11).
**Versión del ADR**: 2026-12-06
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: errores técnicos en inglés, sin pasar por el sistema de traducción.
- Prohibido: comillas tipográficas «…» en los mensajes.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-RC032-1: todos los textos de `ErrorMessages` están en inglés, con comillas simples y sin caracteres no ASCII. — las aserciones de texto de `Datos/` (sin test por reflexión: la ausencia de no ASCII la comprueba el test de M-6)
- [x] CA-RC032-2: las tres reglas de `WorldTimeBinding.StepRules` y el error de sintaxis de `JsoncReader` dan su texto en inglés. — `WorldTimeDataTests`, `JsoncReaderTests`
- [x] CA-RC032-3: el mensaje de `QuantityConverter` sobre la marca de flujo usa comillas simples. — sin aserción propia: ese texto no tenía test; lo cubre el test de no ASCII de M-6 (historia 037)
- [x] CA-RC032-4: los mensajes siguen nombrando archivo, línea y clave. — `ContentLoaderMessagesTests`
- [x] CA-RC032-5: las claves y marcas que citan los mensajes siguen siendo las vigentes (cambian en M-2 y M-3, no aquí).

## Notas de implementación
- Solo cambian textos; ningún comportamiento ni nombre de clave. La lista de equivalencias de los textos queda en la historia al cerrarla.
- Los textos dependientes de claves (`version_esquema`, `x-clase`…) se siguen formando con las constantes del código.

## Archivos
- src/Content/ErrorMessages.cs
- src/Content/WorldTimeBinding.cs
- src/Content/JsoncReader.cs
- src/Content/QuantityConverter.cs
- tests/Simulation.Tests/Datos/ y tests/Simulation.Tests/Time/WorldTimeDataTests.cs (aserciones de texto)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test` tras el commit de tests (466cdcb): fallan los tests de texto de `Datos/` y `WorldTimeDataTests.Load_RejectedStepAndStartTime_ExplainThemselvesInEnglish`; p. ej. `Check_NumericFieldWithoutClass_IsReported` Expected `'x-clase' ('natural' or 'mun…` / Actual `falta «x-clase» («natural» o…`.
**Verde final**: `dotnet test TheGrass.sln` → 2553 + 55 en verde, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` sin cambios.

## Decisiones propias
- Mensajes derivados de los antiguos (misma estructura, inglés con comillas simples); la flecha `→` pasa a `->` (ASCII).
- Los tests se regeneraron por sustitución de fragmentos; los fallos del primer verde eran erratas de los propios tests (restos como `y`, `en`, `lee`), corregidas en el commit feat.
- La regla de `hh:mm` de `WorldTimeBinding` queda sin test de texto: el patrón del esquema la hace inalcanzable por la carga (`must be a time 'hh:mm'`).

## Desviaciones
- CA-RC032-1 y CA-RC032-3 no tienen un test dedicado (ver sus líneas); hasta M-6 solo los cubre la comprobación manual de que `src/Content` no tiene «…» en literales.
- La regla de `hh:mm` no se alcanza desde `Load` (la cubre el esquema); su texto se cambió sin test propio.
- Soak: no aplica si no cambia el comportamiento de `Simulation` (solo textos de `Content`).

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-029-marca-obligatoria-de-tasa-o-duracion.md
- Desbloquea: 033

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 5 de 5 · **Revisión**: /revisar-codigo (autorrevisión lean, sin subagentes): solo textos, sin hallazgos · **Evidencias**: test 466cdcb → feat 08c370a · Soak: N/A (no cambia el comportamiento de `Simulation`)
