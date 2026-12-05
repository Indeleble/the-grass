# Historia 001: Tipos de comando, registro y validación de forma

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-comandos-001
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 8 y 10; criterios de ADR-0003 (D1, D2 a, D10)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-15e (aquí solo la forma y los orígenes)
**Requisitos**: TR-trazado-006, TR-mods-002 (parcial: la superficie es de ADR-0021)
**ADR**: ADR-0003 — Comandos (estado: aprobado); ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: el comando es un `readonly record struct` inmutable sin lógica; la forma se valida al emitir sin leer estado; los tipos se registran al arrancar con ID de texto y versión, y el registro se cierra antes del primer paso.
**Versión del ADR**: ADR-0003 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: comando = `readonly record struct` inmutable sin lógica, en el namespace de su dueño, con `ICommand<TOwner>`, ID de texto, versión y códec; validar forma al emitir.
- Prohibido: `float`, referencias a objetos, tiradas ni reloj real dentro de un comando.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-C001-1 (registro): GIVEN un registro abierto WHEN se registra un tipo con ID de texto, versión y orígenes permitidos THEN se consulta por tipo y por ID; GIVEN un ID repetido, un tipo C# repetido o el registro ya cerrado THEN `InvalidOperationException` que nombra el ID.
- [x] CA-C001-2 (forma): GIVEN un tipo no registrado, un origen no autorizado, un ID de contenido inexistente o un campo fuera del rango del propio comando WHEN se comprueba la forma THEN `ArgumentException` que nombra el tipo y el motivo, y nada se encola; GIVEN un comando correcto THEN se acepta sin leer ningún estado.
- [x] CA-C001-3 (tipos de valor y parseo): ID de comando admitido: `<sistema>.<nombre>`, minúsculas ASCII, dígitos y `_` (`recursos.traspaso`, `suelo.aplicar_enmienda`); rechazados con `ArgumentException`: `""`, `Recursos.traspaso`, `recursos`, `recursos.tras paso`, `recursos.añadir`; versión < 1 → `ArgumentOutOfRangeException`. `default(CommandOrigin)` = jugador, `default(EmitterId)` = índice 0, `default(ReasonCode)` = id 0 = «sin motivo». (Excepciones, formato del ID y significado de los `default`, que ADR-0003 no fija: decididos por el usuario, 2026-12-05.)
- [x] Rendimiento: sin impacto esperado — registro solo al arrancar.

Cobertura (`CommandTypeRegistryTests`): CA-C001-1 — `Register_OpenRegistry_*`, `Register_Repeated*`, `Register_ClosedRegistry_*`; CA-C001-2 — `CheckShape_*`; CA-C001-3 — `Register_WellFormedTextId_*`, `Register_MalformedTextId_*`, `Register_VersionBelowOne_*`, `Defaults_*`. «Nada se encola»: la cola es de la historia 003; aquí la comprobación lanza antes de que haya nada que encolar.

## Notas de implementación
- Namespace `TheGrass.Simulation.Commands`. Marcador `ICommand<TOwner>`; el registro guarda ID, versión, orígenes, etapa (`Terrain`/`General`) y la comprobación de forma de cada tipo.
- La comprobación de forma la aporta quien registra: es una función sin acceso al estado. Un fallo es un error de programación del emisor. La comprobación de forma se pasa al registrar el tipo (decidido por el usuario, 2026-12-05).
- La existencia de IDs de contenido se comprueba contra el registro de contenido (ADR-0007); en memoria son enteros.
- Sin concretos de ningún sistema: los tests usan comandos falsos.

## Fuera de alcance
- Historia 002: clave de orden. Historia 003: cola. Historia 013: códecs. Historia 015: superficie en `ModApi`.

