# Historia 024: Mods de prueba contra `ModApi` y `fallo_de_mod`

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r3-nucleo
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), reglas 17, 18, 20 y 21
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23e; ADR-0021 «Criterios de validación» 1, 2 (excepción) y 6
**Requisitos**: TR-mods-002, TR-mods-005
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D8, D12, D13
**Resumen del ADR**: toda llamada a un mod captura cualquier excepción; si falla se descartan sus comandos y avisos y el anfitrión emite `fallo_de_mod` (mod, día); la partida sigue y se le vuelve a llamar. El MVP lo prueba con mods compilados en la solución contra `ModApi` solo.
**Versión del ADR**: ADR-0021 2026-12-03
**Ensamblado**: Simulation (y el proyecto de mods de prueba)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: captura y descarte en toda llamada; `fallo_de_mod` lo emite el anfitrión.
- Prohibido: suspender un mod; depender del reloj; que un mod de prueba referencie otra cosa que `ModApi`.
- Límite: sin presupuesto propio en el MVP.

## Criterios de aceptación
- [x] CA-B024-1 (`TheTestMods_ReferenceOnlyModApiAndTheBaseLibrary`): GIVEN los mods de prueba THEN su proyecto solo referencia `TheGrass.ModApi` y la BCL, comprobado por test.
- [x] CA-B024-2 (`Run_AModEmitsAndThrows_DropsItsCommandsKeepsTheOthersAndTellsTheFailure`, `Run_AFailureOnTheSecondDay_TellsThatDay`): GIVEN un mod que emite por el traductor de comandos y lanza en un anuncio THEN los comandos de esa llamada se descartan, los de otros mods se aplican y se notifica el fallo con (mod, día).
- [x] CA-B024-3 (`Run_TheAnnouncementAfterAFailure_CallsTheModAsUsual`): GIVEN ese mod en el anuncio siguiente THEN se le llama con normalidad.
- [x] CA-B024-4 (`Initialize_AModThrows_DoesNotStartTheGameAndNamesTheMod`): GIVEN un mod cuyo `Initialize` lanza THEN la partida no empieza y el error nombra el mod.
- [x] Determinismo (`Run_WithAFailingMod_TwiceGivesTheSameHashInEveryStep`): dos ejecuciones con el mod que falla dan el mismo hash en cada paso.
- [x] Rendimiento (un `try` sin coste cuando nada falla; sin medida): sin impacto esperado cuando ningún mod falla.

## Notas de implementación
- La notificación sale por una interfaz interna del anfitrión (falsa en el test); la fila del aviso `fallo_de_mod` es de la épica de avisos (ADR-0022 D9). (confirmado por el usuario, 2026-12-05)
- El descarte de avisos retenidos llega con `IModAlerts` (épica de avisos).
- Sin fachada de comandos pública todavía (comandos 015): el caso de emisión usa el traductor interno.

## Fuera de alcance
- Presupuesto de operaciones (025). `Load` y `Save` de un mod (guardado-y-carga 016).

## Archivos
- tests/TestMods/TestMods.csproj
- tests/TestMods/ProbeMods.cs
- tests/Simulation.Tests/Simulation.Tests.csproj
- el archivo de la solución (alta del proyecto)
- src/Simulation/Mods/ModHost.cs
- tests/Simulation.Tests/Mods/ModFailureTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Desviaciones y decisiones
- La interfaz de aviso es `IModFailureSink` (pública, de `Simulation`) y es un parámetro obligatorio de `ModHostGame`.
- Un fallo en `Initialize` lanza `ModStartException`; se ha cambiado `Subscribe_AValueThatIsNotAnAnnouncement_Throws` para esperarla.
- Un fallo de un commit (`9a1c4b74`) corrige una cuenta mal hecha del test.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED · Archivos: `ModHost.cs`, `tests/TestMods/`, `ModFailureTests.cs`

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde, más /soak-test.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Tests.Mods.Mod"` → 6 con error y 37 en verde: la excepción del mod sale del paso (`InvalidOperationException : The test mod fails on this step.`) y `Initialize` lanza la excepción cruda en vez de `ModStartException`. CA-B024-1 nace en verde (caracteriza el proyecto nuevo).
**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Tests.Mods.Mod"` → 43 pasan, 0 fallan (con los de arquitectura, 487); `dotnet build TheGrass.sln` sin warnings; formato limpio. Soak aplazado (sin línea base).

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-023-suscriptores-de-mod.md
- Condición previa: permiso del usuario para el proyecto y la carpeta nuevos `tests/TestMods/`.
- Desbloquea: historia 025 de esta épica; production/stories/guardado-y-carga/historia-016-gancho-de-estado-de-mod.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
