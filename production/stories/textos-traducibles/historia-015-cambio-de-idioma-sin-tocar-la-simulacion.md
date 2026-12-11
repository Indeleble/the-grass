# Historia 015: Cambio de idioma sin tocar la simulación

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r1-varios
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), regla 2, «Estados y transiciones»; caso límite 13
**Pruebas**: `pruebas.md`, CA-02; CA-29 (mecanismo; el historial lo crea la épica de avisos)
**Requisitos**: TR-idioma-002, TR-avisos-007
**ADR**: ADR-0027 (aprobado), D3 (cambio sin reiniciar, T7), D6, D10; ADR-0022 (aprobado), D1 y D6 (avisos guardan tipo y parámetros)
**Resumen del ADR**: al cambiar de idioma `Presentation` cambia de catálogo y recompone sus modelos de vista; los textos no entran en el hash de datos ni en el de estado; el guardado no contiene textos traducidos: avisos e historial guardan tipo y parámetros y se recomponen.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Presentation (`src/Presentation/Text/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: los modelos de vista guardan tipo y parámetros y recomponen al cambiar el idioma; el idioma no entra en el hash ni en el guardado.
- Prohibido: guardar texto compuesto en un modelo que sobrevive a un cambio de idioma; que `Simulation` conozca el idioma.
- Límite: la recomposición no pierde foco ni desplazamiento (lo asegura `Game`, historias 018 y 020).

## Criterios de aceptación
- [x] CA-02: GIVEN una partida en curso con un aviso abierto y el hash de estado y el de datos calculados WHEN se cambia de idioma (`es` ↔ `en`) THEN el aviso se recompone al instante en el nuevo idioma sin reiniciar, y el hash de estado y el de datos son idénticos antes y después. — `Ca02_ChangingTheLanguage_RecomposesTheOpenNoticeAndKeepsBothHashes`
- [x] Notificación: GIVEN el catálogo WHEN `SelectLanguage` cambia el idioma THEN emite `LanguageChanged` una sola vez, tras cambiar el catálogo; elegir el mismo idioma no emite nada; un suscriptor que lanza una excepción no impide avisar a los demás ni deja el catálogo a medias. — `SelectLanguage_*` (5 tests)
- [x] CA-29 (mecanismo): GIVEN un modelo de vista de ejemplo que guarda varias entradas como (clave, `TextArguments`) WHEN cambia el idioma THEN todas se recomponen en el idioma nuevo y ninguna conserva texto del anterior; la prueba usa un modelo de ejemplo de prueba, el historial real lo crea la épica de avisos y debe citar esta historia. — `Ca29_ViewModelWithSeveralEntries_RecomposesAllOfThem`
- [x] Sin textos en el estado: GIVEN el guardado y el estado de la simulación THEN no contienen ninguna cadena traducida (test de arquitectura: `Simulation` y `ModApi` no referencian `Presentation` ni la librería ICU). — `NoTextInSimulationTests`
- [x] Contrato `RecomposableText`: `Recompose(ITextCatalogue)` devuelve el texto actual desde (clave, argumentos); `default` no existe (clave obligatoria; `ArgumentException` con una clave vacía). — `Recompose_…`, `RecomposableText_WithAnEmptyKey_Throws`

## Notas de implementación
- El cambio no lo dispara la simulación ni va por un comando; no hay comando de idioma (la especificación: «no hay comandos, y el idioma no entra en el hash ni en el guardado»).
- El hash se comprueba con las funciones públicas de hash del estado y de datos de las épicas `bucle-y-hash` y `registro-de-contenido` (no se reimplementan).

## Fuera de alcance
- El historial de avisos (épica de avisos; CA-29).
- Refrescar los controles del motor (historia 018).

## Archivos
- src/Presentation/Text/ITextCatalogue.cs (cambia)
- src/Presentation/Text/TextCatalogue.cs (cambia)
- src/Presentation/Text/RecomposableText.cs
- src/Presentation/Text/TextDiagnostic.cs (cambia)
- tests/Presentation.Tests/Text/LanguageChangeTests.cs
- tests/Presentation.Tests/Architecture/NoTextInSimulationTests.cs

## Desviaciones y decisiones
- [PREGUNTA: aplicada la recomendada] La excepción de un suscriptor no se relanza: queda como diagnóstico `SubscriberFailed` en `TextCatalogue.Diagnostics` y se sigue avisando a los demás.
- [PREGUNTA: aplicada la recomendada] `LanguageChanged` del catálogo no lleva argumentos: el suscriptor lee `Language`. `LanguageChooser.LanguageChanged` (historia 014) no se ha tocado.
- El hash de datos del test es el `ContentSet.Create` de una tabla mínima, y el de estado el de un `SimulationWorld` sin sistemas de juego (solo reloj y cola): lo que se comprueba es que cambiar de idioma no llega a ninguno.

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: cambio con un aviso en el historial, cambio dos veces seguidas al mismo idioma, suscriptor que se da de baja dentro de la notificación.

## Evidencias
**Tipo**: Integración · **Exigido**:
- Integración: test xUnit que ejecuta el recorrido (estado → hash → cambio de idioma → hash) y lo hace verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~LanguageChangeTests|FullyQualifiedName~NoTextInSimulationTests"`
```
System.NotImplementedException (LanguageChanged y RecomposableText.Recompose, 9 tests)
RecomposableText_WithAnEmptyKey_Throws: no se lanza ArgumentException
Con error! - Con error: 10, Superado: 3, Total: 13
```
Los 3 de `NoTextInSimulationTests` pasan desde el principio: son una guarda de arquitectura sobre algo que ya se cumple (el nombre de la librería ICU lo comprueba el tercero), no un test de comportamiento nuevo.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: 5.978 tests; 5.976 en la primera pasada y los 2 restantes, de presupuesto de tiempo y ajenos a la historia (`PatternValidatorTests.ExamplePattern_…`, `KeyedRandomStatisticsTests.Run_WholeBattery_…`, con otras sesiones compilando a la vez), en verde al repetirlos solos. `dotnet build` sin avisos y `dotnet format --verify-no-changes` correcto.

**Refactor**: no hace falta. **Soak**: aplazado (no existe SimCli); la historia no cambia `Simulation`.

## Dependencias
- Depende de: `historia-006-catalogo-con-respaldo-por-clave.md`, `historia-007-cultura-explicita-y-composicion.md`, `historia-009-cantidades-con-unidad-y-fecha.md`, `historia-014-eleccion-de-idioma.md`
- Desbloquea: 018

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (no cambia la simulación: se comprueba el hash).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Autorrevisión (la misma sesión que implementó; sin agente de motor: no toca Godot).
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `ITextCatalogue.cs`, `TextCatalogue.cs`, `RecomposableText.cs`, `TextDiagnostic.cs` y sus tests
Comprobaciones: build, format y tests en verde (ver Evidencias). Arquitectura: sin cambios en `Simulation` ni `ModApi`; `Presentation` sin Godot ni `Content`. ADR-0027 (D3, D6, D10): cumple. TDD: el commit del test es anterior al de la implementación.
1. Hay dos eventos de cambio de idioma: el del catálogo (solo si cambia) y el de `LanguageChooser` (en cada `Choose`, aunque sea el mismo idioma) — Consecuencia: quien se suscriba al del selector recompondrá de más y no se enterará de un `SelectLanguage` directo — Propuesta: deuda (disparador: historia 018, al refrescar los controles).
2. Si un suscriptor cambia de idioma dentro de la notificación, los siguientes se avisan dos veces y ven el idioma final — Consecuencia: ninguna (recomponer es idempotente) — Propuesta: descartar.
3. El diagnóstico `SubscriberFailed` guarda la excepción en `Detail` y nadie lo lee todavía — Consecuencia: una vista que falle al recomponer solo se ve en el texto que queda en el idioma anterior — Propuesta: deuda (disparador: primera historia de `Game` que lea `Diagnostics`: debe escribirlos en el registro).
4. `TextCatalogue.cs` queda en unas 240 líneas, dentro del umbral — Consecuencia: ninguna — Propuesta: descartar.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 5 de 5 · **Desviaciones**: soak N/A (no cambia `Simulation` ni `data/`) · **Evidencias**: `LanguageChangeTests`, `NoTextInSimulationTests`; test `a8c8ba55` antes que feat `fb217b6f`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-387, TD-388

## Decisiones fuera del diseño
- Las de «Desviaciones y decisiones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
