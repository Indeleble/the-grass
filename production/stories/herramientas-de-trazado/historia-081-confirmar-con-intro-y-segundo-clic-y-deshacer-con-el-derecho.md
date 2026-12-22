# Historia 081: Confirmar con Intro o con un segundo clic, y deshacer con el derecho

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Borrador (espera a la 018b-2; falta contar archivos)
> **Capa**: Presentación
> **Tipo**: UI (lógica con test)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: prueba de juego del usuario del 2026-12-22. Cambia la regla 2b de `interfaz/herramientas-de-trazado` (decisión del usuario; antes, 2026-11-22, el clic derecho no deshacía puntos).

## Criterios de aceptación
- [ ] CA-H081-1: Intro confirma el plano (termina el trazo en curso y confirma, regla 4) y deja la herramienta lista para dibujar otro.
- [ ] CA-H081-2: un segundo clic (no hace falta doble clic) en el último punto colocado hace lo mismo que Intro.
- [ ] CA-H081-3: con el plano en rojo (con un problema), ni Intro ni el segundo clic confirman; el motivo sigue visible y el trazo no se pierde.
- [ ] CA-H081-4: con un trazo en curso, el clic derecho deshace su último punto (se puede rehacer); sin trazo en curso, se comporta como hasta ahora (pasos 1 y 2 de la regla 2b).

## Archivos
Por contar.

## Dependencias
- Depende de: 018b-2 (confirmar en el valle).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura y revisión por el usuario.