## Archivos
- src/Simulation/Commands/ICommand.cs
- src/Simulation/Commands/CommandOrigin.cs
- src/Simulation/Commands/CommandTypeRegistry.cs
- tests/Simulation.Tests/Commands/CommandTypeRegistryTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Simulation.Tests.Commands" --logger "console;verbosity=minimal"`, solo con firmas:
```
System.NotImplementedException : The method or operation is not implemented.
  at TheGrass.Simulation.Commands.CommandTypeRegistry.Register[TCommand,TOwner](...)
Assert.Throws() Failure: Exception type was not an exact match
  Expected: typeof(System.ArgumentOutOfRangeException)  Actual: typeof(System.NotImplementedException)
Con error: 35, Superado: 1, Omitido: 0, Total: 36
```
Fallan los tests de registro, forma y parseo. El superado es `Defaults_MeanPlayerFirstEmitterAndNoReason`: el significado de los `default` es la propia declaración de los tipos, necesaria para compilar.
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"`: 1717 pasan, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` sin cambios.
Añadido en la revisión (test `d12aeea` antes que `020ca8f`): `Register_WithoutOrigins_FailsNamingTheId` falló con `Assert.Throws() Failure: No exception was thrown` (2 casos).
**Revisión** (/revisar-codigo, 2026-12-05, en la misma sesión): APPROVED WITH SUGGESTIONS, sin cambios obligatorios.

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario): desviación aceptada.
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-04c; las reglas de comandos no cambian.
- `/story-readiness` no se ha ejecutado sobre esta historia.
- Implementada en la propia sesión, sin subagentes (ahorro de tokens).

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-001-ratio-exacto.md; production/stories/registro-de-contenido/historia-001-registro-por-id.md
- Condición previa (permiso del usuario, concedido el 2026-12-05): crear las carpetas nuevas `src/Simulation/Commands/` y `tests/Simulation.Tests/Commands/`.
- Desbloquea: historias 002, 006 y 010 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No ejecutado: no existe SimCli; desviación aceptada.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia nada visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Veredicto**: COMPLETE WITH NOTES
**Desviaciones**: soak no ejecutado (no existe SimCli), aceptada por el usuario; `/story-readiness` no ejecutado, aceptado; las de la sección «Desviaciones».
**Evidencias**: al cerrar, `dotnet build` sin warnings, `dotnet test tests/Simulation.Tests` 1717 de 1717, `dotnet format --verify-no-changes` sin cambios; tests en `CommandTypeRegistryTests`; `c028a61` antes que `d31d3d0` y `d12aeea` antes que `020ca8f`.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios · **Captura revisada por**: N/A
**Sugerencias de la revisión**: `IContentTable` sin `Count`/`Contains`, a deuda técnica; recorrer los tipos registrados, como nota en la historia 006 (ambas las anota la sesión principal); la tercera, descartada.

## Decisiones fuera del diseño
Todas se quedan (decisión del usuario, 2026-12-05).
- Un tipo sin orígenes permitidos no se registra (`ArgumentException`) (`CommandTypeRegistry.cs`).
- Consultar un tipo o ID no registrado lanza `KeyNotFoundException` (`CommandTypeRegistry.cs`).
- Las excepciones, el formato del ID `<sistema>.<nombre>` y el significado de los `default` son los de CA-C001-3 (`CommandTypeRegistry.cs`, `CommandOrigin.cs`).
- La comprobación de forma se pasa al registrar el tipo; `CommandShapeCheck<TCommand>` recibe solo el comando y devuelve el motivo, o null (`CommandTypeRegistry.cs`).
- `CheckShape` devuelve el registro del tipo; comprueba el origen antes que los campos (`CommandTypeRegistry.cs`).
- `Register<TCommand, TOwner>` exige `ICommand<TOwner>` en compilación y guarda el dueño (`CommandTypeRegistry.cs`).
- `ApplyStage`, `EmitterId` y `ReasonCode` viven en `CommandOrigin.cs`; `ReasonCode.None` es el `default`.
- `Close()` repetido no hace nada (`CommandTypeRegistry.cs`).
