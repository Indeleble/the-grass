# Historia 027: Los fallos de textos se ven en el registro y un texto con género no bloquea el arranque

> **Épica**: textos-traducibles · **Estado**: Lista · **Capa**: Presentación · **Tipo**: Integración · **Estimación**: M
> **Origen**: tanda A14 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-387, TD-388, TD-410, TD-411, TD-412.
> **Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobada), regla 2 · **ADR**: ADR-0027 D3 y D6 (aprobado)
> **Hash**: no cambia. **Visible**: no; solo mensajes en la consola de Godot.

## Defectos comprobados en el código
- `TextCatalogue.cs:111` y `235-241` guardan los diagnósticos en una lista que nadie lee (`GameTexts.cs` no la toca).
- `TextBootstrap.cs:37-38` pasa firmas vacías: un texto con `{x_gender}` o `{x_sex}`, en inglés o en otro idioma, es «parámetro no entregado» y bloquea el arranque (`EntryValidator.cs:189-194`).
- `LanguageChooser.cs:39` es un segundo evento de cambio, sin ningún suscriptor en `src/`.
- `LanguageSwitcher.cs:41-47` notifica siempre, también cuando `SetLocale` ya ha notificado.

## Criterios de aceptación
- [ ] CA-H027-1: el catálogo avisa de cada diagnóstico nuevo (clave ausente, fallo de composición, suscriptor que falla), una vez por idioma y clave. Primero la firma; hoy falla por aserción: cero avisos.
- [ ] CA-H027-2: `GameTexts` escribe cada aviso con `GD.PushWarning` o `GD.PushError` según su gravedad, incluidos los anteriores a suscribirse. Se verifica en una ejecución con una clave ausente (salida de Godot en las evidencias).
- [ ] CA-H027-3: `TextBootstrap.Load` con un texto base en inglés que usa `{item_gender, select, …}` y otro con `{who_sex, select, …}` no bloquea; tampoco una base cuyo inglés es «{resource} depleted», sin sufijo, y cuyo español usa `{resource_gender, select, …}` (ADR-0027 D5). Hoy fallan los dos casos: `BlocksStartup` es true.
- [ ] CA-H027-4: un `X_gender` sin el hueco `X` en el inglés sigue dando error.
- [ ] CA-H027-5: `LanguageChooser` no declara eventos (test por reflexión). Hoy falla: declara uno. Se ajusta `LanguageChooserTests`.
- [ ] CA-H027-6: al cambiar de idioma cada control recibe una sola notificación; recomponer con el mismo idioma sigue notificando. Se verifica contando en una ejecución de Godot (sin test automático).

## [PREGUNTA: aplicada la recomendada]
No hay tabla de tipos de parámetro: el tipo de `X` se deduce de los sufijos usados en cualquier idioma (`X_gender` → contenido, `X_sex` → colono), siempre que el inglés del juego base tenga el hueco `X`.

## Archivos (5, recontados)
`src/Presentation/Text/TextCatalogue.cs`, `LanguageChooser.cs`, `src/Game/Text/GameTexts.cs`, `TextBootstrap.cs`, `LanguageSwitcher.cs`. `ParameterCollector` es `internal`: la deducción se hace en `TextBootstrap` sin usarlo, o se para si pide un sexto archivo.

## Dependencias
Ninguna. Van después las tandas A15, B37 y B38.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: se adjunta la salida de consola de CA-H027-2 y 6)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
