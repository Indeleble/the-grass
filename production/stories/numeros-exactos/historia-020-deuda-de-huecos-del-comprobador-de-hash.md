# Historia 020: Huecos del comprobador de hash de textos

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-numeros-020
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), determinismo
**Pruebas**: criterios de arquitectura de ADR-0005
**Requisitos**: TR-determinismo-001
**ADR**: ADR-0005 — Azar por clave (estado: aprobado)
**Resumen del ADR**: la simulación no usa hashes que cambien entre procesos, y un test lo comprueba.
**Versión del ADR**: 2026-11-30
**Ensamblado**: tests
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el test de arquitectura detecta el hash de un texto.
- Prohibido: relajar una detección existente.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] TD-111a: se detecta `T.GetHashCode()` con `string` a través de dos niveles de genéricos y de un genérico de `ModApi`. — `ForbiddenTextHashTests.TextHashedThroughSeveralGenerics_IsReported`, `GenericsOfModApi_AreOpened`, `TextHashedByAGenericOfAnOpenedAssembly_IsReported`
- [x] TD-111b: se detecta el hash de tuplas o records con textos vía `EqualityComparer<…>.Default` e `IEqualityComparer<>`, y `EqualityComparer<T>.Default.GetHashCode(v)` con `T = string`. — `HashOfATextHolderThroughAComparer_IsReported`, `TextHashedByAComparerOfATypeParameter_IsReported`
- [x] TD-111c: se detecta el delegado `comparer.GetHashCode` del comparador no genérico. — `NonGenericComparerHashAsDelegate_IsReported`
- [x] TD-111d: se detecta el texto guardado en un campo `object` (también los de lambdas, iteradores y `async`) al llamar a `GetHashCode()`. — `TextHashedFromAField_IsReported`

## Notas de implementación
- Origen: revisión de la 018 (2026-12-05). Si algún caso pide un análisis desproporcionado, anotar por qué y dejarlo fuera.
- Si una detección nueva señala código de `src/`, no relajar la regla: parar y contarlo.

## Fuera de alcance
- Detecciones que no sean de hash de textos.

## Archivos
- tests/Simulation.Tests/Arquitectura/ForbiddenIlTracking.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenGenericHashes.cs (nuevo)
- tests/Simulation.Tests/Arquitectura/ForbiddenHashFixtures.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenTextHashTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ForbiddenTextHashTests" --logger "console;verbosity=minimal"`
```
TextHashedThroughSeveralGenerics_IsReported(method: "TwoLevels") [FAIL]          Assert.Contains() Failure: Item not found in collection
TextWrappedInATupleByAGeneric_IsReported [FAIL]
HashOfATextHolderThroughAComparer_IsReported(method: "DefaultOfATuple") [FAIL]
TextHashedByAComparerOfATypeParameter_IsReported(method: "Default") [FAIL]
NonGenericComparerHashAsDelegate_IsReported(method: "FromAParameter") [FAIL]
TextHashedFromAField_IsReported(type: IteratorHashFixture) [FAIL]                 Assert.Contains() Failure: Filter not matched in collection
TextHashedFromAField_IsReported(type: TupleFieldHashFixture) [FAIL]
GenericsOfModApi_AreOpened [FAIL]
TextHashedByAGenericOfAnOpenedAssembly_IsReported [FAIL]                           System.NotImplementedException
Con error! - Con error: 35, Superado: 4, Omitido: 0, Total: 39
```
(Muestra de los 35. Los 4 que pasan son los casos permitidos, guardas contra falsos positivos.)
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests`: 2011 pasan, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` correcto. Ninguna detección nueva señala código de `src/`.
Hueco añadido en la revisión (comparador no genérico sobre un parámetro de tipo): fallo inicial `TextHashedByAComparerOfATypeParameter_IsReported(method: "NonGeneric")`, 1 de 40, antes de implementarlo.
Soak: no aplica (solo tests).

**Desviaciones y decisiones**:
- `/story-readiness` no consta. Implementada sin subagente (ahorro de tokens). `Rama` y `Archivos` actualizados; las versiones de ADR y manifiesto coincidían.
- Dos expectativas de los tests se corrigieron en el commit de implementación: cuando un genérico envuelve su parámetro en una tupla, el informe nombra lo ligado al parámetro (`System.String.GetHashCode`).
- Además de los genéricos del ensamblado analizado, solo se abren los de `ModApi`; los del runtime no. `ModApi` no tiene hoy genéricos que hagan hash: el recorrido entre ensamblados se prueba con uno del runtime.
- El delegado del comparador no genérico se señala siempre, aunque luego solo reciba números.
- Un campo que recibe un texto en cualquier punto del ensamblado cuenta como texto en todas sus lecturas.
- Se detecta también el hash de una tupla guardada en un campo que no es `readonly` (se lee por dirección).

**Fuera, por análisis desproporcionado**:
- Texto que llega a un campo a través de un parámetro (constructor, propiedad, método), de `ref`/`out` o de un elemento de colección: exige seguir valores entre métodos.
- Genéricos llamados por despacho virtual o de interfaz: no se sabe qué implementación se ejecuta.
- Iteradores y métodos `async` genéricos que hacen hash de su parámetro: el cuerpo está en una máquina de estados que nadie llama por su nombre.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-018-limpieza-del-comprobador-de-apis.md
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No aplica: solo tests.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No aplica: nada visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: sin `/story-readiness` (aceptado por el usuario); casos fuera por análisis desproporcionado (ver «Fuera, por análisis desproporcionado») · **Evidencias**: tras `git merge main`, `dotnet test TheGrass.sln`: Simulation.Tests 2098/2098 y Presentation.Tests 55/55; `dotnet build` con 0 warnings; `dotnet format --verify-no-changes` correcto; ninguna detección señala código de `src/`. Soak: no aplica. Capturas: no aplica.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (en la sesión de desarrollo), sin cambios obligatorios. Sugerencias 1 a 4 (huecos): las anota la sesión principal como una deuda; sugerencia 5: descartada. · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES
## Decisiones fuera del diseño
- Además de los genéricos del ensamblado analizado, solo se abren los de `ModApi`, no los del runtime (`tests/Simulation.Tests/Arquitectura/ForbiddenGenericHashes.cs`) · se queda, 2026-12-05
- El delegado del comparador no genérico se señala siempre, aunque solo reciba números (`tests/Simulation.Tests/Arquitectura/ForbiddenIlTracking.cs`) · se queda, 2026-12-05
- Un campo que recibe un texto en cualquier punto del ensamblado cuenta como texto en todas sus lecturas (`ForbiddenIlTracking.cs`) · se queda, 2026-12-05
- También se detecta el hash de una tupla guardada en un campo que no es `readonly` (`ForbiddenIlTracking.cs`) · se queda, 2026-12-05
