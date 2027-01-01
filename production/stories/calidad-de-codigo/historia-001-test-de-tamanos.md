# Historia 001: Un test vigila el tamaño de métodos, clases y firmas

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (codigo, sección 4)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica (solo tests)
> **Estimación**: M
> **Rama**: sesion/r1357-calidad-001
> **Versión del manifiesto**: 2027-01-01
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: medida 2 del usuario (2027-01-01). Hoy nada comprueba los límites de `.claude/rules/codigo.md`: 166 métodos pasan de 30 líneas y 150 firmas de 4 parámetros.
**Qué hace**: un test lee `src/` y `tools/*.cs` con Roslyn y lo compara con una línea base escrita en un archivo. Lo nuevo no se pasa; lo apuntado no crece.
**Especificación**: N/A (calidad interna) · **ADR**: N/A · **Ensamblado**: Simulation.Tests · **APIs de Godot**: ninguna
**Dependencia aprobada** (usuario, 2027-01-01): `Microsoft.CodeAnalysis.CSharp`, solo en tests.

## Criterios de aceptación
- [ ] CA-H001-1: un método nuevo de más de 30 líneas hace fallar el test, que dice archivo, método, medida y límite. Se cuenta de la firma a la llave de cierre, sin atributos ni comentarios de documentación.
- [ ] CA-H001-2: igual con una clase de más de 300 líneas, **sumando todas sus partes `partial`**, y con una firma de más de 4 parámetros (métodos, constructores y constructores primarios de clase).
- [ ] CA-H001-3: lo que hoy se pasa está en `size-baseline.txt`, una línea por método, clase o firma, en orden estable. Crecer sobre su cifra falla. Una línea cuyo código ya cumple o ya no existe también falla: se borra, y así la lista solo encoge.
- [ ] CA-H001-4: la clave es el nombre completo del tipo y del método con los tipos de sus parámetros, no la ruta ni el número de línea: mover un archivo no altera nada.
- [ ] CA-H001-5: la regla se prueba con texto de C# de ejemplo para cada límite: justo en el límite pasa, uno más falla, `partial` en dos textos suma.
- [ ] CA-H001-6: no mira `bin/`, `obj/` ni código generado. Si tarda más de 10 s, lleva `Category=Slow`.
- [ ] CA-H001-7: el paquete solo aparece en proyectos de `tests/`; un test lo comprueba.

`[PREGUNTA: aplicada la recomendada]` Los registros posicionales de datos no cuentan como firma larga: los más grandes los trata la 054.

La complejidad ciclomática (10) ya la para el build (CA1502).

## Archivos
Contados sobre el código (2027-01-01), **0 de producción**. De test:
- tests/Simulation.Tests/Simulation.Tests.csproj
- tests/Simulation.Tests/Architecture/CodeSizeTests.cs (nuevo)
- tests/Simulation.Tests/Architecture/CodeSizeScanner.cs (nuevo)
- tests/Simulation.Tests/Architecture/size-baseline.txt (nuevo)

## Fuera de alcance
Buscar código copiado; llamarlo desde `tools/` (ya corre en las rápidas que pasa `integrar.ps1`).

## Dependencias
Ninguna de esta épica. Espera a que se integre `r1330-escalon`, que reclama `tests/Simulation.Tests/*`. Dos ramas que toquen la línea base a la vez chocarán en ese archivo: se resuelve al integrar volviendo a medir.

## Evidencias
**Exigido**: test, con fallo inicial por aserción.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~CodeSizeTests"`, con el escáner devolviendo vacío:
- `Class_OfThreeHundredAndOneLines_Fails`, `Signature_OfFourParameters_PassesAndOfFiveFails`, `PartialClass_InTwoTexts_AddsUp`: `Assert.Single() Failure: The collection was empty`
- `BuildOutputAndGeneratedCode_AreNotScanned`: `Assert.False() Failure`
- `RoslynPackage_IsReferencedOnlyByTestProjects`: `Assert.NotEmpty() Failure: Collection was empty`
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
