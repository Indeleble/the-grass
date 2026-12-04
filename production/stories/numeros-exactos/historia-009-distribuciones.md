# Historia 009: Distribuciones reales sobre `DetMath`

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/numeros-exactos-009-distribuciones
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ocio/especificacion.md` (estado: aprobado), F3 (punto en el anillo); criterios de ADR-0004 (D8, «Criterios de validación» 1 y 4)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-09
**Requisitos**: TR-determinismo-003
**ADR**: ADR-0004 — Cantidades exactas y números deterministas (estado: aprobado); ADR-0005 — Azar determinista por clave (estado: aprobado); ADR-0021 D1 (estado: aprobado): `Distributions` vive en `TheGrass.ModApi.Numerics`
**Resumen del ADR**: a partir de 64 bits: `Unit` en [0, 1), `OpenUnit` en (0, 1), normal por inversa (AS 241), Weibull y punto en un anillo.
**Versión del ADR**: ADR-0004 2026-11-30; ADR-0005 2026-11-30; ADR-0021 2026-12-03
**Ensamblado**: ModApi
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: reales en `double` por `DetMath`; cambiar un bit de una distribución sube `DetMath.Version`.
- Prohibido: generador con estado, `System.Random`, trascendentes de `System.Math`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-N009-1: GIVEN bits 0 y `ulong.MaxValue` THEN `Unit` = (bits >> 11) × 2⁻⁵³ da 0 y 1 − 2⁻⁵³, y `OpenUnit` = (2 × (bits >> 12) + 1) × 2⁻⁵³ nunca da 0 ni 1.
- [ ] CA-N009-2: GIVEN la tabla de referencia de la normal estándar (incluidas las dos colas extremas de `OpenUnit`) THEN el error absoluto es ≤ 1e-6, la función es monótona en la muestra y los vectores dorados coinciden bit a bit.
- [ ] CA-N009-3: GIVEN escala y forma dadas THEN `Weibull` = escala × Exp(Log(−Log(u)) / forma) con error absoluto ≤ 1e-6 y vectores bit a bit; escala o forma no positivas lanzan excepción.
- [ ] CA-N009-4: GIVEN r_min, r_max y dos valores u THEN el punto del anillo usa θ = 2π·u₁ y r = Sqrt(r_min² + u₂·(r_max² − r_min²)), con r en [r_min, r_max] y vectores bit a bit.
- [ ] Determinismo: los mismos bits de entrada dan los mismos bits de salida en Debug y Release.
- [ ] Rendimiento: sin impacto esperado — aún no hay paso que las use.

## Notas de implementación
- Las funciones toman `ulong`: no dependen de `KeyedRandom` (épica azar-determinista, historia 007).
- 2π es una constante `double` literal.
- `OpenUnit` baja hasta 2⁻⁵³ y `DetMath.Log` (historia 007) solo admite desde 2⁻³²: hay que ampliar el dominio con vectores nuevos y revisar los argumentos de `Exp` en Weibull (sugerencia 3 de la revisión de la 007).
- Si la normal por inversa no cumpliera 1e-6, ADR-0004 prevé Box-Muller; eso toca ADR-0005: se para y se consulta.
- La conversión del punto a celda (`Floor`) es de ocio.

## Fuera de alcance
- Probabilidades `Chance` (épica azar-determinista). Criterios de error de F7, Tobler y atributos a 200 años: en sus sistemas.

## Archivos
- src/ModApi/Numerics/Distributions.cs
- tests/Simulation.Tests/Numerics/DistributionsTests.cs
- tests/Simulation.Tests/Numerics/NormalReference.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Numerics/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-008-detmath-trig-potencias-conversion.md
- Desbloquea: production/stories/azar-determinista/historia-007-reales-por-clave.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
