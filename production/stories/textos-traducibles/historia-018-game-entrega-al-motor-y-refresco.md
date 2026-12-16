# Historia 018: `Game`: entrega al motor y refresco de controles

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación (`Game`)
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r2-textos
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), regla 2 y «Estados y transiciones» (el cambio recompone al instante, conservando foco y desplazamiento); casos límite 1, 2 y 13
**Pruebas**: `pruebas.md`, CA-02 (parte del motor), CA-05 y CA-06 (lo que se ve en el control)
**Requisitos**: TR-idioma-002, TR-idioma-005
**ADR**: ADR-0027 (aprobado), D6; notas del 2026-12-06 (primera: `RemoveTranslation` antes de `AddTranslation`; Godot pinta la propia clave si no existe; `pt_BR` en Godot, `pt-BR` en .NET. Segunda: `PropagateNotification(NotificationTranslationChanged)` tras recomponer; `SetLocale` al mismo idioma no notifica)
**Resumen del ADR**: el texto estático lo compone `Presentation` una vez por idioma y `Game` lo vuelca en un `Translation` por idioma creado en código (`AddMessage`), para que los controles se traduzcan solos; el texto con parámetros lo pinta `Game` con la traducción automática desactivada para ese control. Entre dos `Translation` del mismo idioma gana el primero añadido.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Game (`src/Game/Text/`)
**APIs de Godot**: `Translation`, `TranslationServer.AddTranslation`, `RemoveTranslation`, `SetLocale`, `GetTree().Root.PropagateNotification((int)Node.NotificationTranslationChanged)`, `Control.AutoTranslateMode`
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un `Translation` por idioma; `RemoveTranslation` antes de `AddTranslation` al recomponer; `PropagateNotification` después; el código de idioma de Godot (`pt_BR`) no es el de .NET (`pt-BR`).
- Prohibido: componer frases en `Game`; poner `⟦clave⟧` en el volcado estático (no hay entradas para claves ausentes en todos los idiomas, historia 006); literales de texto.
- Límite: la propagación se mide con una interfaz grande (ADR: «siguen sin medir»).

## Criterios de aceptación
- [x] Volcado: GIVEN `StaticTexts("es")` y `StaticTexts("en")` WHEN `Game` entrega los textos THEN existe exactamente un `Translation` por idioma con todos sus mensajes y un `Label`/`Button` con clave se ve con su texto en cada idioma, idéntico a su referencia literal.
- [x] Refresco: GIVEN un `Label` pintado con el idioma `es` activo WHEN se recompone el idioma (nuevos mods o recarga) THEN se hace `RemoveTranslation` del viejo, `AddTranslation` del nuevo y `PropagateNotification(NotificationTranslationChanged)`, y el control pinta el texto nuevo (sin esa llamada pintaría el viejo); al cambiar a otro idioma se usa `SetLocale` y también se notifica a los controles.
- [x] CA-05 (control): GIVEN una clave presente en `en` y ausente en `es` WHEN el control está en `es` THEN pinta el texto de `en`, sin marca; la entrada ya viene con el respaldo resuelto en `StaticTexts`.
- [x] CA-06 (control): GIVEN una clave ausente en todos los idiomas WHEN el control la pide THEN el motor pinta la propia clave sin error (el volcado estático no inventa entrada); las claves de escenas distribuidas existen siempre en `en` por la historia 013, y un control creado en código pide `Text(key)`, que devuelve `⟦clave⟧`.
- [x] Texto con parámetros: GIVEN un control con texto compuesto por `Format` WHEN se pinta THEN `AutoTranslateMode` está desactivado para ese control y el cambio de idioma lo recompone el modelo de vista (historia 015), no el motor.
- [x] Códigos: GIVEN `pt-BR` WHEN se llama al motor THEN usa `pt_BR` (convención de Godot); al volver a .NET se usa la forma BCP 47 (test de la función de conversión, sin motor).
- [ ] Medida: se registra el coste de `PropagateNotification` con una interfaz de tamaño realista (el mayor árbol de controles disponible) en el editor y en el exportado, y si pasa de un presupuesto razonable de cambio de idioma queda anotado como deuda con historia (el presupuesto exacto no lo fija ninguna especificación: `[PREGUNTA]` para la principal; se anota la medida y no se bloquea).

