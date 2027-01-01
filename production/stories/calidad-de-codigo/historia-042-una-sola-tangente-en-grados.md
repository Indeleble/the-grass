# Historia 042: Una sola tangente en grados al generar el mapa

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H6)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica (refactor)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: la tangente de un ángulo en grados está escrita igual en `MapGenerationRules.cs:211`, `Outcrops.cs:67`, `ValleyProfile.cs:172` y `WadiSection.cs:66`. Si una cambia, la validación y el mapa dejan de coincidir.
**Qué hace**: `Slopes.TanDegrees` la tiene una vez.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0004 y ADR-0009 (aprobados) · **Ensamblado**: Simulation y Content · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H042-1: test propio, escrito antes: para 0, 1, 30, 45, 60 y 89 grados da **bit a bit** lo mismo que la fórmula de hoy (`DetMath.Sin / DetMath.Cos`).
- [ ] CA-H042-2: las cuatro copias no existen.
- [ ] CA-H042-3: mapas idénticos: rápidas y lentas de `MapGeneration` en verde antes y después, sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- src/Simulation/MapGeneration/Slopes.cs (nuevo)
- src/Simulation/MapGeneration/Outcrops.cs
- src/Simulation/MapGeneration/ValleyProfile.cs
- src/Simulation/MapGeneration/WadiSection.cs
- src/Content/MapGenerationRules.cs

## Fuera de alcance
El polinomio de suavizado (043).

## Dependencias
Ninguna.

## Evidencias
**Exigido**: test de `Slopes`, los existentes en verde y el hash.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
