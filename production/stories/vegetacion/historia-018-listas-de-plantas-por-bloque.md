# Historia 018: Listas de plantas por bloque

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: bloqueada — espera a la 017
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/vegetacion-018-listas-de-plantas-por-bloque
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Requisitos visuales», «Representación»
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-41 (parte)
**Requisitos**: TR-veg-007, TR-render-001
**ADR**: [ADR-0018](../../../docs/40-decisiones/adr-0018-render-de-instancias.md) — render de instancias (estado: aprobado)
**Resumen del ADR**: 0018: bloques de 128 m, un `MultiMesh` por aspecto y nivel; `Presentation` hace las listas y `Game` solo las sube.
**Versión del ADR**: 0018 = 2026-12-06
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la vista solo lee lo publicado.
- Prohibido: decidir nada de la simulación o usar azar propio.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] Cada bloque de 128 m da, por aspecto y nivel, su lista de instancias: posición relativa al bloque, giro, escala con S y datos propios.
- [ ] El giro y la variante salen del id de la planta: la misma planta sale igual en dos ejecuciones y tras cargar.
- [ ] Solo se rehacen los bloques con plantas o relieve cambiados, con el tope por fotograma de datos (provisional 2), los visibles y cercanos antes.
- [ ] La base de la planta queda a la altura del terreno dibujado, también tras excavar al lado.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- `MirrorLayer` copia hoy 256 valores por trozo: necesita la capa de longitud variable de la 016.
- Cubre RI1 y RI3 de `render-de-instancias.md` en su parte sin Godot. La carpeta está autorizada desde el 2026-12-07 (R15).

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Presentation/Instances/InstanceBlockGrid.cs (nuevo)
- src/Presentation/Instances/PlantInstanceLists.cs (nuevo)
- src/Presentation/Instances/BlockRebuildQueue.cs (nuevo)
- src/Presentation/View/ViewMirror.cs
- src/Presentation/View/MirrorLayer.cs
- Test: tests/Presentation.Tests/Instances/PlantInstanceListsTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 016b, 017.
- Desbloquea: 019.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
