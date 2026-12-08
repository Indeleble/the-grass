# Historia 029: Textos de las causas de muerte

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/dev-ciclo-029
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), «Requisitos de interfaz» (causa de muerte)
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-67 (la parte de los textos de la causa)
**Origen**: `production/informes/cambios-de-diseno/propuesta-2026-12-08-muerte-solo-causas-explicitas.md` (N3)
**Requisitos**: TR-idioma-002
**ADR**: ADR-0027 — Traducción (estado: aprobado), D2, D3, D9
**Resumen del ADR**: todo texto visible se pide por clave; los PO viven en `data/locale/<lang>/`, `en` es el original y debe estar completo; los motivos usan `reasons.<system>.<reason>`.
**Versión del ADR**: 2026-12-08
**Ensamblado**: ninguno (datos)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: una clave por causa, en `en` y en `es`; PO sin `msgctxt` ni `msgid_plural`.
- Prohibido: el texto en el código o en los datos de simulación; «con carencia» o cualquier añadido a «Causas naturales»; previsiones.
- Límite: sin impacto de rendimiento.

## Criterios de aceptación
- [x] GIVEN las cuatro causas del juego base WHEN se buscan sus textos THEN existen en `en` y `es` con estos valores: `natural_causes` «Natural causes» / «Causas naturales»; `water_deprivation` «Thirst» / «Sed»; `food_deprivation` «Hunger» / «Hambre»; `heat_deprivation` «Cold» / «Frío». — `Ca67_ACauseOfDeath_HasItsTextInEnglishAndSpanish`, `Ca67_EveryCauseOfDeathOfTheGame_HasAText`
- [x] GIVEN los PO WHEN corre la validación de idiomas THEN no hay claves que falten, repetidas ni mal formadas. — `TheBaseLocale_IsReadWithoutFormErrorsAndOffersEnglishAndSpanish`, `Ca24_SpanishHasEveryEnglishKeyAndEveryGender`

## Notas de implementación
- Decidido (2026-12-08): la clave es `reasons.lifecycle.<causa>` (ADR-0027 D2, «avisos y motivos»), en `data/locale/{en,es}/lifecycle.po`.
- Decidido (2026-12-08, usuario): esta historia se DESACOPLA de la 023. Los textos de las causas son claves en `data/locale/<lang>/lifecycle.po` y no necesitan la publicación del colono; la forma de la clave es `reasons.lifecycle.<causa>` (decidida en la propagación). Cuando la 023 o las historias 022 y 023 publiquen la causa como clave y parámetros, usarán estas claves; si fijaran otra forma, se ajusta entonces con una nota. La cadena anterior (013, 014 → 015 → 016 → 017 → 023) tenía seis historias de por medio.

## Fuera de alcance
- El aviso `settler_died` (022) y la ficha del difunto (Presentación). Causas de mods (011): el texto lo trae el mod.

## Archivos
- data/locale/en/lifecycle.po
- data/locale/es/lifecycle.po
- tests/Presentation.Tests/Text/LocaleCoverageTests.cs
- tests/Presentation.Tests/Text/LocaleStyleTests.cs
- production/stories/textos-traducibles/historia-012-cobertura-y-estilo-de-textos.md (excepción en la decisión 4)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit que compruebe las claves en `en` y `es`, escrito antes que los datos y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests/Presentation.Tests.csproj --filter "FullyQualifiedName~Ca67"` — 5 fallan, 0 pasan:
- `Ca67_EveryCauseOfDeathOfTheGame_HasAText`: `'reasons.lifecycle.natural_causes' is missing in 'en'` (y así las 4 causas en `en` y `es`).
- `Ca67_ACauseOfDeath_HasItsTextInEnglishAndSpanish` (4 casos): `Assert.Single() Failure: The collection did not contain any matching items`.

**Fallo inicial de la excepción de estilo** (commit `54f9fd99`): `dotnet test tests/Presentation.Tests/Presentation.Tests.csproj --filter "FullyQualifiedName~LocaleStyleTests.Style_"` — 2 fallan, 18 pasan:
- `Style_ARightFormOrOneThatFormCannotDecide_IsAccepted("reasons.lifecycle.water_deprivation", "Thirst")`: `is a sentence without a final full stop`.
- `Style_TheBaseTextsKeepTheirForm`: lo mismo para las 4 causas en `en` y `es`.

**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`, tres pasadas — Simulation 3854/3854 y Presentation 605/605 en las tres. `dotnet build` sin warnings y `dotnet format --verify-no-changes` OK. Soak: no aplica.

## Desbloqueo
Decidido (2026-12-08, usuario): opción (a). Los textos no cambian; `LocaleStyle.IsSentence` no trata `reasons.lifecycle.*` como frase (la especificación `idioma-y-textos` solo pide punto final en frases completas).

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `data/locale/{en,es}/lifecycle.po`, `LocaleCoverageTests.cs`, `LocaleStyleTests.cs`
1. La excepción cubre todo el prefijo `reasons.lifecycle.*`: una frase completa futura bajo él no se comprueba — Consecuencia: el jugador podría ver un motivo de ciclo de vida sin punto final sin que falle ningún test — Propuesta: deuda (disparador: primera clave `reasons.lifecycle.*` que no sea el nombre de una causa de muerte).

El CHANGES REQUIRED anterior (suite en rojo) queda resuelto. Sin cambios obligatorios.

## Dependencias
- Depende de: 028 (la dependencia de la 023 se retiró el 2026-12-08, decisión del usuario)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — No aplica: no toca la simulación.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — No aplica: ninguna pantalla muestra aún estos textos.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-08 (decisión del usuario, «Cerrar e integrar») · **Criterios**: 2 de 2 (aplazados: ninguno) · **Desviaciones**: la 029 se desacopló de la 023 por decisión del usuario; excepción de estilo para `reasons.lifecycle.*` (decisión 4 de textos-traducibles 012) · **Evidencias**: build sin warnings, format OK, `dotnet test TheGrass.sln` en tres pasadas (Simulation 3854/3854, Presentation 605/605); soak no aplica
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, autorrevisión de la misma sesión de desarrollo, sin contexto limpio · **Captura revisada por**: N/A
**Deuda**: la sugerencia 1 de la revisión (impacto bajo) la registra la sesión principal en `production/informes/deuda-tecnica.md`.

## Decisiones fuera del diseño
- Los textos de las causas viven en `data/locale/{en,es}/lifecycle.po` con la clave `reasons.lifecycle.<causa>` (`natural_causes` «Natural causes»/«Causas naturales», `water_deprivation` «Thirst»/«Sed», `food_deprivation` «Hunger»/«Hambre», `heat_deprivation` «Cold»/«Frío») · se queda, 2026-12-08
- `LocaleStyle.IsSentence` no trata `reasons.lifecycle.*` como frase y los textos no cambian (`tests/Presentation.Tests/Text/LocaleStyleTests.cs`; consta en la decisión 4 de textos-traducibles 012) · se queda, 2026-12-08
