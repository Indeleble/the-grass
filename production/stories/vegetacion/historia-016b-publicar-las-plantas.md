# Historia 016b: Las plantas se publican a la vista

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/vegetacion-016b-publicar-las-plantas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Requisitos visuales», «Datos que necesita la vista»; regla 23
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-34, CA-49 (dato de invierno)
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
- [ ] Cada planta se publica con id, especie, celda, escalón de tamaño, escalón de vigor, y estado visual (viva, muerta en pie, sin hojas en invierno).
- [ ] Solo salen los trozos con cambios de ese día; al empezar o cargar, todos una vez.
- [ ] CA-49: un chopo, un sauce y un taray en invierno se publican «sin hojas», distinto de «muerta en pie»; la retama, no.
- [ ] CA-34: no se publica ningún aviso ni previsión, aunque mueran plantas.
- [ ] Publicar no cambia el hash.
- [ ] Rendimiento: se mide el tamaño y el tiempo de publicar un cambio de estación con 10⁶ plantas sintéticas (ADR-0010, criterio 3).

## Notas de implementación
- Usa el canal de longitud variable de la 016.
- El publicador se da de alta en `GameSession`, como el de los caminos (`publishers.Register`).

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
> Al retomarla se recuentan: `SessionVegetation.cs` y `VegetationDayProcess.cs` ya existirán, creados por la 029 para la hierba.

- src/Simulation/Publication/PublishedPlant.cs (nuevo)
- src/Simulation/Vegetation/PlantPublisher.cs (nuevo)
- src/Simulation/Session/SessionVegetation.cs
- src/Simulation/Session/GameSession.cs
- Test: tests/Simulation.Tests/Vegetation/PlantPublisherTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 012, 016.
- Desbloquea: 018.
- Conflictos: `GameSession.cs` con r323.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
