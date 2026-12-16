# Historia 016: Guardado del agua

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r105-agua
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: ninguna nueva (`src/Simulation/Water/` ya existe).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 17
**Pruebas**: `pruebas.md` (en borrador), CA-22d
**Requisitos**: TR-agua-008
**ADR**: ADR-0012 — Guardado y carga (aprobado), D2, D4; ADR-0001 D16
**Resumen del ADR**: se guarda en una frontera de paso el estado completo del solver (lámina y caudales), los resúmenes pendientes y las entradas acumuladas.
**Versión del ADR**: ADR-0012 2026-12-02; ADR-0001 2026-11-29 (con sus notas)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ISavableState`; escritor canónico.
- Prohibido: llamar al solver de GPU desde el hilo de simulación.
- Límite: sin impacto esperado.
**Comprobado en el código (2026-12-13)**: `WaterStateHashing` (`IHashableState`, `SystemId` = `water`) ya escribe, desde `WaterSimulation.Export()`, paso, lámina, caudales, restos por cara, los R resúmenes, los restos de `RiverInflow` y `RiverBoundary` (los dos tienen `Restore`), las peticiones sin cerrar (`WaterRequests`, en `WaterProcesses.cs`) y la lámina pedida (`WaterPublication`). `WaterSimulation` solo admite una instantánea en el constructor. `SessionStates.RequireSavable` rechaza el estado hasta que sea `ISavableState`.

## Criterios de aceptación
- [x] CA-22d: guardar a mitad, cargar y continuar da el mismo hash que sin guardar.
- [x] La sección guarda lámina, caudales por sus bits, R resúmenes pendientes, láminas pedidas pendientes y peticiones sin respuesta; su nombre y versión están en inglés.
- [x] Una sección truncada o de otra versión sin migración falla con el diagnóstico del guardado.

## Notas de implementación
- La sección guarda también el resto por cara, además de la lámina y los caudales, y CA-22d lo cubre (decisión D9 del 2026-12-12; agua-nucleo §2).
- El resto se guarda como el entero de `WaterState` (coma fija de 2⁻³⁰); la GPU usa el mismo entero (D20 del 2026-12-12), sin conversión.
- Guardar lo mismo que se hashea: las bytes de `ExportState` son las de `WriteState` (la opción por defecto de `ISavableState`).
- Para importar sobre una simulación ya montada, `WaterSimulation` gana una operación que sustituye la instantánea (carga el solver y la cola de resúmenes), y `WaterRequests` y `WaterPublication` leen lo que escriben.
- Revisar el precedente TD-408 (los comandos de recursos contra el guardado) antes de registrar la sección.
- No necesita el acceso en bloque de la 042: es el mismo ensamblado.

## Fuera de alcance
- Humedad y acuífero: los añaden sus historias a la misma sección (033).
- Registrar la sección en la partida (montaje 018).

## Archivos
- src/Simulation/Water/WaterSaving.cs (nuevo)
- src/Simulation/Water/WaterSimulation.cs
- src/Simulation/Water/WaterStateHashing.cs
- src/Simulation/Water/WaterProcesses.cs
- src/Simulation/Water/WaterPublication.cs
- tests/Simulation.Tests/Water/WaterSavingTests.cs (nuevo)

5 archivos de 6, sin contar el de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WaterSavingTests"` con las firmas de `ISavableState` vacías: los 10 casos de `WaterSavingTests` fallan por `System.NotImplementedException` (en `ImportState`, `StateVersion` o `CaptureForSave`).
**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"`: 7154 + 1231 en verde; lentas de Water: 16 en verde (11 min 47 s). `WaterSavingTests` y `WaterProcessesTests`: 28 en verde. Build sin warnings y `dotnet format --verify-no-changes` limpio. Además de lo pedido, la sección guarda el resumen y la lámina ya publicados (revisión del 2026-12-13, punto 5): tras cargar, los lectores ven lo mismo que en la partida sin cortar. Sin soak (no hay línea base del agua en SimCli).

## Dependencias
- Depende de: production/stories/hidrologia/historia-015-procesos-del-paso-y-hash.md (implementada); production/stories/guardado-y-carga/historia-002-contrato-isavablestate.md; production/stories/guardado-y-carga/historia-007-secciones-indice-y-pie.md. Hidrología 040 (en curso, se da por hecha): empezar con ella integrada.
- Desbloquea: historias 024 y 033 de esta épica; production/stories/montaje/historia-018-agua-en-la-raiz.md
- Conflictos: `WaterSimulation.cs` y `WaterStateHashing.cs` con 024 y 033; `WaterProcesses.cs` con 025; `WaterPublication.cs` con 038; no a la vez.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED · Archivos: WaterSaving.cs, WaterSimulation.cs, WaterStateHashing.cs, WaterProcesses.cs, WaterPublication.cs
Sin cambios obligatorios ni sugerencias con consecuencia. ADR-0012 D2 y D3 (R manda el guardado: la carga conserva el R de la sección) y D4 cumplidos; test (97bdadf6) antes que la implementación (3b61d6e0).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
