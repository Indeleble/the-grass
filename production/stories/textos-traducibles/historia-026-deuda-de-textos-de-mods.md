# Historia 026: Un nombre descartado de un mod no deja su género, y sin trampas en el catálogo

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (estado: aprobado), validación al arrancar y trato de los errores de un mod
**Pruebas**: `docs/10-sistemas/interfaz/idioma-y-textos/pruebas.md`
**ADR**: ADR-0027 (estado: aprobado)
**Ensamblado**: Presentation y Content
**APIs de Godot**: Ninguna
**Origen**: deudas TD-217, TD-218 y TD-219 (triaje 2026-12-20, bloque H-TEXTOS; disparador «textos-traducibles 017» cumplido: 017 `Hecha`). Comprobadas contra `main` el 2026-12-21 (r534):
- TD-217: `EntryValidator` descarta cada entrada por separado (`EntryValidator.cs:100-117`, `Without`): si el `.name` de un mod se descarta (patrón mal formado) y su `.gender` es válido, queda el nombre anterior con el género del mod.
- TD-218: `TextCatalogue` conserva el parámetro `discarded` (`TextCatalogue.cs:27-33`), que borra todas las entradas de una clave, textos anteriores incluidos; ningún código de producción lo pasa (`TextBootstrap.cs:74`, `PseudoLanguageSwitch.cs:51`) y `EntryValidationResult.Discarded` (`EntryValidator.cs:12`) solo sirve para él. Es una trampa: quien lo pase pierde el texto anterior. Se paga aquí por la regla 2 de «Deuda técnica» (S, mismos archivos).
- TD-219: la documentación de `LocaleSet.Languages` (`LocaleSet.cs:7`) no dice que una clave puede repetirse (una entrada por capa, `LocaleMerger.cs:85-103`).
**Qué hace**: un `.name` de mod descartado arrastra el `.gender` de la misma clave y del mismo origen; el catálogo deja de aceptar `discarded`; la documentación avisa de las claves repetidas.

## Criterios de aceptación
- [ ] CA-H026-1 (TD-217): base con `x.name` = «Pino» y `x.gender` = m; mod con `x.name` de patrón mal formado y `x.gender` = f. El catálogo da «Pino» con género m y el informe del mod nombra los dos descartes (fallo inicial: género f).
- [ ] CA-H026-2 (TD-217): si el `.name` del mod es válido, su `.gender` válido rige como hoy (sin cambios).
- [ ] CA-H026-3 (TD-218, commit `refactor(...)` aparte): `TextCatalogue` ya no tiene el parámetro `discarded` ni `EntryValidationResult` la propiedad `Discarded`; `TextCatalogueFallbackTests`, `EntryValidatorTests` y `MalformedEnglishPatternTests` (usa `Discarded`, `:49`) se adaptan sin perder casos de respaldo.
- [ ] CA-H026-4 (TD-219): la documentación de `LocaleSet.Languages` dice que una clave puede repetirse, en orden de carga, y que rige la última.

## Archivos
Producción (contados contra `main` el 2026-12-21, 3 de 5):
- `src/Presentation/Text/EntryValidator.cs` (CA-1, CA-3)
- `src/Presentation/Text/TextCatalogue.cs` (CA-3)
- `src/Content/Locale/LocaleSet.cs` (CA-4; el registro cita `LocaleMerger.cs`, pero la documentación está aquí)

Tests: `tests/Presentation.Tests/Text/EntryValidatorTests.cs`, `tests/Presentation.Tests/Text/TextCatalogueFallbackTests.cs`, `tests/Presentation.Tests/Text/MalformedEnglishPatternTests.cs`, `tests/Presentation.Tests/Text/ModTextEndToEndTests.cs`.

## Fuera de alcance
- TD-201: ya resuelta (`src/Game/Text/TextBootstrap.cs:120` convierte `LocaleNotice` en `ModTextIssue`).

## Dependencias
- Depende de: nada sin integrar. Ningún reclamo vigente toca estos archivos.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (no cambia: Presentación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario (no aplica: solo nombres de mods mal formados).
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
