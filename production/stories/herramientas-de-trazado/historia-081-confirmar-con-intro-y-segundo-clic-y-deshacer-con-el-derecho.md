# Historia 081: Confirmar con Intro o con un segundo clic, y deshacer con el derecho

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Partida (r617, 2026-12-22) en 081a y 081b
> **Capa**: Presentación
> **Tipo**: UI (lógica con test)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: prueba de juego del usuario del 2026-12-22. Cambia las reglas 2b y 4 de `interfaz/herramientas-de-trazado` (aprobada; cambio admin 2026-12-22, `e403722c`).

Juntas tocaban 8 archivos de producción, porque «Volver» (Esc y clic derecho) no está cableado en el valle. Se parte en:
- [081a: Intro y el segundo clic sobre el último punto confirman](historia-081a-intro-y-segundo-clic-confirman.md) (5 archivos).
- [081b: Volver con Esc y clic derecho en el valle](historia-081b-volver-con-esc-y-clic-derecho-en-el-valle.md) (4 archivos).

Los criterios CA-H081-1 a 4 pasan a CA-H081a-1, CA-H081a-2, CA-H081a-4 y CA-H081b-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura y revisión por el usuario.
