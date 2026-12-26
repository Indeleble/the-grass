# Historia 031: Partir `LooseEnds.cs`

> **Épica**: geometria-compartida · **Estado**: En curso (2026-12-26; contar archivos al repartir: 2 previstos) · **Capa**: Núcleo · **Tipo**: Lógica (refactor sin cambio de comportamiento) · **Estimación**: S
> **Rama**: sesion/r850-geo-031 · **Última actualización**: 2026-12-26

## Contexto
ADR-0016. La 079b-6 dejó `LooseEnds.cs` en unas 360 líneas, por encima de las 300 orientativas (revisión previa de la 079b, m10). No cabe en la 029.

## Criterios de aceptación
- [ ] CA-G031-1: `LooseEnds.cs` queda partido por responsabilidad y cada archivo por debajo de 300 líneas.
- [ ] CA-G031-2 (guarda): los tests de `Junction*`, `CompoundJunction*`, `PlatformOutline*`, `FusedJunctionCover*` y `Roads` pasan sin cambiarlos.

## Archivos
- src/Simulation/Geometry/LooseEnds.cs
- un archivo nuevo en src/Simulation/Geometry/

## Dependencias
En serie con la 027 y la 029 (mismos tipos).

## Definición de hecho
- [ ] Build sin warnings y tests en verde.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] /revisar-codigo aprobado.
