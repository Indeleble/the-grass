# Historia 002: Contrato `ISavableState` y arnés de ida y vuelta

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/guardado-y-carga-002-contrato-isavablestate
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), regla 9
**Pruebas**: criterios de ADR-0012 (validación 2 y 3)
**Requisitos**: TR-guardado-002
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D1, D10
**Resumen del ADR**: cada sistema exporta, importa y reconstruye solo su estado, con `StateVersion`; lo exportado más la cabecera reconstruye lo que entra en el hash.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ISavableState` con `StateVersion` y test exportar → importar en la primera historia de cada sistema; `ImportState` valida, `RebuildDerived` reconstruye; `CaptureForSave` solo copia.
- Prohibido: exportar o importar estado ajeno; guardar índices, cachés o enteros de carga.
- Límite: —

## Criterios de aceptación
- [ ] CA-GUA002-1: GIVEN un sistema falso con estado y un índice derivado WHEN se exporta, importa en uno nuevo y reconstruye THEN los dos dan el mismo hash y el índice reconstruido es igual al incremental.
- [ ] CA-GUA002-2: GIVEN la copia de `CaptureForSave` y un cambio posterior del sistema vivo THEN `WriteState` y `ExportState` de la copia dan los bytes del momento de la copia.
- [ ] CA-GUA002-3: GIVEN una `StateVersion` guardada mayor que la del sistema THEN `ImportState` rechaza con `InvalidDataException` que nombra el sistema; una anterior soportada se convierte en memoria.
- [ ] CA-GUA002-4: una versión menor que 1 es inválida y lanza lo mismo (confirmado por el usuario, 2026-12-05: versiones desde 1 y tipo de excepción).
- [ ] Determinismo: dos exportaciones del mismo estado dan los mismos bytes.
- [ ] Rendimiento: sin impacto por paso.

## Notas de implementación
- Interfaces de ADR-0012: `ISavableState`, `ISaveSnapshot`, `ILoadContext` (su resolución de IDs es la historia 003).
- (confirmado por el usuario, 2026-12-05: la interfaz completa, con `CaptureForSave`, desde la primera historia; el guardado en segundo plano que la aprovecha es del vertical slice)

## Fuera de alcance
- Historia 003: IDs de contenido. Historia 004: coordinador.

## Archivos
- src/Simulation/Saving/ISavableState.cs
- src/Simulation/Saving/ISaveSnapshot.cs
- src/Simulation/Saving/ILoadContext.cs
- tests/Simulation.Tests/Guardado/SavableStateRoundTrip.cs
- tests/Simulation.Tests/Guardado/SavableStateContractTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Guardado/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-001-lector-canonico.md; épica bucle-y-hash (`IHashableState`)
- Condición previa (permiso del usuario, no concedido todavía): crear `src/Simulation/Saving/` (confirmado por el usuario, 2026-12-05: namespace TheGrass.Simulation.Saving).
- Desbloquea: historias 003 y 004; el guardado de cada sistema

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
