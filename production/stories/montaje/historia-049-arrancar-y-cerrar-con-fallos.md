# Historia 049: El juego avisa o se recupera si falla al arrancar o al cerrar

> **Épica**: montaje (`production/epics/montaje.md`)
> **Arreglo de**: auditoria-integral-detalle.md, AI-10, AI-11 y AI-12
> **Estado**: Bloqueada (falta contar archivos; partir si pasa de 5)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
Aprobada por el usuario el 2027-01-01, antes de sistemas nuevos.

## Criterios de aceptación
- [ ] AI-10: si falla la creación del agua en la GPU por cualquier causa de GPU, se usa el procesador y se avisa.
- [ ] AI-11: si el valle falla al cargar, se avisa y se sale; no se reintenta cada fotograma.
- [ ] Avisos de fallo al arrancar (decisión del usuario, 2027-01-01; Q-A7): una frase traducida (data/locale) que dice qué ha pasado y debajo el detalle técnico en inglés (hoy todo en inglés: SessionHost.cs, GameTexts.cs).
- [ ] AI-12: cerrar mientras se crea la partida espera con tope o cancela, y libera el agua.

## Dependencias
- Ninguna.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
