# Historia 025: Un patrón inglés mal formado no deja el juego sin textos

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r3-tiempo
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), validación al arrancar y trato de los errores de un mod
**Pruebas**: `pruebas.md`, CA-10 y el caso del arranque con mods
**Requisitos**: TR-idioma-004
**ADR**: ADR-0027 (aprobado), D9
**Resumen del ADR**: un error en el juego base bloquea el arranque con un diagnóstico; en un mod descarta solo esa entrada.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Presentation (`src/Presentation/Text/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cada fallo sale como diagnóstico con origen, archivo, línea y clave.
- Prohibido: que un mod haga fallar al juego base.
- Límite: sin impacto.

## El fallo
Encontrado al cerrar la historia 017 (2026-12-11). Un patrón inglés mal formado en un PO, también de un mod, hace que `EntryValidator.Validate` lance una excepción: el juego arranca sin ningún texto y sin diagnóstico.

Causa probable, que el test en rojo debe confirmar: `EntryValidator` lee la forma de cada entrada inglesa (`ReferenceOf`) antes de validar los patrones, y `ParameterCollector.TryParse` atrapa `MessageFormatterException` pero no `UnbalancedBracesException`, que `PatternValidator` trata aparte.

## Criterios de aceptación
- [ ] CA-T025-1: GIVEN una clave que solo trae un mod, con un patrón inglés de llaves sin cerrar WHEN se validan las entradas THEN no se lanza ninguna excepción, esa entrada se descarta con un diagnóstico `InvalidPattern` (origen, archivo, línea y clave) y las demás siguen aceptadas.
- [ ] CA-T025-2: GIVEN un mod que reescribe en inglés una clave del juego base con un patrón mal formado WHEN se validan THEN se descarta la entrada del mod y queda en vigor la del juego base.
- [ ] CA-T025-3: GIVEN un patrón inglés mal formado del juego base WHEN se validan THEN no se lanza ninguna excepción y hay un diagnóstico `InvalidPattern` que bloquea el arranque.
- [ ] CA-T025-4: GIVEN una traducción a otro idioma de una clave cuyo inglés está mal formado WHEN se validan THEN no se lanza ninguna excepción y la traducción no se culpa de parámetros desconocidos.
- [ ] CA-T025-5: GIVEN el juego sin mods WHEN se carga el catálogo THEN no cambia ningún texto aceptado ni ningún diagnóstico.

## Notas de implementación
- El validador de patrones es quien informa; el recolector de formas devuelve lo que pueda leer y no lanza (así lo dice ya su resumen).
- Si el inglés de referencia no se puede leer, no sirve de referencia: no hay que comparar los huecos de otros textos contra una forma vacía.
- Comprobar con el test si hay más formas de patrón que escapen como excepción (la librería puede lanzar otros tipos).

## Fuera de alcance
- Los diagnósticos del catálogo en ejecución que nadie registra (deuda de la historia 017).

## Archivos
- src/Presentation/Text/ParameterCollector.cs
- src/Presentation/Text/EntryValidator.cs (solo si CA-T025-4 lo exige)
- tests/Presentation.Tests/Text/MalformedEnglishPatternTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Text/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~MalformedEnglishPatternTests"` → los casos de CA-T025-1 a -4 con llaves sin cerrar fallan con `Jeffijoe.MessageFormat.Parsing.UnbalancedBracesException` desde `ParameterCollector.TryParse` ← `EntryValidator.ReferenceOf`.
**Verde final** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Presentation.Tests.Text"` → 598 correctas, 0 con error; `dotnet format --verify-no-changes` sin cambios. La batería completa se ejecuta al final de la sesión.

Criterios: CA-T025-1 a -4 con `MalformedEnglishPatternTests`; CA-T025-5 con la suite de textos existente, sin cambios en ella.

Decisión propia: el inglés «no sirve de referencia» cuando el validador de patrones le encuentra cualquier problema, no solo cuando no se puede leer (`{n, select, other}` se lee pero está mal formado).

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión de la sesión) · Archivos: EntryValidator.cs, ParameterCollector.cs
1. `ReferenceOf` valida otra vez los patrones ingleses que `CheckPattern` validará después. — Consecuencia: ninguna medible (solo al arrancar). — Propuesta: descartar.

## Dependencias
- Depende de: historias 005 y 017
- Desbloquea: apertura de la carga de mods

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No aplica.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
