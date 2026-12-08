# Historia 029: Textos de las causas de muerte

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: En curso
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
- `[PREGUNTA: aplicada la recomendada: la clave es reasons.lifecycle.<causa> (ADR-0027 D2, «avisos y motivos»), en un archivo nuevo lifecycle.po en cada idioma]`
- Decidido (2026-12-08, usuario): esta historia se DESACOPLA de la 023. Los textos de las causas son claves en `data/locale/<lang>/lifecycle.po` y no necesitan la publicación del colono; la forma de la clave es `reasons.lifecycle.<causa>` (decidida en la propagación). Cuando la 023 o las historias 022 y 023 publiquen la causa como clave y parámetros, usarán estas claves; si fijaran otra forma, se ajusta entonces con una nota. La cadena anterior (013, 014 → 015 → 016 → 017 → 023) tenía seis historias de por medio.

## Fuera de alcance
- El aviso `settler_died` (022) y la ficha del difunto (Presentación). Causas de mods (011): el texto lo trae el mod.

## Archivos
- data/locale/en/lifecycle.po
- data/locale/es/lifecycle.po
- tests/Presentation.Tests/Text/LocaleCoverageTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit que compruebe las claves en `en` y `es`, escrito antes que los datos y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests/Presentation.Tests.csproj --filter "FullyQualifiedName~Ca67"` — 5 fallan, 0 pasan:
- `Ca67_EveryCauseOfDeathOfTheGame_HasAText`: `'reasons.lifecycle.natural_causes' is missing in 'en'` (y así las 4 causas en `en` y `es`).
- `Ca67_ACauseOfDeath_HasItsTextInEnglishAndSpanish` (4 casos): `Assert.Single() Failure: The collection did not contain any matching items`.

**Verde final** (lo rellena /dev-story): **NO HAY VERDE (INCOMPLETE).** `dotnet test TheGrass.sln`: Simulation 3854/3854; Presentation 602/603. `dotnet format --verify-no-changes` OK. Falla `LocaleStyleTests.Style_TheBaseTextsKeepTheirForm`: `'reasons.lifecycle.<causa>' is a sentence without a final full stop` (las 4 causas en `en` y `es`).

## Bloqueo
La comprobación de estilo (textos 012, decisión 4 del 2026-12-07) exige punto final en todo `reasons.*`; esta historia fija «Thirst», «Sed», etc. sin punto y la clave `reasons.lifecycle.<causa>`. La especificación de idioma y textos (línea 49) solo pide punto «en frases completas de avisos y motivos», y estos textos no son frases. El arreglo toca `tests/Presentation.Tests/Text/LocaleStyleTests.cs`, que esta sesión no tiene reclamado.

[PREGUNTA: sin aplicar] ¿Cómo se resuelve?
- (a) **Recomendada:** en `LocaleStyle.IsSentence`, no tratar `reasons.lifecycle.*` como frase, y añadir ese caso a `Style_ARightFormOrOneThatFormCannotDecide_IsAccepted`. Los textos no cambian. Límite: una frase completa futura bajo ese prefijo no se comprobaría.
- (b) Poner punto a los 8 textos: cambia los valores decididos y el criterio 1.
- (c) Otra forma de clave: revierte la decidida (022 y 023 la citan).

## Revisión de código
Fecha: 2026-12-08 · Veredicto: CHANGES REQUIRED · Archivos: `data/locale/{en,es}/lifecycle.po`, `LocaleCoverageTests.cs`
1. Obligatorio: la suite está en rojo por `Style_TheBaseTextsKeepTheirForm` (ver «Bloqueo») — Consecuencia: integrar la rama dejaría `main` en rojo — Propuesta: arreglar antes de integrar, opción (a).

Sin más sugerencias. La duplicación de la lista de idiomas vista al revisar ya se corrigió (commit `refactor`).

## Dependencias
- Depende de: 028 (la dependencia de la 023 se retiró el 2026-12-08, decisión del usuario)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
