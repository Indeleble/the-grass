# Historia 007: Fundadores (`crear_colono_inicial`)

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-ciclo-007
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), regla 24, requisito 14, caso 22
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-02
**Requisitos**: TR-ciclo-001, TR-ciclo-007
**ADR**: ADR-0003 — Comandos (estado: aprobado); ADR-0024 (estado: aprobado)
**Resumen del ADR**: los fundadores se escriben con comandos aplicados sin dar un paso, en orden de `CommandKey`; un rechazo hace fallar la creación entera.
**Versión del ADR**: ADR-0003 2026-11-30 · ADR-0024 2026-12-03
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la firma `crear_colono_inicial(edad)` (en inglés, el nombre lo da el glosario: p. ej. `settlers.create_founder`) no cambia ni elige sexo u orientación: los sortea este sistema por fundador y por clave; `contador_nacimiento` = −edad × 365,25.
- Prohibido: forzar sexo u orientación para equilibrar; parentesco o pareja entre fundadores.
- Límite: 12 fundadores; sin impacto de rendimiento.

## Criterios de aceptación
- [ ] CA-02: GIVEN un fundador de 30 años WHEN se crea THEN su `contador_nacimiento` es −10.957,5 días naturales (± 1e-9), no tiene padres ni pareja, está Vivo, su sexo y su orientación salen de las tiradas por clave `lifecycle.sex` y `lifecycle.orientation`, y su nombre, de la lista que le toca.
- [ ] GIVEN 12 fundadores creados WHEN se crean en cualquier orden de llamada THEN cada uno recibe ids consecutivos por el orden del comando y la misma ficha (caso 22: ninguno emparejado ni gestando).
- [ ] Un fundador con edad negativa se rechaza con `ArgumentOutOfRangeException`; el comando rechazado hace fallar la creación entera (ADR-0024).

## Notas de implementación
- El orquestador de creación (ADR-0024, épica estado-de-la-partida 008) llama a este comando; esta historia solo ofrece el comando y su manejador.
- Origen y secuencia del comando declarados como en las demás (TR-ciclo-007).

## Fuera de alcance
- Número y edades de los fundadores (inicio y fin); colocación en el campamento (transporte).

## Archivos
- src/Simulation/Settlers/Lifecycle/CreateFounderCommand.cs
- src/Simulation/Settlers/Lifecycle/CreateFounderHandler.cs
- tests/Simulation.Tests/Settlers/Lifecycle/CreateFounderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde; /soak-test si cambia la simulación (sin SimCli: desviación anotada).
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~CreateFounderTests"` → 11 de 11 fallan con las firmas vacías:
- 10 con `System.NotImplementedException` (`CreateFounderCommand.Declaration` o `CreateFounderHandler`).
- `CreateFounder_NegativeAge_CannotEvenBeBuilt`: `Assert.Throws() Failure: No exception was thrown / Expected: typeof(System.ArgumentOutOfRangeException)`.

**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 004, 005, 006; `production/stories/comandos/` (001 a 005)
- Desbloquea: `production/stories/estado-de-la-partida/historia-008-*.md` (orquestador); 009 en adelante

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
