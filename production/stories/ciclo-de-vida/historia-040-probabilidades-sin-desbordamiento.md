# Historia 040: Las probabilidades diarias no desbordan

> **Épica**: ciclo-de-vida · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A16 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-522, TD-268
> **Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (aprobada), F2 a F5 · **ADR**: ADR-0005 (tiradas en enteros), ADR-0012
> **Cambia la simulación**: con los datos base no (ver la pregunta).
> **Número**: 040 y no 033 porque `sesion/r748-errores-ciclo` tiene reclamado `historia-03*`.

## Defecto comprobado en el código
`Settlers/Lifecycle/DeathRisk.cs` (`YearlyRisk` y `YearlyRate.DailyChance`) y `ConceptionChance.cs` (`Daily`) encadenan productos de `Ratio` exactos; `RatioMath.Reduced` (`RatioMath.cs:28-37`) lanza `OverflowException` si el reducido no cabe en `long`. Con datos base cabe; con tasas de muchos decimales (un mod) o fertilidades interpoladas de dos edades con 6 decimales, no. Antes de ambas, `AgeTable.Interpolated` (`AgeTable.cs:28-34`, usada por `DeathRisk` y, vía `FertilityTable`, por `ConceptionChance`) también multiplica y suma exacto: con valores de 10 decimales y una edad de 6, el denominador pasa de `long` y lanza ahí.

## Criterios de aceptación
- [ ] CA-H040-1: el riesgo de muerte con factores de denominadores primos entre sí de unos 10^10 da una probabilidad en [0, 1]. Hoy falla: `OverflowException`.
- [ ] CA-H040-2: lo mismo en la concepción (TD-268).
- [ ] CA-H040-3: si el resultado exacto cabe en `long`, es idéntico al de hoy (tests actuales y hash sin cambios).
- [ ] CA-H040-4: dos cálculos con los mismos datos dan el mismo resultado (todo en enteros).
- [ ] CA-H040-5: con una tabla por edad de dos puntos con valores de 10 decimales y una edad entre ellos con 6, la mortalidad y la fertilidad dan un valor entre los de los dos puntos. Hoy falla: `OverflowException` en `AgeTable`.
- [ ] CA-H040-6: la reducción de fracciones (`RatioMath.Reduced`, con su máximo común divisor) es `internal`, para que la 041 la use sin abrir `RatioMath.cs`. Sin test propio: refactor en commit aparte.

## [PREGUNTA: aplicada la recomendada]
Solo cuando el exacto no cabe, el valor (interpolado o probabilidad) se redondea hacia abajo a un denominador fijo de 10^18, con aritmética entera. Así no cambia el hash (TD-522 proponía redondear siempre, que sí lo cambia). El resto de `RatioMath` (contadores y edades) sigue lanzando.

## Archivos (4)
`Settlers/Lifecycle/RatioMath.cs`, `AgeTable.cs`, `DeathRisk.cs`, `ConceptionChance.cs`. `PartnerFormation.cs` no desborda.

## Dependencias
r748 no toca estos cuatro archivos, pero reclama `Settlers/Lifecycle/*`: se lanza cuando esté integrada o ceda el reclamo.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
