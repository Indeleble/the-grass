# Historia 017: Aplicar el nacimiento

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha (sin soak)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/ciclo-de-vida-017-aplicar-nacimiento
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: 2026-12-09

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), regla 16 (aplicación), casos 4 y 9, requisitos 5, 6, 14 y 19
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-32, CA-33, CA-34, CA-36, CA-80, CA-81 (la parte de este sistema)
**Requisitos**: TR-ciclo-007, TR-ciclo-001
**ADR**: ADR-0003 — Comandos (estado: aprobado); ADR-0006 (estado: aprobado)
**Resumen del ADR**: el comando se aplica en la fase 1 con validación atómica; un rechazo no cambia el estado; ids nuevos de la tabla propia, nunca reutilizados.
**Versión del ADR**: ADR-0003 2026-11-30 · ADR-0006 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: en la fase 1 las muertes se aplican **antes** que los nacimientos; el hijo recibe el siguiente id libre (en orden de las parejas), sexo y orientación por clave (005), nombre, los dos padres, el hogar de los padres y los niveles de necesidades en `initial_level` (100); atributos calcula los innatos en la misma fase 1, antes de cualquier lectura; comandos a transporte para colocarlo.
- Prohibido: crear al hijo si la gestante está muerta o la pareja disuelta (se rechaza sin aviso); reservar plaza.
- Límite: sin impacto de rendimiento.

## Criterios de aceptación
- [x] CA-32 y CA-33: GIVEN `give_birth` emitido en el paso k WHEN se aplica en la fase 1 del k + 1 THEN existe un colono con el siguiente id libre, su sexo y orientación por clave, un nombre de la lista que le toca, sus dos padres, el hogar de sus padres y los niveles en 100; su edad es 0 y su capacidad laboral 0; los innatos están calculados antes de leerlo.
- [x] CA-34: GIVEN dos nacimientos el mismo día en parejas 3-4 y 5-6 THEN reciben ids consecutivos en el orden de las parejas, con independencia del orden de entrada.
- [x] CA-36 y CA-80: GIVEN `give_birth` emitido y la gestante muerta o la pareja disuelta antes de aplicarse THEN se rechaza y no nace nadie, sin aviso; con una muerte por privación en la misma fase 1, las muertes van antes y el `give_birth` de una gestante muerta se rechaza; si tras las muertes no queda ningún Vivo, la colonia se extingue aunque hubiera un nacimiento pendiente (C17).
- [x] CA-81 (parte de este sistema): GIVEN una pareja que concibe con una plaza libre WHEN otra pareja la ocupa durante la gestación y nace el hijo THEN este sistema no ha reservado plaza (solo comprobó al concebir). *Cumplido por construcción: el handler no depende de `IHomeCapacity` ni reserva plaza; sin test aparte.*

## Notas de implementación
- Los avisos a atributos y necesidades y el comando de colocación a transporte salen por puertos de eventos mínimos con dobles; los adaptadores reales son de sus épicas.
- El sitio de la prioridad del hijo para la plaza (requisito 10) es de necesidades.
- Decidido por el usuario (2026-12-09): «pareja disuelta» NO significa «padre muerto» (CA-35 exige que ese hijo nazca). El nacimiento se rechaza solo si la madre no vive o falta la ficha de algún padre; no se mira la pareja actual.
- Decidido por el usuario (2026-12-09): las muertes van antes que los nacimientos con una **tercera etapa de la cola, `Births`**, tras `General` (nota posterior en ADR-0003; TD-272). La implementa la historia comandos 016; este handler aplica `give_birth` ya con todas las muertes del paso hechas.

## Fuera de alcance
- Historia 023: publicar el hijo. Atributos: los innatos.

## Archivos
- src/Simulation/Settlers/Lifecycle/GiveBirthHandler.cs
- src/Simulation/Settlers/Lifecycle/IBirthSubscribers.cs
- tests/Simulation.Tests/Settlers/Lifecycle/GiveBirthHandlerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde; /soak-test si cambia la simulación (sin SimCli: desviación anotada).
**Fallo inicial** (commit 6cd31b08): con el esqueleto, 8 de 11 tests fallan (`There is no settler 3`, `Assert.Single() ... collection was empty`, razón de rechazo 0 en vez de 1); los 3 que pasan son rechazos y la declaración.
**Verde final** (commit 560de6c0): 11/11 en `GiveBirthHandlerTests`; `dotnet test TheGrass.sln` 4027 en verde; `dotnet format --verify-no-changes` limpio. Sin soak (sin SimCli: desviación anotada).
**Autorrevisión** (/revisar-codigo, de la misma sesión que implementó, sin contexto limpio; sin subagentes): handler de 2 métodos cortos, sin números de diseño, sin Godot, sin lectura de la pareja; CA-81 se cumple por construcción (el handler no depende de `IHomeCapacity`). Sin hallazgos. Veredicto: APPROVED.
**Decidido (2026-12-09)**: un solo puerto `IBirthSubscribers.ChildBorn(hijo, madre, padre)` sirve a atributos, necesidades y transporte; si sus épicas lo prefieren separado, se divide al implementar las historias 023 a 025.
**Gestación**: la cierra `BirthEmitter` al emitir (016); el handler no llama a `RecordBirth`.
**Pendiente de cableado**: registrar `GiveBirthCommand` y `GiveBirthHandler` en el cableado real del juego (aún no existe) lo cubre TD-273 (junto con bucle-y-hash 009). Sin sugerencias nuevas para deuda.

## Dependencias
- Depende de: 005, 009, 016, comandos 016 (etapa `Births`)
- Desbloquea: 023, 024, 025

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. *Aplazado: no existe SimCli (desviación aceptada por el usuario).*
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. *No aplica: no cambia lo visible.*
- [x] /revisar-codigo aprobado.
