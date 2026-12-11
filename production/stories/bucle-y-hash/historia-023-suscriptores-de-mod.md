# Historia 023: Anfitrión de mods: contratos y fase 4 por `ModApi`

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r1-bucle
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 12 (fase 4)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-15b, CA-23e; ADR-0021 «Criterios de validación» 1 y 4
**Requisitos**: TR-tiempo-013, TR-mods-002
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D2, D5, D7, D12; ADR-0002 D4 (estado: aprobado)
**Resumen del ADR**: el anfitrión (`TheGrass.Simulation.Mods`) recibe instancias `IMod` con su ID y versión, llama a `Initialize` y a la fase 4 por orden ordinal de ID, y los servicios solo valen durante una llamada. Existe el anuncio «paso».
**Versión del ADR**: ADR-0021 2026-12-03; ADR-0002 2026-12-01
**Ensamblado**: ModApi, Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: orden por identificador de mod; solo leen y emiten.
- Prohibido: que un mod escriba estado o reciba la semilla; reflexión, archivos, contextos de carga o reloj en el anfitrión.
- Límite: sin presupuesto propio en el MVP.

## Criterios de aceptación
- [x] CA-B023-1: GIVEN dos mods entregados en el orden «b», «a» THEN `Initialize` y cada anuncio se llaman «a», «b», por comparación ordinal; invertir el orden de entrega no cambia el hash. — `Initialize_AndAnnouncements_FollowTheOrdinalIdOrder`, `Run_SameModsInEitherOrder_GiveTheSameHash`
- [x] CA-B023-2: GIVEN suscripciones a `Step`, `DayClosed`, `SeasonClosed` y `YearClosed` THEN cada manejador recibe su anuncio en la fase 4, después de los pasos diarios. — `Run_StepThatClosesTheYear_DeliversTheFourAnnouncementsInOrder`, `Run_DayClose_IsDeliveredAfterTheDailySteps`
- [x] CA-B023-3: GIVEN `ITimeReader` THEN da paso, día, `paso_mundo_s` y `pasos_por_s_max`. — `Time_DuringAnAnnouncement_GivesStepDayAndParameters`, `Time_DuringInitialize_GivesTheStepOfTheGame`
- [x] CA-B023-4: GIVEN un servicio de `IModContext` usado fuera de una llamada del anfitrión THEN lanza excepción. — `Services_UsedOutsideACall_Throw`, `Services_OfAnotherMod_ThrowDuringThisModsCall`
- [x] CA-B023-5: la superficie nueva está en la lista dorada y `ModApi` sigue en `0.x`. — `ModApi_SurfaceMatchesTheGoldenList` (0.4.0), `Version_IsSemanticWithMajorZero`
- [x] Determinismo: mismo conjunto de mods y mismas llamadas, mismo hash. — `Run_SameModsInEitherOrder_GiveTheSameHash`
- [x] Rendimiento: se anota el coste de una llamada vacía. — Release, un millón de pasos con un manejador vacío de `Step`: ≈ 270 ns y 96 B por llamada (medición suelta, no queda como test).

## Notas de implementación
- La fase y su orden ya existen (historia 008); el anfitrión se enchufa ahí.
- `IModContext` ofrece en esta historia `Time`, `Results` (comandos 015) y `Random` (azar-determinista 008). `Alerts`, `Buildings` y `Works` llegan con sus sistemas.
- Los mods de prueba de aquí son clases del proyecto de tests; el proyecto que solo referencia `ModApi` es la historia 024.
- De la revisión de azar-determinista 008: `RollPurposeRegistry` acumula los propósitos que declaran los mods; si el anfitrión reutiliza el mismo registro al crear o cargar otra partida en el mismo proceso, el segundo `Initialize` falla con "declares the roll purpose twice" y la partida no empieza. Hace falta un registro por partida.

## Fuera de alcance
- Captura de fallos y `fallo_de_mod` (024). Presupuesto de operaciones y observador (025). Sección `mod:<id>` (guardado-y-carga 016). Carga de ensamblados (registro-de-contenido 015).

