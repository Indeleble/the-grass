# Historia 049a: El aviso de fallo se lee en el idioma del jugador

> **Épica**: montaje (`production/epics/montaje.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01, Q-A7 (fila P2 de `calidad-de-codigo`)
> **Estado**: Lista (archivos contados el 2027-01-02)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
Decisión del usuario (2027-01-01): una frase traducida dice qué ha pasado y debajo va el detalle técnico en inglés. Hoy todo el aviso sale en inglés.
**ADR**: ADR-0027 (textos, aprobado) y ADR-0029 (aprobado).

## Criterios de aceptación
- [ ] CA-H049a-1: el aviso se compone con la frase de `data/locale` del idioma activo y, debajo, las líneas técnicas en inglés sin cambiar.
- [ ] CA-H049a-2: lo usan los fallos al crear la partida, el agua que pasa al procesador y los textos que impiden arrancar. Si el catálogo no tiene la frase, sale solo el detalle.
- [ ] CA-H049a-3: la partida que se para porque falla un paso usa su propia frase. `[PREGUNTA: aplicada la recomendada: también se traduce, aunque no es un fallo al arrancar]`
- [ ] CA-H049a-4: las frases existen en inglés y español, y se quitan de `Accepted` las tres entradas de avisos de `NoLiteralsInCodeTests`.

## Archivos
Contados sobre el código (2027-01-02), 5 de producción:
- src/Presentation/Text/FailureNotice.cs (nuevo: compone frase y detalle, sin Godot)
- src/Game/SessionHost.cs (`Fail` y `WarnIfTheWaterIsOnTheProcessor`)
- src/Game/Text/GameTexts.cs (`Stop`)
- data/locale/en/startup.po (nuevo)
- data/locale/es/startup.po (nuevo)

Tests: `tests/Presentation.Tests/Text/FailureNoticeTests.cs` (nuevo) y `Architecture/NoLiteralsInCodeTests.cs`.

## Dependencias
- Ninguna. La 049c va después (comparten `SessionHost.cs`).

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa los criterios de arriba y manda donde difiera.
- CA-2: cada fallo con su frase; si falta, nunca sale la marca `[[clave]]`. Si fallan los propios textos, la frase sale en **inglés** (decisión del usuario, 2027-01-02).
- CA-4: sin poner otras excepciones en su lugar; un `OS.Alert` con texto a mano sigue fallando.
- Tests: `Architecture/SourceLiteralScanner.cs` solo admite en `OS.Alert` una llamada directa al catálogo; tiene que admitir `FailureNotice`, con caso bueno y caso malo, explicado en la revisión (AI-09). Qué frase usa cada aviso lo miran la revisión y la captura.
- Definición de hecho: si cambia la simulación, soak (N/A).

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (El aviso es una ventana del sistema: si el MCP no la capta, la mira el usuario.)
- [ ] /revisar-codigo aprobado.
