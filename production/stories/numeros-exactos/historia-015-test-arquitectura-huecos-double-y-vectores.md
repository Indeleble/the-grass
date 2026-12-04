# Historia 015: El test de arquitectura tapa las otras puertas a las matemáticas no deterministas

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/numeros-exactos-015-test-arquitectura-huecos-double-y-vectores
> **Versión del manifiesto**: 2026-12-04b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), sección «Pendiente de arquitectura»; criterios de ADR-0004 (D5, D6, pauta «Test de arquitectura»)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-35b (comparación exacta, no en coma flotante)
**Requisitos**: TR-determinismo-003
**ADR**: ADR-0004 — Cantidades exactas y números deterministas (estado: aprobado)
**Resumen del ADR**: las funciones trascendentes y la FMA del sistema no son reproducibles entre equipos; el código usa `DetMath`. El ADR nombra `System.Math` y `MathF`; esta historia cubre las demás vías a las mismas operaciones (decisión del usuario, 2026-12-04, a partir de las sugerencias 1 y 2 de la revisión de la historia 005).
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation y ModApi (solo el test)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: test sin `float`, `MathF`, miembros prohibidos de `System.Math`, intrínsecos ni `Vector<T>` (metadatos e IL), con la única lista cerrada del caudal.
- Prohibido: ampliar la lista de exención sin decisión del usuario.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-N015-1: GIVEN tipos de prueba que llaman a `double.Exp`, `double.Log`, `double.Sin`, `double.Pow` y `double.FusedMultiplyAdd` y a un miembro de cada familia restante de la lista de «Notas de implementación» WHEN el comprobador los analiza THEN detecta cada uno y nombra el tipo y el miembro.
- [ ] CA-N015-2: GIVEN un método genérico que llama a una función prohibida a través de una interfaz de `System.Numerics` (por ejemplo `T.Exp` con `T : IExponentialFunctions<T>`) THEN se detecta.
- [ ] CA-N015-3: GIVEN llamadas a `Math.SinCos`, `Math.Asinh`, `Math.Acosh`, `Math.Atanh`, `Math.ReciprocalEstimate` y `Math.ReciprocalSqrtEstimate` THEN se detectan.
- [ ] CA-N015-4: GIVEN un campo, un parámetro o una variable local de tipo `System.Numerics.Vector2`, `Vector3`, `Vector4`, `Quaternion`, `Plane`, `Matrix3x2` o `Matrix4x4` THEN se detecta cada uno.
- [ ] CA-N015-5: GIVEN llamadas a `double.Sqrt`, `Abs`, `Floor`, `Round` y `ScaleB`, y usos de `System.Numerics.BigInteger` THEN no se marcan.
- [ ] CA-N015-6: GIVEN `TheGrass.Simulation` y `TheGrass.ModApi` THEN no hay ningún hallazgo, y la lista de exención sigue vacía.
- [ ] Rendimiento: sin impacto esperado — solo tests.

## Notas de implementación
- Se amplía el comprobador de la historia 005; sin dependencias nuevas.
- Miembros prohibidos en `System.Double` y en las interfaces de `System.Numerics` que los declaran: `Exp`, `ExpM1`, `Exp2`, `Exp2M1`, `Exp10`, `Exp10M1`, `Log`, `LogP1`, `Log2`, `Log2P1`, `Log10`, `Log10P1`, `Pow`, `Sin`, `Cos`, `Tan`, `SinCos`, `SinPi`, `CosPi`, `TanPi`, `SinCosPi`, `Asin`, `Acos`, `Atan`, `Atan2`, `AsinPi`, `AcosPi`, `AtanPi`, `Atan2Pi`, `Sinh`, `Cosh`, `Tanh`, `Asinh`, `Acosh`, `Atanh`, `Cbrt`, `Hypot`, `RootN`, `FusedMultiplyAdd`, `ReciprocalEstimate`, `ReciprocalSqrtEstimate`.
- Si algún miembro de la lista no existe en la versión de .NET del proyecto, se omite y se dice en el informe.
- El almacén exento del caudal no admite ninguno de estos miembros ni tipos.

## Fuera de alcance
- Historia 006: azar, reloj y referencias entre ensamblados.
- Restricciones de genéricos, argumentos de atributos y nombres obsoletos en la lista de exención (sugerencias 3 y 4 de la historia 005).
- Qué cuenta como «almacenamiento» al guardar o calcular el hash del caudal (épica del agua).
- Cambiar ADR-0004 o el manifiesto.

## Archivos
- tests/Simulation.Tests/Arquitectura/ForbiddenApiScanner.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenNumericFixtures.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenNumericApiTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Arquitectura/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-005-test-arquitectura-numeros.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
