# Historia 142c: En Terreno, el diálogo de descartar se cierra si vuelve un plano

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Bloqueada (117: su sesión tiene reclamado `TerrainToolNode.cs`); pasa a `Lista` al integrar la 117 y la 142 · **Capa**: Presentación · **Tipo**: UI · **Estimación**: S
> **Origen**: CA-H142-8 cierra este hueco en Caminos; el de Terreno queda igual
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 7 y 8 · **ADR**: ADR-0027 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Game · **Cambia la simulación**: no.

Escenario: en pausa se confirma una zanja que será rechazada y se empieza otra; se reanuda y se pulsa Descartar. La rechazada vuelve al plano con el diálogo abierto, y aceptar vacía también lo que ha vuelto, por lo que no se había preguntado.

## Criterios de aceptación
- [ ] CA-H142c-1: con el diálogo de descartar abierto en Terreno, si cambia el plano (vuelve una zanja rechazada), el diálogo se cierra sin descartar nada.
- [ ] CA-H142c-2: una respuesta de la vista previa, con el plano igual, no lo cierra.

## Archivos (1)
`src/Game/Tools/TerrainToolNode.cs`: en `Frame`, si `Plan.Version` ha cambiado con Terreno abierto, `Panel.CloseDiscard()` (ya existe).

## Fuera de alcance
Caminos (142).

## Dependencias
117 y 142.

## Rendimiento
Sin impacto esperado: una comparación por fotograma.

## Evidencias
Cableado de presentación: se comprueba jugando el escenario de arriba.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
