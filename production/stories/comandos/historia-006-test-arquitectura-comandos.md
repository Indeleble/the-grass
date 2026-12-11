# Historia 006: El test de arquitectura vigila los comandos

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r2-mods
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 12 (cada proceso escribe solo su estado); criterios de ADR-0003 («Criterios de validación», 1)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23e2
**Requisitos**: TR-trazado-006, TR-mods-002 (parcial)
**ADR**: ADR-0003 — Comandos (estado: aprobado), D1, D6
**Resumen del ADR**: ningún tipo fuera de un manejador recibe una interfaz de escritura de otro dueño; ningún comando tiene campos mutables, `float` ni referencias.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation (solo tests)
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: test de arquitectura: interfaces de escritura solo en manejadores; comandos sin mutables, `float` ni referencias.
- Prohibido: `float`, referencias a objetos, tiradas ni reloj real dentro de un comando.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-C006-1: GIVEN comandos de ejemplo con un campo mutable, un `float`, un `double` en una cantidad, una referencia a clase o un método de negocio THEN el comprobador los señala por nombre; GIVEN `Simulation` THEN ningún comando falla. `ImmutableArray<T>` de structs válidos y `string` no se admiten salvo el primero. (confirmado por el usuario, 2026-12-05: sin `string` en comandos (referencias por ID entero) y `double` permitido solo si no es una cantidad, con lista nominal vacía)
- [ ] CA-C006-2: GIVEN un tipo de ejemplo que no es manejador y recibe por constructor una interfaz marcada de escritura THEN el test falla nombrándolo; GIVEN `Simulation` THEN pasa.
- [ ] CA-C006-3: GIVEN los tipos registrados en la etapa `Terrain` THEN coinciden con la lista fija del test (hoy vacía; los sistemas la amplían).
- [ ] Rendimiento: sin impacto esperado — solo tests.

## Notas de implementación
- De la revisión de la 001 (2026-12-05): `CommandTypeRegistry` no permite recorrer los tipos registrados; CA-C006-3 lo necesita, así que habrá que añadirlo aquí (un archivo más) o la comprobación no verá lo registrado.
- Se amplía la infraestructura de `tests/Simulation.Tests/Arquitectura/` (épica numeros-exactos, historias 005 y 006); no se duplica el escáner.

- Saltada en la sesión r1-bucle (2026-12-11), sin empezar: CA-C006-3 exige poder recorrer `CommandTypeRegistry` (`src/Simulation/Commands/CommandTypeRegistry.cs`), fuera de lo reclamado por la sesión. Además, el reclamo de los tests apuntaba a `tests/Simulation.Tests/Arquitectura/CommandRules*`, y la carpeta que existe es `tests/Simulation.Tests/Architecture/`. Al repartirla de nuevo hay que reclamar `src/Simulation/Commands/CommandTypeRegistry.cs` y `tests/Simulation.Tests/Architecture/CommandRules*`.

## Fuera de alcance
- `ITerrainEditor` y evaluadores: épicas de rejilla y geometría.

## Archivos
- tests/Simulation.Tests/Arquitectura/CommandRulesScanner.cs
- tests/Simulation.Tests/Arquitectura/CommandRulesFixtures.cs
- tests/Simulation.Tests/Arquitectura/CommandRulesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Arquitectura/`, escrito antes que el comprobador y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~CommandRulesTests"` → `Con error: 21, Superado: 0, Total: 21`. Todos por `System.NotImplementedException`: en las firmas vacías de `CommandRulesScanner` y en `CommandTypeRegistry.get_Registrations`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/comandos/historia-005-atomicidad-entre-duenos.md; production/stories/numeros-exactos/historia-006-test-arquitectura-azar-y-referencias.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
