# Historia 005: Normalizar la semilla en la capa de entrada

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: En curso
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
- [ ] CA-15a: «  valle-1 » y «valle-1» dan el mismo texto; un carácter compuesto y su forma descompuesta, también.
- [ ] Mayúsculas y espacios interiores se conservan.
- [ ] `null` lanza `ArgumentNullException`; un texto vacío tras recortar, `ArgumentException` [PREGUNTA: aplicada la recomendada].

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

## Dependencias
- Depende de: Ninguna
- Desbloquea: pantalla de creación y SimCli

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