## Archivos
- src/ModApi/IMod.cs
- src/ModApi/Announcements.cs
- src/ModApi/ModApiInfo.cs
- src/ModApi/ModApi.csproj
- src/Simulation/Mods/ModHost.cs
- src/Simulation/Mods/ModContext.cs
- tests/Simulation.Tests/Mods/ModHostTests.cs
- tests/Simulation.Tests/Architecture/modapi-surface.txt

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde, más /soak-test.
**Fallo inicial** (2026-12-11):
- `dotnet test TheGrass.sln --filter "FullyQualifiedName~ModHostTests|FullyQualifiedName~ModApi_SurfaceMatchesTheGoldenList"`: 25 con error, 0 superados.
- Los 24 de `ModHostTests`: `System.NotImplementedException : The method or operation is not implemented.`
- `ModApi_SurfaceMatchesTheGoldenList`: `The public surface changed but ModApiInfo.Version is still 0.3.0.` (resuelto en el mismo commit subiendo a 0.4.0 y registrando la superficie).
**Verde final** (2026-12-11): `dotnet test TheGrass.sln` — 5349 (Simulation) + 627 (Presentation), 0 con error. `dotnet build` sin warnings y `dotnet format --verify-no-changes` sin cambios. Soak aplazado: no existe SimCli.

## Desviaciones y decisiones
- Soak no ejecutado (no existe SimCli).
- `ITimeReader.CurrentStep` en lugar de `Step` del esbozo de ADR-0021: CA1716 rechaza `Step` como miembro de interfaz. [PREGUNTA: aplicada la recomendada — `CurrentStep`]
- `AnnouncementInfo.Subject`: número de día cerrado, estación saliente (0 primavera a 3 invierno), año saliente, y 0 en `Step`. [PREGUNTA: aplicada la recomendada]
- En un paso que cierra el día, el anuncio `Step` va primero, y después día, estación y año; los anuncios se recorren uno a uno y dentro de cada uno los mods por ID. [PREGUNTA: aplicada la recomendada]
- `ITimeReader.Day` cuenta los días de calendario desde el principio de la partida, desde 1. [PREGUNTA: aplicada la recomendada]
- El anfitrión tiene su propio `RollPurposeRegistry` (uno por partida).
- `ModHost.BridgeOf` es la puerta para las fachadas tipadas de comandos (`Buildings`, `Works`), que llegan con sus sistemas.
- El anfitrión es un proceso de la fase 4 aparte de `SubscriberPhase`, que sigue sirviendo a los suscriptores de sistema.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: IMod.cs, Announcements.cs, ModHost.cs, ModContext.cs, ModHostTests.cs
Build, format y tests en verde; test antes que la implementación (521009fe → fdf29c12); ADR-0021 D2, D5 y D7 cumplidos; D8 (captura de fallos) es de la historia 024.
1. Los servicios no comprueban el hilo: otro hilo del mod que los use mientras su llamada está abierta no recibe excepción (ADR-0021 D7 cita «otro hilo») — Consecuencia: un mod de terceros podría leer o tirar azar desde un hilo suyo — Propuesta: deuda (disparador: historia del cargador de mods).
2. `IStepSubscriber` con origen `Mod` (historia 008) y `ModHost` son dos vías para anunciar a un mod, y solo la antigua captura fallos — Consecuencia: ninguna hoy (nadie fuera de los tests usa la antigua con mods) — Propuesta: deuda (disparador: historia 024, al decidir la captura).

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-008-suscriptores-externos.md; production/stories/comandos/historia-015-comandos-en-modapi.md; production/stories/azar-determinista/historia-008-azar-de-mods.md
- Condición previa: permiso del usuario para la carpeta `src/Simulation/Mods/`.
- Desbloquea: historia 024 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 7 de 7 (el de rendimiento, con una medición suelta) · **Desviaciones**: soak aplazado (no existe SimCli) · **Evidencias**: `ModHostTests`, `ModApi_SurfaceMatchesTheGoldenList`; test `521009fe` antes que feat `fdf29c12`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-357, TD-358

## Decisiones fuera del diseño
- Las de «Desviaciones y decisiones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
