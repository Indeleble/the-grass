# Historia 085: Al intentar confirmar un plano en rojo, la vista va al problema

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Borrador (falta contar archivos)
> **Capa**: Presentación
> **Tipo**: UI
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: previa r646 (m-3). La especificación (regla 4, «Atajos de confirmar») dice que con el plano en rojo Intro y el segundo clic no envían nada y llevan la vista a la primera parte no construible; ni ellos ni el botón mueven hoy la vista.

## Criterios de aceptación
- [ ] CA-H085-1: confirmar (botón, Intro o segundo clic) un plano en rojo mueve la cámara a la primera parte no construible; test de la lógica en Presentation.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde.
