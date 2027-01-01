# Historia 076: El análisis de textos ve un `new("…")` de tipo no evidente

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: TD-197
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2027-01-01
> **Última actualización**: 2027-01-01

## Contexto
`tests/Presentation.Tests/Architecture/SourceLiteralScanner.cs` analiza el texto: no ve un `new("…")` cuando el tipo no es evidente (colecciones de `TextKey`, ternarios, `return`). Una clave inexistente pasaría el test y el jugador vería `⟦clave⟧`.

## Criterios de aceptación
- [ ] CA-H076-1: test antes: una clave inexistente en una colección de `TextKey`, en un ternario y en un `return` hace fallar el análisis.
- [ ] CA-H076-2: no aparecen falsos positivos en el código actual.

## Archivos
0 de producción. De test: `SourceLiteralScanner.cs` y sus casos.

## Dependencias
Ninguna.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
