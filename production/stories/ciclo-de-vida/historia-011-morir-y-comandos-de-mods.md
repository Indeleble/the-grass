# Historia 011: Muerte desde mods y comandos prohibidos

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/ciclo-de-vida-011-morir-y-comandos-de-mods
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), reglas 8 y 17, «Para los modders»
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-62, CA-89
**Requisitos**: TR-ciclo-007
**ADR**: ADR-0021 — ModApi y mods (estado: aprobado), D1, D2; ADR-0003 (estado: aprobado)
**Resumen del ADR**: un mod solo envía comandos por `TheGrass.ModApi`; toda llamada pasa por el anfitrión; el estado lo cambia únicamente su dueño.
**Versión del ADR**: ADR-0021 2026-12-03 · ADR-0003 2026-11-30
**Ensamblado**: ModApi, Simulation
**APIs de Godot**: Ninguna (solo Simulation y ModApi)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: los mods de código solo referencian `TheGrass.ModApi`; un mod emite `die(settler, mod_cause)` con una causa nueva; el estado Fallecido solo lo cambia este sistema.
- Prohibido: que el jugador o un mod fije o cambie sexo, orientación, nombre o pareja; que un mod escriba la ficha.
- Límite: sin impacto de rendimiento.

## Criterios de aceptación
- [ ] CA-62: GIVEN un mod de código que emite `die(settler, mod_cause)` por `TheGrass.ModApi` WHEN se aplica THEN el colono muere con esa causa; el mod no puede escribir el estado directamente.
- [ ] CA-89: GIVEN la lista de comandos del jugador y de `ModApi` WHEN se revisa THEN ninguno fija ni cambia el sexo, la orientación, el nombre ni la pareja de un colono (test sobre el registro de comandos).
- [ ] La causa de un mod es un ID de texto en inglés con prefijo del mod; una causa mal formada se rechaza con `ArgumentException`.

## Notas de implementación
- Ocupa la fachada de comandos de `ModApi` que crea comandos 015; si esa fachada no cubre `die`, esta historia añade el tipo sin cambiar el contrato público versionado (si hace falta cambiarlo, se para y se consulta).
- La causa nueva entra en el catálogo de causas (datos) sin texto; el texto de causa se publica como clave y parámetros (023).
- **Actualización 2026-12-08** (muerte solo por causas explícitas): hoy `DeathCauses` es una lista cerrada con códigos fijos y `DieCommand` solo admite el origen `System`. La causa de un mod se **guarda por su ID de texto** (no por un código fijo), y la declaración de `DieCommand` debe admitir el origen `Mod`; esto toca `src/Simulation/Settlers/Lifecycle/DieCommand.cs` (y la ficha, si guarda la causa): comprobar el tope de archivos al empezar. Un mod puede matar a un colono de menos de 30 años (CA-99, parte de mods: probarlo con un colono de 20). La causa `risk` ya no existe: es `natural_causes` (028).
- **Saltada en la sesión r2-mods (2026-12-11), sin empezar.** CA-62 exige que el mod envíe `die` por `TheGrass.ModApi`, y no hay ninguna fachada ni forma de llegar a una: los servicios del mod salen de `src/Simulation/Mods/ModContext.cs`, fuera de lo reclamado. Además, completa pasa de 6 archivos. Los que necesita: `src/ModApi/` (fachada nueva, `IMod.cs` por el miembro de `IModContext`, `ModApiInfo.cs`; un miembro nuevo en una interfaz que implementa el juego es MENOR, ADR-0021 D6); `src/Simulation/Mods/ModContext.cs`; en `Settlers/Lifecycle/`, la implementación de la fachada, el catálogo de causas, `DieCommand.cs`, `DieHandler.cs`, `SettlerTable.cs`, `LifecycleStateCodec.cs` y `SettlerPublication.cs` (hoy los dos últimos traducen código a ID con la lista cerrada `DeathCauses.IdOf`). Antes de repartirla otra vez: dividirla (catálogo de causas por partida; fachada de mod) o aprobar el exceso. La ruta `src/ModApi/Commands/` crearía una carpeta nueva: usar `src/ModApi/`.

## Fuera de alcance
- Salud real (`riesgo_extra_anual`); mods de datos de ciclo de vida (024, CA-90).

## Archivos
- src/ModApi/Commands/ModDieCommand.cs
- src/Simulation/Settlers/Lifecycle/DieCauseCatalogue.cs
- tests/Simulation.Tests/Settlers/Lifecycle/ModDieTests.cs
- tests/Simulation.Tests/Settlers/Lifecycle/ForbiddenCommandsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 009; `production/stories/comandos/historia-015-comandos-en-modapi.md`, `production/stories/bucle-y-hash/historia-023-suscriptores-de-mod.md`
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
