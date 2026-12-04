# Historia 005: Propósitos declarados una sola vez

> **Épica**: azar-determinista (`production/epics/azar-determinista.md`)
> **Estado**: Implementada
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-azar-005
> **Versión del manifiesto**: 2026-12-04b
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md` (estado: aprobado), caso límite 19; criterios de ADR-0005 (pautas «Qué entra en la clave» y «Propósitos», «Criterios de validación» 4)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-01
**Requisitos**: TR-determinismo-002
**ADR**: ADR-0005 — Azar determinista por clave (estado: aprobado)
**Resumen del ADR**: cada propósito es una constante `<sistema>.<propósito>` declarada una vez; dos textos o hashes iguales fallan al arrancar con los dos IDs; un cambio de algoritmo crea `<nombre>@2`.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cada propósito se declara una vez y no cambia de significado; IDs de contenido en la clave como hash de su texto; dos hashes iguales fallan al arrancar.
- Prohibido: el entero de carga en una clave.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-AZ005-1: GIVEN dos declaraciones del mismo texto, o dos textos con el mismo hash (función de hash de prueba) WHEN se valida el registro THEN falla con un mensaje que nombra los dos IDs. — `Validate_SameTextDeclaredTwice_FailsNamingBothIds`, `Validate_TwoTextsWithTheSameHash_FailsNamingBothIds`
- [x] CA-AZ005-2: GIVEN un texto sin la forma `<sistema>.<propósito>` (con sufijo `@n` opcional) THEN se rechaza; `partida.fundador` y `partida.fundador@2` son propósitos distintos. — `Validate_TextWithoutThePurposeForm_IsRejectedNamingIt`, `Validate_TextWithThePurposeForm_IsAccepted`, `Validate_VersionedPurpose_IsDistinctFromTheOriginal`
- [x] CA-AZ005-3: GIVEN un conjunto de tiradas sobre IDs de contenido WHEN se añade un ID de contenido o un propósito nuevo THEN las tiradas anteriores no cambian. — `Bits_AfterAddingAContentIdAndAPurpose_DoesNotChangeEarlierRolls`
- [x] Determinismo: el orden de declaración no afecta a ningún valor ni al mensaje de error. — `Get_DeclaredInAnotherOrder_GivesTheSamePurposes`, `Validate_SeveralDuplicatesInAnyOrder_GivesTheSameMessage`, `Validate_CollisionInAnyOrder_GivesTheSameMessage`, `Validate_SeveralMalformedTextsInAnyOrder_GivesTheSameMessage`
- [x] Rendimiento: sin impacto esperado — una validación al arrancar. — sin medida: nada por tick

## Notas de implementación
- Los propósitos de cada sistema los declara la épica del sistema; aquí solo el mecanismo y `partida.fundador`.
- El prefijo `mod:<id>/` es de la historia 008.
- Al declarar `partida.fundador` se documenta que la palabra `A` de la clave es el índice del fundador; la tabla dorada de la historia 002 ya lo supone (sugerencia 4 de su revisión).

## Fuera de alcance
- Colisiones entre IDs de las tablas de `data/` (épica registro-de-contenido).

## Archivos
- src/Simulation/Randomness/RollPurposeRegistry.cs
- tests/Simulation.Tests/Randomness/RollPurposeRegistryTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Randomness/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RollPurposeRegistryTests"` (solo firmas; `PartidaRollPurposes.Founder` vacía):
```
Validate_SameTextDeclaredTwice_FailsNamingBothIds, Validate_TwoTextsWithTheSameHash_FailsNamingBothIds,
Validate_TextWithoutThePurposeForm_IsRejectedNamingIt (22 casos):
   Expected: typeof(System.ArgumentException)  Actual: typeof(System.NotImplementedException)
Validate_TextWithThePurposeForm_IsAccepted (6 casos), Validate_VersionedPurpose_IsDistinctFromTheOriginal,
Get_UndeclaredPurpose_FailsNamingIt, ...:
   System.NotImplementedException : The method or operation is not implemented.
Founder_IsThePublishedPurpose: falla la aserción (constante vacía)
Con error:    40, Superado:     0, Total:    40
```
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests`: 525 superados, 0 fallos (incluidos los tests de arquitectura y la tabla dorada de la historia 002). `dotnet build` sin advertencias; `dotnet format TheGrass.sln --verify-no-changes` sin cambios.

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario).
- Sin subagente de implementación (ahorro de tokens): la sesión escribió tests y código, en commits separados.
- La historia estaba escrita contra el manifiesto 2026-12-03c; actualizada a 2026-12-04b. Las reglas de esta capa no cambian.
- `/story-readiness` no consta ejecutada.

## Decisiones propias
- Forma del texto: cada parte empieza por letra minúscula ASCII y sigue con minúsculas, dígitos o `_` (ADR-0007 no menciona los dígitos); exactamente un punto.
- Versión `@n` con n desde 2 y sin ceros a la izquierda: `@1` sería otro nombre del propósito sin sufijo.
- El registro se construye de una lista de textos (`Validate`) y lanza `ArgumentException` en el primer error en orden ordinal; el texto repetido se informa como mismo hash, nombrando los dos IDs.
- `Get` de un propósito no declarado lanza `KeyNotFoundException`.
- La función de hash se inyecta con una sobrecarga pública (solo la usan los tests).
- `partida.fundador` se declara en `PartidaRollPurposes`, en el mismo archivo del registro, porque aún no hay carpeta de partida.

## Dependencias
- Depende de: production/stories/azar-determinista/historia-002-azar-por-clave.md
- Desbloquea: Ninguna en estas tres épicas

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
