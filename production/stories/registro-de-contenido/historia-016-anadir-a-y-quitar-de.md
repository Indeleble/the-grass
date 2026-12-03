# Historia 016: Operaciones `anadir_a` y `quitar_de` sobre listas

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista — vertical slice (ADR-0021 D12)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/registro-de-contenido-016-anadir-a-y-quitar-de
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), regla 17
**Pruebas**: criterios de ADR-0021 D12 y ADR-0007
**Requisitos**: TR-datos-006
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D12; ADR-0007 (estado: aprobado)
**Resumen del ADR**: dos operaciones más sobre un campo de lista de una entrada existente: `anadir_a` añade al final los valores que no estén, en el orden dado; `quitar_de` quita los que estén.
**Versión del ADR**: ADR-0021 2026-12-03; ADR-0007 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cada entrada guarda su origen; el compuesto se revalida.
- Prohibido: resolver por el orden de un contenedor.
- Límite: 500 ms por mod (a confirmar).

## Criterios de aceptación
- [ ] CA-RC016-1: GIVEN una entrada con la lista [a, b] y una capa con `anadir_a` [b, c, d] THEN queda [a, b, c, d] y la entrada tiene como origen la capa.
- [ ] CA-RC016-2: GIVEN `quitar_de` [a, z] THEN se quita `a` y `z` se ignora.
- [ ] CA-RC016-3: GIVEN cualquiera de las dos sobre un campo que no es lista de escalares, o sobre un ID ausente THEN error de validación con archivo y clave. `[decisión del usuario, 2026-12-03: confirmada la recomendada: sobre un ID ausente es error, como parchear]`
- [ ] Determinismo: mismas capas en el mismo orden, mismo resultado y mismo hash.
- [ ] Rendimiento: ver historia 011.

## Notas de implementación
- La sintaxis en el archivo de capa la fija esta historia junto al esquema de capas (ADR-0021 D12).

## Fuera de alcance
- Orden efectivo (014).

## Archivos
- src/Content/ContentLayer.cs
- src/Content/LayerComposer.cs
- src/Content/LayerValidator.cs
- tests/Simulation.Tests/Datos/ListLayerOperationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-009-validacion-de-capas.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