## Notas de implementación
- La recomposición no pierde foco ni desplazamiento: se comprueba con una pantalla con un `LineEdit` enfocado y un `ScrollContainer` desplazado (verificación en ejecución con el MCP de Godot).
- La función de conversión de códigos es lógica pura y se prueba con xUnit; lo demás se verifica por ejecución headless/runtime (como el spike, `docs/30-investigacion/spike-traduccion-motor.md`).

## Fuera de alcance
- Elegir el idioma (014) y el selector (021).

## Archivos
- src/Game/Text/EngineTranslationSink.cs
- src/Game/Text/EngineLocaleCode.cs
- src/Game/Text/LanguageSwitcher.cs
- src/Game/Text/GameTexts.cs (entrega al arrancar)
- src/Game/Text/TextBootstrap.cs (`TextStartup.Languages`)
- tests/Presentation.Tests/Text/EngineLocaleCodeTests.cs
- tests/Presentation.Tests/Text/TextBootstrapTests.cs, tests/Presentation.Tests/Presentation.Tests.csproj

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: idioma activo recompuesto con otro `AddTranslation` encima (no cambia lo que se ve), `SetLocale` al mismo idioma, clave con `\n`.

## Evidencias
**Tipo**: Integración · **Exigido**:
- Integración: ejecución con el MCP de Godot (run_script) en el editor y, para la medida, en el exportado; registro de salida adjunto.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests` → 10 casos de `EngineLocaleCodeTests` y `TheInstalledLanguages_AreListedByTheCodeTheCatalogueKnows` con `System.NotImplementedException`.
**Verde final** (lo rellena /dev-story): 667 de 667; build sin warnings; format sin cambios.
**Ejecución en el motor** (editor, headless, sonda C# temporal en `src/Game/Text/`, borrada después; en lugar de `run_script` del MCP):
```
probe en: label=Water chars=5 button=Water missing=ui.not.anywhere composedChars=16 focus=True scroll=300
probe es: label=Agua chars=4 button=Agua missing=ui.not.anywhere composedChars=16 focus=True scroll=300
probe es+mod: label=Agua limpia chars=11 button=Agua limpia missing=ui.not.anywhere composedChars=16 focus=True scroll=300
probe newline: 2 lines; locales: en,es
probe switch to en with 2000 extra labels: 92,9 ms
probe switch to es with 2000 extra labels: 103,7 ms
probe switch to en with 2000 extra labels: 96,3 ms
```
`chars` es el número de caracteres que el control pinta de verdad.

## Desviaciones y decisiones
- La medida es solo del editor: no hay `export_presets.cfg` para exportar. El criterio de medida queda sin marcar.
- No hay pantallas todavía: la interfaz «de tamaño realista» son 2000 `Label` generadas.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Game/Text/{EngineTranslationSink,LanguageSwitcher,EngineLocaleCode}.cs`
1. Al cambiar de idioma los controles se notifican dos veces (`SetLocale` y `PropagateNotification`) — Consecuencia: unos 80-100 ms con 2000 etiquetas, quizá el doble de lo necesario — Propuesta: deuda (disparador: primera medida de un cambio de idioma con pantallas reales).
2. Un idioma que desaparece al recomponer conserva su `Translation` en el motor — Consecuencia: ninguna visible mientras el selector no lo ofrezca — Propuesta: deuda (disparador: recarga de mods en caliente).

## Dependencias
- Depende de: `historia-006-catalogo-con-respaldo-por-clave.md`, `historia-007-cultura-explicita-y-composicion.md`, `historia-013-sin-literales.md`, `historia-015-cambio-de-idioma-sin-tocar-la-simulacion.md`, `historia-017-game-arranque-de-textos.md`
- Desbloquea: 019, 020, 021

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Intento de cierre (2026-12-11): NOT ASSESSED
- La medida del coste de `PropagateNotification` está solo en el editor (unos 92 a 104 ms con 2000 etiquetas); falta el exportado (no hay `export_presets.cfg`). Lo resuelve medirlo, o que el usuario acepte cerrar con la medida del editor.
- Lo demás está en regla: criterios cubiertos por `EngineLocaleCodeTests`, `TextBootstrapTests` y la ejecución anotada en el motor; test `8d24cab0` antes que feat `ad327a83`; build sin warnings y formato limpio; autorrevisión APPROVED WITH SUGGESTIONS (deuda TD-412; la sugerencia 2 se descarta).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
