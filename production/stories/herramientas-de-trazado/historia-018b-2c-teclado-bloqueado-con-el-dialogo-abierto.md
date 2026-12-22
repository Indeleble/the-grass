# Historia 018b-2c: El diálogo de descartar bloquea el teclado

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Borrador
> **Capa**: Presentación
> **Tipo**: UI
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
CA-H018b-7 de la 018b-2 (r322, hallazgo 14, medio): con el diálogo de descartar abierto, el teclado no actúa fuera de él (Espacio, 1-5 y cámara bloqueados).

## Criterios de aceptación
- [ ] CA-H018b-7: el adaptador de entrada lee `IsDialogOpen` antes de entregar las teclas; test en `tests/Presentation.Tests` y captura.

## Archivos
~2: `GodotInputAdapter` y quien le pase el estado del diálogo.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde.
