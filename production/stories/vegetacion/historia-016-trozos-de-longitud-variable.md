# Historia 016: Un trozo publicado admite un número variable de elementos

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/vegetacion-016-trozos-de-longitud-variable
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Requisitos visuales», «Datos que necesita la vista»; regla 23
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), N/A (canal técnico)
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
- [ ] Una capa puede publicar por trozo de 0 a N elementos, con su versión, y se leen los mismos en el mismo orden.
- [ ] Un trozo que se queda sin elementos se publica vacío: no se confunde con «sin cambios».
- [ ] Volver a escribir un trozo con más o menos elementos lo sustituye entero, también al fundir pasos y en la foto completa.
- [ ] Las capas de rejilla siguen exigiendo 256 valores exactos y sus tests no cambian; mezclar las dos formas en una misma capa es un error que nombra la capa.
- [ ] Rendimiento: publicar de nuevo con los búferes ya crecidos no reserva memoria.

## Notas de implementación
- Hoy `ChunkDeltaSet.Put` rechaza todo lo que no sean 256 valores, y un trozo tiene un número variable de plantas.
- `FullSnapshot.cs` no se toca: guarda un `ChunkDeltaSet` y recibe lo mismo.

## Fuera de alcance
- El publicador de las plantas (016b) y leerlo en la vista (018).

## Archivos
- src/Simulation/Publication/ChunkDeltaSet.cs
- src/Simulation/Publication/PublicationWriter.cs
- src/Simulation/Publication/StepPublication.cs
- Test: tests/Simulation.Tests/Publicacion/VariableChunkTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: Ninguna.
- Desbloquea: 016b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
