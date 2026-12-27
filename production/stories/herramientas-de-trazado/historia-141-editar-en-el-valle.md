# Historia 141: En el valle: clic, resaltado, Supr y lo marcado rayado

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Bloqueada (140, 145); preparada el 2026-12-26: pasa a `Lista` al integrarlas · **Capa**: Presentación · **Tipo**: UI · **Estimación**: M
> **Origen**: r417 H4 (pantalla de Editar)
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 15 y Requisitos visuales · **ADR**: ADR-0017 (aprobado); ADR-0027 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Game · **Visible**: sí.

## Criterios de aceptación
- [ ] CA-H141-1: con Editar elegido, lo que hay bajo el cursor sobre un camino construido se resalta (solo contorno), y el clic lo selecciona (relleno y contorno): se distinguen sin color.
- [ ] CA-H141-2: Supr deja lo seleccionado rayado en diagonal; si no se puede borrar, el motivo aparece junto al cursor, en inglés y en español. Con el camino entero seleccionado, el texto dice que se borra por tramos y que otro clic elige el tramo.
- [ ] CA-H141-3: sin herramienta, o en Trazar, no se ve resaltado ni selección de Editar.
- [ ] CA-H141-4: lo rayado se ve con Caminos en cualquier subherramienta y, tenue, con Terreno; sin herramienta, no (regla 7). Lo que está en cola se ve también sin herramienta (regla 8).
- [ ] CA-H141-5: Intro en Editar no hace nada todavía: el nodo publica la petición de confirmar y nadie la escucha hasta la 142. En esta historia no se puede enviar ningún borrado (el botón Confirmar tampoco: CA-H145-3).
- [ ] CA-H141-6: capturas (resaltado, seleccionado, marcado, motivo, rayado tenue) revisadas por el usuario.
- [ ] CA-H141-7: en Trazar con marcas pendientes el clic no pone puntos, sale el aviso de marcas pendientes (`RoadToolInput.ErasuresPending` y `Refused`, historia 140) y el fantasma del imán no anuncia un punto que el clic va a rechazar.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` Sin colores nuevos en `data/`: resaltado y selección usan `changing_colour` y lo marcado `not_buildable_colour`, de `data/game/tools/drawing.jsonc`. La forma (contorno, relleno, rayado diagonal) es la que distingue.

## Archivos (4)
`src/Game/Tools/RoadEditNode.cs` (nuevo: oye clic y Supr, resuelve la acción `edit_delete` y dibuja), `src/Game/Tools/RoadToolSession.cs` (le da cada fotograma lo que dibuja, también cuando el plano no ha cambiado), `src/Game/Valley/ValleyView.cs` (monta el controlador de la 133, el `RoadToolSlot` de la 140 en el selector y el aviso de subherramienta de la 145), `src/Game/Tools/RoadToolNode.cs` (cablea el aviso de marcas pendientes en Trazar). De `RoadToolNode.cs` sale además `MetresPerPixelAt`, que `RoadEditPicking` necesita: se comparte, no se copia. El eje de un solo punto (un nodo) se dibuja como disco. `Take` y `Hover` cada fotograma, también fuera de Editar, con `null` sobre la interfaz; Intro y Supr pasan por `DialogInputGuard` y por el campo de texto con teclado.
Los textos `tools.edit.*` son de la historia 148.

## Fuera de alcance
La ficha del camino y sus nodos dibujados (épica `edicion-de-caminos`); confirmar desde el panel (142).

## Dependencias
140, 145 y 148 (los textos).

## Rendimiento
Sin reservas por fotograma: las mallas se rehacen solo cuando cambia lo que se dibuja.

## Evidencias
Presentación pura: capturas revisadas por el usuario (CA-H141-6).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
