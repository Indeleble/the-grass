# Historia 016: El test de arquitectura cierra `Complex`, `Half`, `NFloat`, los logaritmos de `BigInteger` y otras puertas al reloj, al azar y al hash

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M (era S; ampliada por decisión del usuario, 2026-12-04)
> **Rama**: historia/numeros-exactos-016-test-arquitectura-complex-half-nfloat
> **Versión del manifiesto**: 2026-12-04b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), sección «Pendiente de arquitectura»; criterios de ADR-0004 (D5, D6, pauta «Test de arquitectura»)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-35b (comparación exacta, no en coma flotante)
**Requisitos**: TR-determinismo-001, TR-determinismo-003
**ADR**: ADR-0004 — Cantidades exactas y números deterministas (estado: aprobado); ADR-0005 — Azar determinista por clave (estado: aprobado, versión 2026-11-30)
**Resumen del ADR**: las funciones trascendentes del sistema no son reproducibles entre equipos. Quedan tipos de .NET que llegan a ellas, o que no son deterministas, sin que el test los vea (sugerencia 1 de la revisión de la historia 015; decisión del usuario, 2026-12-04).
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation y ModApi (solo el test)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: test sin `float`, `MathF`, miembros prohibidos de `System.Math`, intrínsecos ni `Vector<T>` (metadatos e IL), con la única lista cerrada del caudal.
- Prohibido: ampliar la lista de exención sin decisión del usuario.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-N016-1: GIVEN un campo, un parámetro o una variable local de tipo `System.Numerics.Complex`, `System.Half` o `System.Runtime.InteropServices.NFloat` THEN se detecta cada uno.
- [ ] CA-N016-2: GIVEN llamadas a miembros de esos tres tipos (por ejemplo `Complex.Exp`, `Half.Sin`, `NFloat.Pow`) THEN se detectan.
- [ ] CA-N016-3: GIVEN llamadas a `BigInteger.Log` y `BigInteger.Log10` THEN se detectan; GIVEN otros usos de `BigInteger` THEN no se marcan.
- [ ] CA-N016-4: GIVEN `TheGrass.Simulation` y `TheGrass.ModApi` THEN no hay ningún hallazgo, y la lista de exención sigue vacía.
- [ ] CA-N016-5: GIVEN usos de `DateTimeOffset`, `Stopwatch`, `TimeProvider` y `System.Security.Cryptography.RandomNumberGenerator` THEN se detecta cada uno.
- [ ] CA-N016-6: GIVEN llamadas al hash de textos vía `StringComparer.GetHashCode` y `EqualityComparer<string>.GetHashCode`, y usos de `System.HashCode`, THEN se detectan; GIVEN un `StringComparer.Ordinal` usado en un diccionario o el código que genera el compilador en un `record` THEN no se marcan.
- [ ] Rendimiento: sin impacto esperado — solo tests.

## Notas de implementación
- Se amplía el comprobador de las historias 005 y 015; sin dependencias nuevas.
- Los tres tipos se prohíben enteros; de `BigInteger`, solo `Log` y `Log10`.
- Las puertas de CA-N016-5 y 016-6 vienen de la sugerencia 1 de la revisión de la 006 (decisión del usuario, 2026-12-04). `DateTimeOffset`, `Stopwatch`, `TimeProvider` y `RandomNumberGenerator` se prohíben enteros, como `DateTime` y `Random` en la 006. `[PREGUNTA: aplicada la recomendada: System.HashCode se prohíbe entero, porque su semilla cambia en cada proceso con cualquier tipo]`
- El almacén exento del caudal no admite nada de esto.
- De paso, los comentarios del comprobador y de los fixtures que citan solo ADR-0004 D5/D6 pasan a decir que la lista es más amplia (sugerencia 2 de la revisión de la 015).

## Fuera de alcance
- Separar por familias la clase de tests y los fixtures (sugerencia 3 de la revisión de la 015).
- Cambiar ADR-0004 o el manifiesto.

## Archivos
- tests/Simulation.Tests/Arquitectura/ForbiddenApiScanner.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenNumericFixtures.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenNumericApiTests.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenClockAndRandomTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Arquitectura/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-015-test-arquitectura-huecos-double-y-vectores.md; historia-006-test-arquitectura-azar-y-referencias.md (comparten el comprobador)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
