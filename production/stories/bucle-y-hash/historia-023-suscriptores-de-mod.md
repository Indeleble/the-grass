# Historia 023: Anfitrión de mods: contratos y fase 4 por `ModApi`

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: En curso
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
- [ ] CA-B023-1: GIVEN dos mods entregados en el orden «b», «a» THEN `Initialize` y cada anuncio se llaman «a», «b», por comparación ordinal; invertir el orden de entrega no cambia el hash.
- [ ] CA-B023-2: GIVEN suscripciones a `Step`, `DayClosed`, `SeasonClosed` y `YearClosed` THEN cada manejador recibe su anuncio en la fase 4, después de los pasos diarios.
- [ ] CA-B023-3: GIVEN `ITimeReader` THEN da paso, día, `paso_mundo_s` y `pasos_por_s_max`.
- [ ] CA-B023-4: GIVEN un servicio de `IModContext` usado fuera de una llamada del anfitrión THEN lanza excepción.
- [ ] CA-B023-5: la superficie nueva está en la lista dorada y `ModApi` sigue en `0.x`.
- [ ] Determinismo: mismo conjunto de mods y mismas llamadas, mismo hash.
- [ ] Rendimiento: se anota el coste de una llamada vacía.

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
- src/Simulation/Mods/ModHost.cs
- src/Simulation/Mods/ModContext.cs
- tests/Simulation.Tests/Mods/ModHostTests.cs
- tests/Simulation.Tests/Arquitectura/modapi-superficie.txt

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde, más /soak-test.
**Fallo inicial** (2026-12-11):
- `dotnet test TheGrass.sln --filter "FullyQualifiedName~ModHostTests|FullyQualifiedName~ModApi_SurfaceMatchesTheGoldenList"`: 25 con error, 0 superados.
- Los 24 de `ModHostTests`: `System.NotImplementedException : The method or operation is not implemented.`
- `ModApi_SurfaceMatchesTheGoldenList`: `The public surface changed but ModApiInfo.Version is still 0.3.0.` (resuelto en el mismo commit subiendo a 0.4.0 y registrando la superficie).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-008-suscriptores-externos.md; production/stories/comandos/historia-015-comandos-en-modapi.md; production/stories/azar-determinista/historia-008-azar-de-mods.md
- Condición previa: permiso del usuario para la carpeta `src/Simulation/Mods/`.
- Desbloquea: historia 024 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
