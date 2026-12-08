# Historia 006: Ajuste del trazo libre de caminos

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/dev-geometria-006
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (estado: aprobado), trazo libre y «Pendiente de arquitectura»
**Pruebas**: criterios de ADR-0016 (validación 3); `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md`, matriz de uniones (quiebros de 90° y 45°)
**Requisitos**: TR-trazado-012
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D3
**Resumen del ADR**: muestras en `Mm2` → Douglas-Peucker con `tolerancia_trazo_libre_m` → biarcos con tangencia continua → radio mínimo; el comando lleva rectas y arcos, no las muestras.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: función pura; `GeoRound`.
- Prohibido: muestras sin ajustar en un comando.
- Límite: radio ≥ `radio_curva_min_m`.

## Criterios de aceptación
- [x] CA-GEO006-1: GIVEN muestras sobre una recta con ruido menor que la tolerancia THEN una recta. (`Fit_ANoisyStraightLine_GivesOneLine`)
- [x] CA-GEO006-2: GIVEN quiebros de 90° y de 45° THEN curva de radio mínimo en el quiebro, marcada «ajustada». (`Fit_AKink_RoundsItWithTheMinimumRadius`)
- [x] CA-GEO006-3: toda salida pasa la comprobación de radio entera y tiene tangencia continua (≤ 1 mm). (`Fit_AnyStroke_IsBuildableAndTangent`, `Fit_AtTheEndsOfTheDataRanges_IsBuildableAndTangent`)
- [x] CA-GEO006-4: 0 o 1 muestra, o todas iguales, devuelven «sin trazo» (no excepción); muestras repetidas consecutivas se ignoran (confirmado por el usuario, 2026-12-05). (`Fit_WithoutAtLeastTwoDifferentSamples_GivesNoStroke`, `Fit_IgnoresRepeatedConsecutiveSamples`)
- [x] Determinismo: vectores dorados del ajuste. (`Fit_ARightAngle_GivesTheGoldenStroke`, `Fit_ADrawnS_GivesTheGoldenStroke`)
- [x] Rendimiento: sin presupuesto propio; forma parte del fantasma (≤ 2 ms, se mide en la herramienta). Medida orientativa en «Evidencias».

## Notas de implementación
- `tolerancia_trazo_libre_m` (provisional 0,5) llega como parámetro tipado; el archivo de `data/` es de la épica de la herramienta.
- Las uniones se buscan después del ajuste, no antes.
- Solo caminos: el trazo libre de acequias es de la historia 014 (ADR-0020; S-7d cumplido el 2026-12-03).

## Fuera de alcance
- Captura de muestras del cursor: Presentación.

## Archivos
- src/Simulation/Geometry/StrokeFitting.cs
- src/Simulation/Geometry/Simplification.cs
- src/Simulation/Geometry/Biarc.cs
- tests/Simulation.Tests/Geometry/StrokeFittingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometry/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter StrokeFittingTests`, con solo las firmas.
```
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Simulation.Geometry.StrokeFitting.Fit(...)
Con error! - Con error: 22, Superado: 0, Total: 22 - TheGrass.Simulation.Tests.dll
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: Simulation 3319/3319 y Presentation 491/491; build sin warnings y `dotnet format --verify-no-changes` limpio.
- Dos fallos más reproducidos con test antes de arreglarlos: una onda suave salía con quiebros (6 de 22 partes ajustadas) y una ida y vuelta al final no quedaba marcada como ajustada.
- El vector dorado `Fit_ADrawnS_GivesTheGoldenStroke` está grabado de la implementación (el del ángulo recto está calculado a mano y es anterior a ella).
- Medida orientativa (Release, equipo de desarrollo, trazo de 1 km y 4.000 muestras, sonda temporal no guardada, antes de los dos últimos commits): suave 1,75 ms; con ruido de ±0,3 m 4,5 ms; temblor de ±0,6 m en cada muestra 17 ms.

