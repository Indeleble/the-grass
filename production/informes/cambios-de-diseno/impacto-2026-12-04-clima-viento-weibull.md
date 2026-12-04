---
titulo: Impacto — fórmula del viento de clima (F5) con −ln u
sistema: mundo/clima
estado: borrador
fecha: 2026-12-04
relacionados:
  - docs/10-sistemas/mundo/clima/especificacion.md
  - docs/40-decisiones/adr-0004-numeros-exactos.md
---

# Impacto: F5 de clima pasa a −ln u

## Resumen del cambio
Origen: decisión del usuario del 2026-12-04 al cerrar numeros-exactos 009; aplicado en modo admin a petición suya.

| Sitio | Antes | Después |
|---|---|---|
| especificacion.md, F5, fórmula | `(−ln(1 − u))^(1/k)` | `(−ln u)^(1/k)` |
| especificacion.md, F5, variables | u y u' en [0, 1) | u en (0, 1); u' en [0, 1) |
| especificacion.md, F5, ejemplo | u = 0,9 → 6,8 m/s | u = 0,1 → 6,8 m/s |
| pruebas.md, CA-17 | u = 0,9 → 6,83; u = 0 → 0; λ = 15 y u = 0,9999 → 25 | u = 0,1 → 6,83; u = 1 − 2⁻⁵³ → v < 1e-6; λ = 15 y u = 0,0001 → 25 |

La distribución no cambia; cambia qué velocidad sale de cada tirada.

## Revisado
- ADR-0004 D8 y `Distributions.Weibull`: ya usan −ln u. Sigue valiendo.
- ADR-0005, `determinismo.md`, TR-determinismo-003: no fijan la fórmula. Sigue valiendo.
- azar-determinista 007: aplica las distribuciones de ADR-0004. Sigue valiendo.
- `data/`: sin claves afectadas. Historias y código de clima: no existen aún.

## Nota para las historias de clima
`Weibull` exige forma ≥ 1 y escala > 0: la calma total (λ = 0) la resuelve clima sin llamar.

Revisión técnica (`technical-director`): no se pidió (sin ADR afectados).
