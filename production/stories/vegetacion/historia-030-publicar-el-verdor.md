# Historia 030: El verdor de cada celda se publica

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r844-veg-030
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Datos que necesita la vista»
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-41 (dato: verde y agostada)
**Requisitos**: TR-veg-007
**ADR**: [ADR-0010](../../../docs/40-decisiones/adr-0010-publicacion-a-la-vista.md) — publicación a la vista (estado: aprobado)
**Resumen del ADR**: 0010: las plantas y las rejillas se publican por trozo sucio con su versión; no se interpolan.
**Versión del ADR**: 0010 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] Por celda se publican dos datos: el verde (h) y la hierba seca, cada uno en un byte (0 a 255) redondeado a un número fijo de escalones: la vista no necesita saber cuántos son.
- [ ] Los trozos cuya hierba, verde o seca, cambia de escalón se publican al cerrar el día, con su versión; los demás no.
- [ ] Los trozos que una obra vacía (029) se publican en ese mismo paso, sin esperar al cierre del día.
- [ ] Al empezar o cargar se publica todo una vez.
- [ ] El número de escalones es una constante técnica comentada del publicador `[PREGUNTA: aplicada la recomendada]`, y se anota cuántos trozos salen al día en un año (spike, H4).
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Los escalones no van en datos de presentación: la simulación no los lee (quedan fuera del contenido y de su hash, ADR-0007 decisión 11). Es la precisión con que se envía el dato, no balance ni aspecto; el aspecto está en la 030b.
- `GameSession` registra el publicador (`publishers.Register`), como el de los caminos.
- El `LayerId` se elige sin chocar con los de `TerrainViewLayers`.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Vegetation/HerbaceousPublisher.cs (nuevo)
- src/Simulation/Vegetation/VegetationViewLayers.cs (nuevo)
- src/Simulation/Session/SessionVegetation.cs
- src/Simulation/Session/GameSession.cs
- Test: tests/Simulation.Tests/Vegetation/HerbaceousPublisherTests.cs (nuevo)
- Test: tests/Simulation.Tests/Session/SessionLoadTimeTests.cs (TD-446)

Recuento sobre el código actual (2026-12-26, con la 029 en `main`): 4 de producción. No hay que tocar `SessionLoad`: la carga ya publica todo al entregar la partida.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (2026-12-26): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~HerbaceousPublisherTests|FullyQualifiedName~GivesTheStepOfTheSave" -m:1` → 19 fallan de 19, solo con firmas:

```
HerbaceousPublisherTests.ADayClose_SendsOnlyTheChunksThatChangedOfStep
  System.NotImplementedException : The method or operation is not implemented.
SessionLoadTimeTests.Load_WithAnotherWorldStepInData_GivesTheStepOfTheSave
  System.NotImplementedException : The method or operation is not implemented.
Con error: 19, Superado: 0, Total: 19
```

**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 029.
- Desbloquea: 031.
- Conflictos: `GameSession.cs` con r323.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