**Decisiones propias**:
1. Decidido (2026-12-08). Qué es un quiebro: la curva pasa por cada vértice simplificado, con la tangente del círculo por él y sus vecinos, mientras no se aparte de sus tramos más que `tolerancia_trazo_libre_m`; donde no puede (o no cumple el radio), es un quiebro y se redondea con el radio mínimo. Sin parámetro nuevo de ángulo.
2. Decidido (2026-12-08). Un quiebro sin sitio para el radio mínimo se quita (de dos que se estorban, el más cerrado); los extremos del trazo no se mueven y lo que lo sustituye queda «ajustado». No se abre el arco como en los modos de curva, porque desplazaría el resto del trazo.
3. Decidido (2026-12-08). Todo quiebro redondeado queda «ajustado», aunque el arco no se aparte más que la tolerancia (lo pide CA-GEO006-2 con 45°).
4. Decidido (2026-12-08). «Tangencia ≤ 1 mm»: en cada junta, el cambio de dirección equivale como mucho a 1 mm de flecha de la más corta de las dos partes.
5. Decidido (2026-12-08). «Misma muestra»: a menos de `tolerancia_geometrica_m` de la anterior; un trazo que vuelve a su inicio sin apartarse más que la tolerancia es «sin trazo».
6. Tipos nuevos: `FreeStrokeLimits(CurveLimits, StrokeToleranceMm)` y `FittedStroke` (`Stroke` más `IsAdjusted(i)`); `Fit` devuelve `null` cuando no hay trazo.
7. Redondeo en enteros (`Exact`), sin `double` ni `GeoRound`, como en la historia 004; la flecha va al milímetro más cercano (en los modos de curva, hacia cero) para cumplir la tangencia.

**Desviaciones**: soak aplazado porque no existe SimCli (decisión del usuario). Versión del manifiesto de la historia actualizada de 2026-12-03c a 2026-12-07f y carpeta de tests corregida a `Geometry/`.

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `StrokeFitting.cs`, `Biarc.cs`, `Simplification.cs`, `StrokeFittingTests.cs`
Hecha por la misma sesión que implementó, sin agente de contexto limpio.
1. Un trazo cerrado (inicio = fin) no es tangente en el punto de cierre — Consecuencia: un círculo dibujado a mano tiene un pico donde se cierra — Propuesta: deuda (disparador: uniones y herramienta de caminos).
2. Con ruido de ±0,3 m salen «ajustadas» cerca del 40 % de las partes (157 de 394) — Consecuencia: el fantasma puede llenarse de etiquetas de ajuste — Propuesta: deuda (disparador: primera prueba jugable del trazo libre).
3. El ajuste rehace el trazo entero en cada llamada y un trazo de 1 km con ruido pasa de 2 ms — Consecuencia: la herramienta puede salirse del presupuesto del fantasma — Propuesta: deuda (disparador: historia de la herramienta de caminos, medida de CA-83).
4. Sin guarda para posiciones muy fuera del mapa (los productos `Int128` darían la vuelta sin avisar) — Consecuencia: ninguna con muestras del mapa — Propuesta: descartar.
5. `Biarc.cs` contiene también `Leg` y `Fillet`; `Distinct` repite la idea de `CurveModes.Coincide` (privado, fuera de los reclamos) — Consecuencia: ninguna — Propuesta: descartar.

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-004-modos-de-curva.md
- Desbloquea: herramienta de caminos (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: solo Simulation.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-08 · **Criterios**: 6 de 6 (el de rendimiento no tiene presupuesto propio; el coste se anota en TD-171)
**Desviaciones** (aceptadas por el usuario, 2026-12-08):
- Soak aplazado: no existe SimCli.
- De proceso: dos ediciones de código se hicieron con `sed`, contra `.claude/rules/shell.md`; resultado verificado con build, formato y tests.
- Redondeo en enteros en vez de `GeoRound`, que el manifiesto pide (decisión propia 7, como en la historia 004; TD-163).

**Evidencias**: tras traer `main` (956cec5f), build sin warnings, `dotnet format --verify-no-changes` limpio y `dotnet test TheGrass.sln` en verde (Simulation 3346/3346, Presentation 491/491). El historial muestra cada `test` antes que su `feat`.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (sugerencias 1 a 3 como TD-169 a TD-171; 4 y 5 descartadas) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Decisiones propias 1 a 5 de «Evidencias» (`StrokeFitting.cs`, `Biarc.cs`, `Simplification.cs`) · se quedan, 2026-12-08.
