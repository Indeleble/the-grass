# Historia 020: Cubo del suelo: evaporación, plantas y percolación

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/hidrologia-020-cubo-del-suelo
> **Versión del manifiesto**: 2026-12-12b (implementada con 2026-12-08b)
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F3 y F4
**Pruebas**: `pruebas.md` (en borrador), CA-10a, CA-10b, CA-10c, CA-10d, CA-10e, CA-10f, CA-13a, CA-13b, CA-13c, CA-13d, CA-45
**Requisitos**: TR-agua-017
**ADR**: ADR-0013 — Humedad y acuífero (aprobado), D5, D12
**Resumen del ADR**: cubo exponencial por subpaso; la evaporación libre se aplica en cada subpaso con resto por celda.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la misma aritmética entera que tendrá el sombreador.
- Prohibido: `float`; subir los subpasos para ganar precisión.
- Límite: sin presupuesto propio en la gemela.

## Criterios de aceptación
- [ ] CA-10a: E, T, P y W del escenario de F3, cada uno con error ≤ 0,02 × máx(|referencia|, 5 mm) con 4 subpasos por día natural, donde la referencia es el mismo cubo calculado en el test en `double` con 1.000 subpasos (criterio de validación de ADR-0013). `[PREGUNTA: aplicada la recomendada: el ± 0,001 de CA-10a es de la fórmula de un golpe y el cubo exponencial no lo alcanza]`
- [ ] CA-10f: P = 10 y W = 20 = W_campo, con la misma tolerancia; W nunca baja de W_campo por percolación.
- [ ] CA-10b: W = 0 y las salidas suman exactamente 3 mm.
- [ ] CA-10c a CA-10e: más vegetación nunca percola menos; sin percolación bajo la capacidad de campo ni con el acuífero lleno.
- [ ] CA-13a a CA-13c y CA-45: evaporación libre o de suelo según haya lámina en ese subpaso; nunca negativa.
- [ ] CA-13d: `cobertura_orilla` como media en `radio_orilla_m` de las celdas sin agua visible.
- [ ] D19 (2026-12-12): la evaporación libre seca también las películas de los trozos que la superficie no calcula (historia 040), con el mismo resultado que calculando todos los trozos.

## Notas de implementación
- Cobertura, T_plantas y sombras llegan como argumentos (vegetación sin implementar).
- CA-13d puede pasar a una historia aparte si no cabe.

## Fuera de alcance
- 021: lateral. 023: acuífero.

## Archivos
- src/Simulation/Water/SoilBucket.cs
- src/Simulation/Water/OpenWaterEvaporation.cs
- src/Simulation/Water/ShoreCover.cs
- tests/Simulation.Tests/Water/SoilBucketTests.cs
- tests/Simulation.Tests/Water/OpenWaterEvaporationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: commit ec5aec4d; no compilaba (tipos `SoilBucket`, `OpenWaterEvaporation` y `ShoreCover` sin implementar).
**Verde final**: `SoilBucketTests` y `OpenWaterEvaporationTests` en verde; rápidas y `Water` en verde; build sin warnings; `dotnet format` limpio. Sin soak (hash de partida sin cambios: nada lo usa aún).

## Revisión de código
Fecha: 2026-12-15 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: SoilBucket.cs, OpenWaterEvaporation.cs, ShoreCover.cs
1. Corregido: constante `Unit` sin uso en SoilBucket y literal «et0_mm_dia» en comentarios (lo detectó SpanishRemnantsTests) — arreglado en el commit de cierre.
2. D19 (películas de los trozos que la superficie no calcula, historia 040) no se implementa aquí: depende de la 040 — Consecuencia: la evaporación libre solo toca la lámina de `WaterState` hasta que exista la 040 — Propuesta: deuda (disparador: historia 040).
3. CA-13d: `ShoreCover.At` recorre el radio por celda en cada subpaso — Consecuencia: coste en mapas grandes — Propuesta: medir con SimCli.

## Dependencias
- Depende de: production/stories/hidrologia/historia-017-capas-derivadas-del-suelo.md; historia-018-infiltracion-en-dos-clases.md; historia-019-tablas-phi-y-psi.md
- Desbloquea: historia 021 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
