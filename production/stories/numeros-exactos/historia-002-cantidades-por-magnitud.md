# Historia 002: Cantidades en `long` por magnitud

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-numeros-002
> **Versión del manifiesto**: 2026-12-03d
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), sección «Pendiente de arquitectura»; criterios de ADR-0004 (D1, D2, «Criterios de validación» 10)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-01 (la suma de pasos es exacta en enteros)
**Requisitos**: TR-determinismo-004, TR-tiempo-002
**ADR**: ADR-0004 — Cantidades exactas y números deterministas (estado: aprobado); ADR-0021 D1 (estado: aprobado)
**Resumen del ADR**: volumen en cm³, masa en g, agua en 0,1 L y tiempo en ms, en `long` envuelto por magnitud y con aritmética `checked`; los tipos viven en `TheGrass.ModApi.Numerics`.
**Versión del ADR**: ADR-0004 2026-11-30; ADR-0021 2026-12-03
**Ensamblado**: ModApi
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: toda cantidad que se conserva o acumula es `long` en cm³, g, 0,1 L o ms; aritmética `checked`; intermedios en 128 bits.
- Obligatorio (`ModApi`): solo BCL; las cantidades viven en `TheGrass.ModApi.Numerics`, una sola implementación que `Simulation` usa; mismas prohibiciones numéricas y de azar que `Simulation`.
- Prohibido: acumular en `double`; mm³; `float`; paquetes externos; referenciar Godot, `Simulation`, `Content`, `Presentation` o `Game`; duplicar los tipos en `Simulation`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-N002-1: GIVEN dos valores de la misma magnitud (`Volume`, `Mass`, `WaterVolume`, `Duration`) WHEN se suman, restan y comparan THEN el resultado es exacto en la unidad mínima, y mezclar magnitudes no compila (cada una es un tipo distinto sin conversión implícita). — `Add_SameMagnitude_IsExactToTheUnit`, `Subtract_SameMagnitude_IsExactToTheUnit`, `Compare_SameMagnitude_OrdersByAmount`, `Operators_OnlyAcceptTheirOwnMagnitude`
- [x] CA-N002-2: GIVEN un resultado que no cabe en `long` WHEN se suma o resta THEN se lanza `OverflowException`; GIVEN una suma de 2,88e16 cm³ (el volumen de un mapa de 12 km) THEN no desborda. — `Add_ResultOutsideLong_ThrowsOverflowException`, `Subtract_ResultOutsideLong_ThrowsOverflowException`, `Add_ResultAtTheLimitsOfLong_DoesNotThrow`, `Add_VolumeOfATwelveKilometreMap_DoesNotOverflow`
- [x] CA-N002-3: GIVEN 1 unidad de `WaterVolume` WHEN se convierte a volumen THEN son exactamente 100 cm³. — `ToVolume_WaterVolume_IsOneHundredCubicCentimetresPerUnit`, `ToVolume_ResultOutsideLong_ThrowsOverflowException`
- [x] CA-N002-4: GIVEN 1.440 duraciones de 60.000 ms WHEN se suman THEN dan exactamente 86.400.000 ms. — `Add_OneThousandFourHundredFortyMinutes_IsExactlyOneDay`
- [x] CA-N002-5 (decisión del usuario, 2026-12-04): GIVEN `default` de cada magnitud THEN vale 0 en su unidad; GIVEN 3 − 5 de la misma magnitud THEN el resultado es −2 y es un valor válido (los tipos llevan signo para diferencias y balances; impedir existencias negativas es del sistema dueño). Solo el desbordamiento lanza `OverflowException`. — `Default_IsZeroInItsUnit`, `Subtract_LargerFromSmaller_IsAValidNegativeAmount`
- [x] Determinismo: el resultado de sumar la misma lista en cualquier orden es idéntico. — `Add_SameListInAnyOrder_GivesTheSameTotal` (sin desbordamiento en las sumas parciales; ver Decisiones propias)
- [x] Rendimiento: sin impacto esperado — tipos de valor sin asignaciones. — por construcción: `readonly record struct` de un `long`; sin medición

## Notas de implementación
- Un envoltorio `readonly record struct` por magnitud (decisión del usuario, ADR-0004 pregunta 4). Namespace `TheGrass.ModApi.Numerics`.
- Aritmética `checked` explícita. Longitudes, cotas y tamaño de celda son de ADR-0008 (Núcleo).
- Sin valores de balance: las unidades mínimas son constantes técnicas (comentario que lo justifique).

## Fuera de alcance
- Historia 003: acumulador. Historia 004: reparto. Épica registro-de-contenido: convertir el texto de `data/` a unidad mínima.

