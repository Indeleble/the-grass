# Historia 043: Un solo polinomio de suavizado al generar el mapa

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H6)
> **Estado**: Bloqueada (042)
> **Capa**: Núcleo
> **Tipo**: Lógica (refactor)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `t³·(10 + t·(6t − 15))` está escrito cinco veces: `GradientNoise.cs:107`, `NoiseMask.cs:77`, `ValleyAxis.cs:112` y `ValleyProfile.cs:133` y `:147`.
**Qué hace**: `SmootherStep.At` lo tiene una vez.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0004 y ADR-0009 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H043-1: test propio, escrito antes: 0 da 0, 1 da 1, 0,5 da 0,5 y otros tres valores dan **bit a bit** lo mismo que la expresión de hoy. No recorta: quien recorta es `NoiseMask`, como ahora.
- [ ] CA-H043-2: las cinco copias no existen. En `ValleyProfile.FloodplainWidth` la anchura multiplica antes que `t`: se comprueba que el resultado es idéntico; si no lo es, esa copia se queda, con un comentario que lo explica.
- [ ] CA-H043-3: mapas idénticos: rápidas y lentas de `MapGeneration` en verde antes y después, sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H043-4: generar un mapa no tarda más que en `main`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción (`src/Simulation/MapGeneration/`):
- SmootherStep.cs (nuevo)
- GradientNoise.cs
- NoiseMask.cs
- ValleyAxis.cs
- ValleyProfile.cs

## Fuera de alcance
Cambiar la forma del valle.

## Dependencias
Depende de: 042 (comparten `ValleyProfile.cs`).

## Evidencias
**Exigido**: test de `SmootherStep`, los existentes en verde y el hash.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
