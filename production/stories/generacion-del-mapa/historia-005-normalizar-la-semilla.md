# Historia 005: Normalizar la semilla en la capa de entrada

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-semilla
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 1
**Pruebas**: `pruebas.md` de generación, CA-15a
**Requisitos**: TR-mapa-003
**ADR**: ADR-0009 D7 (aprobado)
**Resumen del ADR**: la entrada recorta espacios y normaliza a NFC; la simulación recibe el texto ya normalizado. La función vive en el ensamblado de presentación sin Godot.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: NFC en la capa de entrada.
- Prohibido: normalizar dentro de `Simulation`.
- Límite: sin impacto.

## Criterios de aceptación
- [x] CA-15a: «  valle-1 » y «valle-1» dan el mismo texto; un carácter compuesto y su forma descompuesta, también. — `Normalise_SurroundingWhiteSpace_IsRemoved`, `Normalise_EquivalentSequences_GiveTheSameNfcText`
- [x] Mayúsculas y espacios interiores se conservan. — `Normalise_CaseAndInnerSpaces_AreKept`
- [x] `null` lanza `ArgumentNullException`; un texto vacío tras recortar, `ArgumentException`. Decidido (2026-12-10). — `Normalise_Null_Throws`, `Normalise_NothingLeftAfterTrimming_Throws`

## Notas de implementación
- No hay longitud máxima: el límite es del campo de la pantalla.

## Fuera de alcance
- Proponer una semilla aleatoria (inicio y fin).

## Archivos
- src/Presentation/Input/SeedText.cs
- tests/Presentation.Tests/Input/SeedTextTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test tests/Presentation.Tests/Presentation.Tests.csproj --filter "FullyQualifiedName~SeedTextTests"`, con `SeedText.Normalise` como esqueleto:

```
Normalise_EquivalentSequences_GiveTheSameNfcText(...) [FAIL]
   System.NotImplementedException : The method or operation is not implemented.
Normalise_Null_Throws [FAIL]
   Expected: typeof(System.ArgumentNullException)
   Actual:   typeof(System.NotImplementedException)
Con error! - Con error: 22, Superado: 0, Omitido: 0, Total: 22
```

**Verde final** (lo rellena /dev-story):

`dotnet test TheGrass.sln`: Presentation 627 pasan, Simulation 4701 pasan, 0 fallan (los tests de rendimiento salen como omitidos). `dotnet build` con 0 advertencias y `dotnet format --verify-no-changes` limpio.

**Decisiones propias**. Decidido (2026-12-10):
- Nombre `SeedText.Normalise`, en `TheGrass.Presentation.Input`.
- Primero recorta y después normaliza (el orden en que lo dice D7).
- «Espacios en blanco» es la propiedad Unicode `White_Space` (la de `string.Trim`): U+200B y U+FEFF se conservan.
- NFC, no NFKC: ligaduras y superíndices se conservan.
- Un texto con un sustituto UTF-16 suelto lanza `ArgumentException`, no se repara.

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión de la misma sesión, sin contexto limpio) · Commits: f5a0dd6a (test), 259e323d (feat) · Archivos: `SeedText.cs`, `SeedTextTests.cs`

Build, formato y tests en verde; conforme con ADR-0009 D7; sin Godot, sin literales visibles y sin números de diseño; test antes que la implementación; Godot y C#: N/A.

1. Con `InvariantGlobalization` activado, .NET documenta que `string.Normalize` devuelve el texto sin cambios. Hoy ni `src/` ni `tools/` lo activan (los tests cubren solo el proceso de test). — Consecuencia: si SimCli o el juego exportado lo activan, una semilla descompuesta da otro valle sin ningún error. — Propuesta: deuda (disparador: la primera historia en la que SimCli o `Game` llamen a `SeedText.Normalise`).

## Dependencias
- Depende de: Ninguna
- Desbloquea: pantalla de creación y SimCli

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: no cambia la simulación)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible)
- [ ] /revisar-codigo aprobado. (solo autorrevisión; ver Notas de cierre)

## Notas de cierre
**Cerrada**: 2026-12-10 (autorizada por el usuario) · **Veredicto**: COMPLETE WITH NOTES · **Criterios**: 3 de 3 (aplazados: ninguno)
**Evidencias**: `dotnet build` sin warnings; `dotnet test TheGrass.sln` en verde (Presentation 627, Simulation 4838; rendimiento omitidos); `dotnet format --verify-no-changes` limpio; test (f5a0dd6a) antes que implementación (259e323d); soak N/A; captura N/A.
**Alcance**: 2 archivos, los de `## Archivos`. Manifiesto 2026-12-08b, vigente.
**Desviaciones** (ADVISORY):
- Revisión: APPROVED WITH SUGGESTIONS por autorrevisión de la misma sesión, sin contexto limpio ni `/revisar-codigo` independiente.
- No consta que se pasara `/story-readiness`.
- Sugerencia 1 de la revisión anotada como deuda: TD-333.

**Revisión**: autorrevisión, APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

## Decisiones fuera del diseño
Todas se quedan (aceptadas por el usuario, 2026-12-10), en `src/Presentation/Input/SeedText.cs`:
- `null` lanza `ArgumentNullException`; un texto vacío tras recortar, `ArgumentException`.
- Nombre `SeedText.Normalise`, en `TheGrass.Presentation.Input`.
- Primero recorta y después normaliza.
- «Espacios en blanco» es la propiedad Unicode `White_Space`: U+200B y U+FEFF se conservan.
- NFC, no NFKC: ligaduras y superíndices se conservan.
- Un sustituto UTF-16 suelto lanza `ArgumentException`, no se repara.
