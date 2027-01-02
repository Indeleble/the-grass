# Historia 001: Un test vigila el tamaño de métodos, clases y firmas

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (codigo, sección 4)
> **Estado**: Hecha (2027-01-02)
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
- [x] CA-H001-1: un método nuevo de más de 30 líneas hace fallar el test, que dice archivo, método, medida y límite. Se cuenta de la firma a la llave de cierre, sin atributos ni comentarios de documentación. — `Method_OfThirtyOneLines_FailsNamingFileMethodMeasureAndLimit`, `Method_DocCommentsAndAttributes_AreNotCounted`
- [x] CA-H001-2: igual con una clase de más de 300 líneas, **sumando todas sus partes `partial`**, y con una firma de más de 4 parámetros (métodos, constructores y constructores primarios de clase). — `Class_OfThreeHundredAndOneLines_Fails`, `PartialClass_InTwoTexts_AddsUp`, `Signature_OfFourParameters_PassesAndOfFiveFails`, `PrimaryConstructor_OfFiveParameters_Fails`
- [x] CA-H001-3: lo que hoy se pasa está en `size-baseline.txt`, una línea por método, clase o firma, en orden estable. Crecer sobre su cifra falla, y encoger sin bajarla también. Una línea cuyo código ya cumple o ya no existe también falla: se borra, y así la lista solo encoge. — `SourceAndTools_StayWithinTheLimitsOrTheBaseline`, `SizeBaselineTests.Baseline_*`
- [x] CA-H001-4: la clave es el nombre completo del tipo y del método con los tipos de sus parámetros, no la ruta ni el número de línea: mover un archivo no altera nada. — `Key_IsTheFullNameWithParameterTypes_WhereverTheCodeIs`
- [x] CA-H001-5: la regla se prueba con texto de C# de ejemplo para cada límite: justo en el límite pasa, uno más falla, `partial` en dos textos suma. — `*_OfThirtyLines_Passes`, `Class_OfThreeHundredLines_Passes`, `Signature_*`, `PartialClass_InTwoTexts_AddsUp`
- [x] CA-H001-6: no mira `bin/`, `obj/` ni código generado. Si tarda más de 10 s, lleva `Category=Slow`. — `BuildOutputAndGeneratedCode_AreNotScanned`; 4 s, sin `Category=Slow`
- [x] CA-H001-7: el paquete solo aparece en proyectos de `tests/`; un test lo comprueba. — `RoslynPackage_IsReferencedOnlyByTestProjects`

`[PREGUNTA: aplicada la recomendada]` Los registros posicionales de datos no cuentan como firma larga: los más grandes los trata la 054.

La complejidad ciclomática (10) ya la para el build (CA1502).

## Archivos
Contados sobre el código (2027-01-01), **0 de producción**. De test: los cinco del final de la ficha.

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
- Arreglos de la revisión: `Baseline_ShrunkButStillOver_FailsGivingTheNewLine`, `Baseline_LineOutOfOrder_FailsNamingIt` y las lambdas: `Assert.Single() Failure: The collection was empty`; `EveryFailure_NamesTheBaselineFile`: `Assert.Contains() Failure: Sub-string not found`; `Key_OfACheckedOperator_IsItsOwn`: `Expected: "N.C.operator +(C, C) 31"`, `Actual: "N.C.operator +(C, C) 32"`
**Verde final** (lo rellena /dev-story):
- `dotnet build TheGrass.sln`: 0 avisos, 0 errores.
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 4226 (Presentation) y 12717 (Simulation, 1 omitida) pasan, 0 fallan. Después solo cambió el escáner: `CodeSizeTests`, 39 de 39.
- `dotnet format --verify-no-changes`: sin avisos en los archivos de la historia; falla en `tests/Simulation.Tests/Roads/FootbridgeAccessTests.Hillside.cs:146`, que ya está así en `main` (7e4ec2cc5) y lo reclama `r1355`.
- Tras los arreglos de la revisión y con `main` dentro (incluye `r1355`): rápidas 4226 y 12744 (1 omitida), 0 fallan; `CodeSizeTests` y `SizeBaselineTests`, 60 de 60. Medida de nuevo, la línea base no cambia: ya coincide línea a línea.
- Línea base: 391 líneas (45 clases, 168 métodos, 178 firmas); 48 son de `TheGrass.Simulation.Roads`, que `r1355` puede cambiar: al integrar la segunda rama se vuelve a medir.
- `comprobar-antes-de-revisar`: tests aflojados avisa de `size-baseline.txt` (+391) porque el archivo es nuevo; deuda TD-479 y TD-524 (CARPETA): sus disparadores no se cumplen.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Decisiones propias
- Las líneas de solo atributos o documentación tampoco cuentan dentro de una clase.
- «Clase» incluye `struct`, `record` e `interface`.
- Se miden también funciones locales (firma y líneas), accesores, operadores y propiedades de expresión.
- Se compilan para medir los símbolos `DEBUG`, `TOOLS` y `GODOT`.
- Una cifra que baja pero sigue sobre el límite obliga a bajar su línea: el fallo da la línea nueva (revisión previa, hallazgo 1).
- Se miden también las lambdas de un inicializador (líneas), los parámetros de toda lambda, `delegate` e indexador, y las sentencias de nivel superior.
- Claves que se repetirían: `checked` en el operador, `@archivo.cs` en un tipo `file`, `#2` en la segunda función local o lambda igual de un miembro, y la ruta en un programa sin clase (no tiene otro nombre: es la única clave que cambia al moverlo de carpeta).

## Revisión de código
Repaso de la propia sesión (7068c6686), no sustituye a la revisión independiente previa a integrar.
- Corregido: una función local en un programa de sentencias de nivel superior lanzaba una excepción (9debcc0c7 → 7068c6686).
- Revisión independiente (r1359, `previa-r1357-calidad-001.md`): 3 medios y 3 menores, los seis corregidos con test antes. Pendiente el repaso del revisor.
- Sin más defectos vistos. Solo tests; sin Godot, sin datos ni simulación.

## Archivos cambiados
- tests/Simulation.Tests/Simulation.Tests.csproj
- tests/Simulation.Tests/Architecture/CodeSizeTests.cs
- tests/Simulation.Tests/Architecture/SizeBaselineTests.cs
- tests/Simulation.Tests/Architecture/CodeSizeScanner.cs
- tests/Simulation.Tests/Architecture/size-baseline.txt

## Notas de cierre
**Cerrada**: 2027-01-02 (cierre en lote) · **Evidencias**: 2027-01-02-bateria-b.md (commit 31b8430a8), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aceptado por el usuario (2027-01-02): tareas internas, no visibles
