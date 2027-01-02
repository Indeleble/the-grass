# Historia 076: El análisis de textos ve un `new("…")` de tipo no evidente

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: TD-197
> **Estado**: Implementada
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1388-calidad-076
> **Versión del manifiesto**: 2027-01-01
> **Última actualización**: 2027-01-01

## Contexto
`tests/Presentation.Tests/Architecture/SourceLiteralScanner.cs` analiza el texto: no ve un `new("…")` cuando el tipo no es evidente (colecciones de `TextKey`, ternarios, `return`). Una clave inexistente pasaría el test y el jugador vería `⟦clave⟧`.

## Criterios de aceptación
- [x] CA-H076-1: test antes: una clave inexistente en una colección de `TextKey`, en un ternario y en un `return` hace fallar el análisis. — `AnUnknownKeyCreatedWhereTheTypeIsNotEvident_Fails`
- [x] CA-H076-2: no aparecen falsos positivos en el código actual. — `Ca23_NoCodeOfGameOrPresentation_HasAHandWrittenTextOrAnUnknownKey`, `ABareCreationOfSomethingElse_IsNotTakenForAKey`

## Archivos
0 de producción. De test, en `tests/Presentation.Tests/Architecture/`: `SourceLiteralScanner.cs`, `SourceLiteralScanner.TargetTyped.cs` (nuevo) y `NoLiteralsInCodeTests.cs`.

## Dependencias
Ninguna.

## Evidencias
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~NoLiteralsInCodeTests" -m:1`
```
AnUnknownKeyCreatedWhereTheTypeIsNotEvident_Fails(source: "TextKey Of(int x) { return new(\"ui.menu.missing\");"···) [FAIL]
   Assert.Single() Failure: The collection was empty
Con error! - Con error: 14, Superado: 96, Total: 110
```
**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 4292 pasan; Simulation 12871 pasan, 1 omitido; 0 fallos. `dotnet format --verify-no-changes` sin cambios.

**Decisión propia** `[PREGUNTA: aplicada la recomendada]`: la clave interpolada `tools.reason.{code}` de `MagnetAnnouncement`, que el análisis ahora ve, entra en `Accepted`; `RoadToolInputReasonTextsTests` ya exige texto para cada código.

## Revisión de código
Fecha: 2027-01-02 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión de la sesión; falta la independiente) · Archivos: los tres de `## Archivos`
1. El análisis lee texto: no sigue `keys.Add(new("…"))` ni una asignación posterior `key = new("…")` — Consecuencia: una clave inexistente escrita así pasaría el test — Propuesta: que lo valore la revisión independiente (ningún criterio lo pide; seguirlo exige resolver el tipo de la variable).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
