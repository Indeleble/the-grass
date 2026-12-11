# Historia 016: Gancho `IModSaveHook` y sección `mod:<id>`

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Lista — vertical slice (ADR-0021 D12)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/guardado-y-carga-016-gancho-de-estado-de-mod
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), regla 25; `partida/opciones-y-mods` (aprobada), reglas 18 y 20
**Pruebas**: ADR-0021 «Criterios de validación» 5
**Requisitos**: TR-mods-006, TR-guardado-012
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D8, D9; ADR-0012 (estado: aprobado), D4
**Resumen del ADR**: un mod con estado registra un `IModSaveHook`; su sección `mod:<id>` lleva versión del mod, `StateVersion` y los bytes de `Save`, que entran en el hash. `Load` que falla rechaza la carga; `Save` que falla cancela ese guardado.
**Versión del ADR**: ADR-0021 2026-12-03; ADR-0012 2026-12-02
**Ensamblado**: ModApi, Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el estado de un mod va solo por su gancho a su sección; `Save` pura y canónica.
- Prohibido: que un mod vea el archivo, la cabecera o las secciones de otros.
- Límite: —

## Criterios de aceptación
- [ ] CA-GUA016-1: GIVEN un mod de prueba con estado WHEN se guarda y se carga THEN el hash es el mismo y `Load` recibe la `StateVersion` guardada; un mod sin gancho no tiene sección.
- [ ] CA-GUA016-2: cambiar el estado del mod cambia el hash.
- [ ] CA-GUA016-3: GIVEN un `Load` que lanza (también por una versión posterior que no conoce) THEN la carga se rechaza y la partida en curso no cambia.
- [ ] CA-GUA016-4: GIVEN un `Save` que lanza THEN ese guardado se cancela, se informa y el anterior no se toca.
- [ ] CA-GUA016-5: al cargar, `Initialize` de todos los mods va antes que `Load`, por orden de ID.
- [ ] Determinismo: dos guardados del mismo estado dan los mismos bytes.
- [ ] Rendimiento: se anota el coste de `Save` en el hash.

## Notas de implementación
- `IModSaveHook` va en `src/ModApi/IMod.cs` junto a `IModSetup.RegisterSaveHook`.

## Fuera de alcance
- Mensajes de error (`partida/guardado`, Presentación). Carga de ensamblados.

## Archivos
- src/ModApi/IMod.cs
- src/Simulation/Mods/ModSaveSection.cs
- src/Simulation/Mods/ModHost.cs
- tests/TestMods/ProbeMods.cs
- tests/Simulation.Tests/Mods/ModSaveHookTests.cs
- tests/Simulation.Tests/Arquitectura/modapi-superficie.txt

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde, más /soak-test.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ModSaveHookTests"` → los 10 casos con `System.NotImplementedException` (`SaveSections` y `RegisterSaveHook` sin implementar).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-024-mods-de-prueba-y-fallo.md; production/stories/guardado-y-carga/historia-007-secciones-indice-y-pie.md; historia-014-mods-y-datos-al-cargar.md
- Desbloquea: production/stories/registro-de-contenido/historia-015-inspeccion-y-contexto-de-carga.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
