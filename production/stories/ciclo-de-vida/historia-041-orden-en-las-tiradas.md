# Historia 041: Las tiradas y fracciones del ciclo de vida, cada cosa en un sitio

> **Épica**: ciclo-de-vida · **Estado**: Bloqueada (por la 040, mismo `DeathRisk.cs`) · **Capa**: Núcleo · **Tipo**: Lógica (refactor sin cambio de comportamiento) · **Estimación**: S
> **Origen**: tanda A16 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-267, TD-271, TD-132 (solo la duplicación interna)
> **Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (aprobada) · **ADR**: ADR-0005
> **Cambia la simulación**: no.

## Comprobado en el código
`YearlyRate` vive en `DeathRisk.cs`; la comparación de la tirada es `PartnerRoll.IsBelow` (`PartnerFormation.cs`), usada también por `ConceptionRoll.cs`; `SettlerAge.cs` (líneas ~27-45) repite el máximo común divisor de `RatioMath`. La constante `1461/4` ya solo está en `SettlerAge`: esa parte de TD-132 se quita.

## Criterios de aceptación
No hay criterio que falle por aserción: es un refactor, con los tests actuales en verde antes y después.
- [ ] CA-H041-1: `YearlyRate` y la comparación de la tirada están en `YearlyRate.cs`.
- [ ] CA-H041-2: un solo máximo común divisor: `SettlerAge` usa `RatioMath.Reduced`, que la 040 deja accesible.
- [ ] CA-H041-3: el hash del punto de referencia no cambia.

Poner operadores en `Ratio` (ModApi, superficie pública) **no** entra: es decisión del usuario.

## Archivos (5)
`Settlers/Lifecycle/YearlyRate.cs` (nuevo), `DeathRisk.cs`, `PartnerFormation.cs`, `ConceptionRoll.cs`, `SettlerAge.cs`. `RatioMath.cs` no se toca (CA-H040-6).

## Dependencias
040 integrada.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
