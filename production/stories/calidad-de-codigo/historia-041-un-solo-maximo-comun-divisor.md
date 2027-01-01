# Historia 041: Un solo máximo común divisor en la simulación

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H6)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica (refactor)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: el mismo método está en `Ratio`, `Lot`, `RatioMath`, `SettlerAge`, `ExactWork` y `ArcFromTangent`; `SettlerAge.Reduced` repite además `RatioMath.Reduced`.
**Qué hace**: `Simulation/Numerics` lo tiene una vez y las copias lo llaman.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0004 y ADR-0021 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

`[PREGUNTA: aplicada la recomendada]` `Ratio` conserva su copia privada: está en `ModApi`, y hacerla pública ampliaría la API de los mods solo por esto.

## Criterios de aceptación
- [ ] CA-H041-1: tests propios, escritos antes: un cero, los dos ceros, primos entre sí, uno múltiplo del otro y valores cerca del máximo de `Int128`.
- [ ] CA-H041-2: `Lot`, `RatioMath`, `SettlerAge` y `ExactWork` no tienen copia; `SettlerAge` usa `RatioMath.Reduced`.
- [ ] CA-H041-3: resultados idénticos: batería rápida en verde antes y después, sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción (`src/Simulation/`):
- Numerics/CommonDivisor.cs (nuevo)
- Resources/Lot.cs
- Settlers/Lifecycle/RatioMath.cs
- Settlers/Lifecycle/SettlerAge.cs
- World/Terraforming/ExactWork.cs

## Fuera de alcance
`ArcFromTangent` (045) y los usos de `BigInteger`.

## Dependencias
Espera a `r1330-escalon` (reclama `World/Terraforming`).

## Evidencias
**Exigido**: test de `CommonDivisor`, los existentes en verde y el hash.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
