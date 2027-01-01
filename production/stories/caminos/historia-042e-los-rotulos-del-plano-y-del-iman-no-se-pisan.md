# Historia 042e: Los rótulos del plano y del imán no se pisan

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: Bloqueada (`src/Game` y `src/Presentation/Tools` los tiene reclamados `r1153-muro-editar`; no depende de la 042)
> **Capa**: Presentación · **Tipo**: UI · **Estimación**: S · **Cambia la simulación**: no
> **Versión del manifiesto**: 2026-12-12b · **Última actualización**: 2026-12-30
> **Origen**: captura del usuario `caminopasarelamal_1.png` (2026-12-30)
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3 y 11 · **ADR**: ADR-0017 (aprobado) D9

## Contexto
El rótulo del plano («No se puede construir» y su motivo) va en el punto medio del trazo (`PlanLabels.cs:52`) y el del imán («Prolongar camino»), en el punto enganchado (`MagnetMarker.cs:92`). Los dos tienen tamaño fijo en pantalla y se ven a través de todo, y ninguno mira dónde está el otro. Con un trazo corto o la cámara lejos, se superponen.

## Criterios de aceptación
- [ ] CA-H042e-1: dados el rectángulo del rótulo del imán y el de uno del plano que lo toca, el del plano se aparta en vertical, hacia el lado de menor recorrido, y deja la separación pedida. Función pura con test antes.
- [ ] CA-H042e-2: si no se tocan, o no hay rótulo del imán, no se mueve.
- [ ] CA-H042e-3: apartado, queda entero dentro de la ventana; si no cabe por un lado, va por el otro.
- [ ] CA-H042e-4: al girar o acercar la cámara con el plano quieto, siguen sin pisarse.
- [ ] CA-H042e-5: un fotograma sin cambios no reserva memoria.
- [ ] CA-H042e-6: captura en los dos idiomas con un trazo corto desde un extremo de pasarela, revisada por el usuario.

## Fallo esperado
CA-H042e-1, con la firma puesta y devolviendo el sitio de partida: `Assert.False() Failure` al comprobar que los dos rectángulos se cortan.

## Archivos (4 de producción)
`src/Presentation/Tools/PlanLabelPlacement.cs` (nuevo, junto a `CursorTextPlacement`), `src/Game/Tools/PlanLabels.cs`, `src/Game/Tools/PlanDrawing.cs`, `src/Game/Tools/RoadToolNode.cs` (ya expone `AnnouncementOnScreen`).

## Dependencias
Ninguna.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