## Archivos
- src/ModApi/Numerics/Volume.cs
- src/ModApi/Numerics/Mass.cs
- src/ModApi/Numerics/WaterVolume.cs
- src/ModApi/Numerics/Duration.cs
- tests/Simulation.Tests/Numerics/QuantityTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Numerics/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~QuantityTests"`, con solo las firmas (cuerpos con `NotImplementedException`):
```
Subtract_ResultOutsideLong_ThrowsOverflowException(magnitude: "Duration", left: 0, right: -9223372036854775808)
   Expected: typeof(System.OverflowException)
   Actual:   typeof(System.NotImplementedException)
   at TheGrass.ModApi.Numerics.Duration.op_Subtraction(Duration left, Duration right)
ToVolume_ResultOutsideLong_ThrowsOverflowException(tenthsOfLitre: -92233720368547759)
   at TheGrass.ModApi.Numerics.WaterVolume.ToVolume()
Con error! - Con error: 77, Superado: 4, Omitido: 0, Total: 81
```
Fallan con `NotImplementedException`: `Add_*`, `Subtract_*`, `Compare_*`, `ToVolume_*` y `Default_IsZeroInItsUnit`. Los 4 que ya pasan son `Operators_OnlyAcceptTheirOwnMagnitude`: guarda estructural de «mezclar magnitudes no compila», que las propias firmas cumplen; no prueba comportamiento.
**Verde final** (lo rellena /dev-story):
`dotnet build`: 0 advertencias, 0 errores · `dotnet format --verify-no-changes`: sin cambios · `dotnet test tests/Simulation.Tests`: `Con error: 0, Superado: 125, Omitido: 0, Total: 125`.
Refactor: no hace falta; las cuatro estructuras se parecen porque cada magnitud es un tipo distinto (ADR-0004), y una base genérica sería más compleja que lo repetido.
Refactor de los tests tras `/revisar-codigo` (decisión del usuario, 2026-12-04), sin cambio de comportamiento: lista de magnitudes en una sola fuente y nombres más claros en `QuantityTests.cs`; build y formato limpios, 125 tests en verde.

## Desviaciones
- Implementada por la propia sesión, sin `godot-csharp-specialist`: `sesiones.md` («Sin subagentes por defecto»).
- Soak aplazado hasta que exista SimCli. No se ha ejecutado ninguna ejecución headless.
- Manifiesto actualizado en la historia de 2026-12-03c a 2026-12-03d (decisión del usuario, 2026-12-04).
- ADVISORY: la implementación usó un script de Python y comandos encadenados, contra `.claude/rules/shell.md`.

## Decisiones propias
- (decisión del usuario, 2026-12-04) Solo `+`, `-`, `<`, `>`, `<=`, `>=` (más la igualdad del `record`): sin `IComparable<T>`, así que ordenar una lista de cantidades exige dar el criterio; sin negación, `Zero`, producto por `Ratio` ni suma de colecciones (`src/ModApi/Numerics/*.cs`).
- (decisión del usuario, 2026-12-04) La conversión se llama `WaterVolume.ToVolume()`, lanza `OverflowException` si no cabe y no existe la inversa, que perdería el resto (`WaterVolume.cs`).
- (decisión del usuario, 2026-12-04) Con cantidades con signo cerca de los límites de `long`, una suma parcial puede desbordar en un orden y no en otro: la independencia del orden vale para el total cuando ninguna suma parcial desborda. No se añade suma en 128 bits.

## Preguntas abiertas
Ninguna: las tres de «Decisiones propias» se resolvieron en `/story-done` (2026-12-04).

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-013-mover-ratio-a-modapi.md
- Desbloquea: production/stories/registro-de-contenido/historia-006-cantidades-desde-texto.md

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — sin soak hasta que exista SimCli (desviación aceptada por el usuario, 2026-12-04)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A: no cambia nada visible
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 7 de 7 (aplazados: ninguno; el de rendimiento, por construcción y sin medición) · **Desviaciones**: sin soak hasta que exista SimCli (aceptada por el usuario); ADVISORY: script de Python y comandos encadenados contra `shell.md`; implementada sin `godot-csharp-specialist` · **Evidencias**: `tests/Simulation.Tests/Numerics/QuantityTests.cs`; build sin advertencias, formato sin cambios y 125 de 125 tests en verde (comprobado al cerrar); `3e7c71e` (test) anterior a `b69bfe6` (feat); sin soak ni capturas
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (2026-12-04), sin cambios obligatorios; las tres sugerencias de los tests se aplicaron como refactor (`b76dbae`, sin cambio de comportamiento) · **Captura revisada por**: N/A
**Aviso de la revisión**: sin `IComparable<T>`, ordenar cantidades sin comparador lanza en ejecución. El usuario lo resuelve con la historia nueva numeros-exactos 014 (ya en `main`).

## Decisiones fuera del diseño
- Las cantidades solo tienen `+ - < > <= >=` e igualdad (`src/ModApi/Numerics/*.cs`) · se queda, 2026-12-04; la comparación sin comparador pasa a la historia 014
- `WaterVolume.ToVolume()` lanza `OverflowException` si no cabe y no existe la inversa (`src/ModApi/Numerics/WaterVolume.cs`) · se queda, 2026-12-04
- Cerca de los límites de `long`, la independencia del orden de suma vale para el total solo si ninguna suma parcial desborda; sin 128 bits (`src/ModApi/Numerics/*.cs`) · se queda, 2026-12-04
