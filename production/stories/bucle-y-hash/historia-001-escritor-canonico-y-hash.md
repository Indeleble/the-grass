# Historia 001: Escritor canónico y hash por sistema

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-bucle-001
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04 (/dev-story, sesión sin ventana dev-bucle-001)

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 10 (mismo resultado)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-13, CA-20 (el hash que comparan)
**Requisitos**: TR-determinismo-006
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D11; ADR-0004 D10; ADR-0005 (xxHash64)
**Resumen del ADR**: enteros little-endian de ancho fijo, `double` por sus bits (NaN e infinito son error), textos como longitud y UTF-8, colecciones con su número delante; xxHash64 por sistema y total en orden ordinal del identificador.
**Versión del ADR**: ADR-0002 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo sistema con estado implementa `IHashableState` con test de doble ejecución; sistemas por ID ordinal; escritor canónico; xxHash64 por sistema y total.
- Prohibido: recorrer `Dictionary`/`HashSet` sin ordenar; meter presentación en el hash; `float`, relojes, azar con estado, `System.HashCode` y `string.GetHashCode` (tampoco vía `StringComparer` o `EqualityComparer<string>`), según el test de arquitectura (nota 2026-12-04 de ADR-0004).
- Límite: sin presupuesto propio; se anota el coste por MB.

## Criterios de aceptación
- [ ] CA-B001-1: GIVEN una secuencia fija con `long`, `int`, `byte`, `bool`, `Int128`, `double` (incluido −0), texto y recuento THEN los bytes y el xxHash64 coinciden con vectores dorados; −0 y 0 dan hashes distintos.
- [ ] CA-B001-2: GIVEN sistemas falsos registrados en distinto orden THEN el hash total combina (identificador, hash) en orden ordinal y es el mismo; cambiar un valor de un sistema cambia su hash y el total, y no el de los demás.
- [ ] CA-B001-3 (tipos y parseo): NaN o infinito → `ArgumentException`; texto `null` → `ArgumentNullException`; recuento negativo → `ArgumentOutOfRangeException`; identificador de sistema repetido o vacío → `InvalidOperationException` / `ArgumentException`; texto vacío válido (longitud 0). `Int128` se escribe como dos `long`, primero el bajo; la longitud del texto es un `int32` de bytes. `[PREGUNTA: aplicada la recomendada: excepciones, orden de las mitades y ancho de la longitud]`
- [ ] Determinismo: independiente de la cultura y del orden de bytes de la máquina.

## Notas de implementación
- Namespace `TheGrass.Simulation.Hashing` para el escritor; `IHashableState` según las firmas de ADR-0002. Reutiliza el xxHash64 de la épica azar-determinista (si hace falta, por bloques).

## Fuera de alcance
- Historia 011: cuándo se calcula. El lector canónico: comandos, historia 013.

## Archivos
- src/Simulation/Hashing/ICanonicalWriter.cs
- src/Simulation/Hashing/CanonicalWriter.cs
- src/Simulation/Hashing/IHashableState.cs
- src/Simulation/Hashing/StateHasher.cs
- tests/Simulation.Tests/Hashing/CanonicalWriterTests.cs
- tests/Simulation.Tests/Hashing/StateHasherTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Hashing/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Simulation.Tests.Hashing"`, con solo las firmas (`CanonicalWriterTests`, `StateHasherTests`):
```
System.NotImplementedException : The method or operation is not implemented.
Con error! - Con error: 32, Superado: 0, Omitido: 0, Total: 32
```
En los tests que esperan otra excepción: `Actual: typeof(System.NotImplementedException)`.
**Verde final** (lo rellena /dev-story):

## Desviaciones
- `/soak-test` aplazado hasta que exista SimCli (decisión del usuario, 2026-12-04).
- Manifiesto actualizado de 2026-12-03c a 2026-12-04c (opción (a)): las reglas de hash no cambian; solo se precisa «Prohibido». Criterios y alcance, sin cambios.
- Implementada por la propia sesión, sin subagente (regla de ahorro de tokens de las sesiones en paralelo).

## Dependencias
- Depende de: production/stories/azar-determinista/historia-001-hash-estable.md
- Condición previa (permiso del usuario, concedido el 2026-12-04): crear las carpetas nuevas `src/Simulation/Hashing/` y `tests/Simulation.Tests/Hashing/`.
- Desbloquea: production/stories/comandos/historia-012-huella-de-confirmacion.md y historia-013-codecs-y-hash-de-la-cola.md; historia 011 de esta épica; épica entidades

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
