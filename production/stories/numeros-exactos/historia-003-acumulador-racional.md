# Historia 003: Acumulador racional sin deriva

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/numeros-exactos-003-acumulador-racional
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 4 (k = `factor_calendario` = 1461/240)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-09
**Requisitos**: TR-tiempo-009, TR-tiempo-002
**ADR**: ADR-0004 — Cantidades exactas y números deterministas (estado: aprobado); ADR-0021 D1 (estado: aprobado)
**Resumen del ADR**: `RationalAccumulator` guarda un resto entero por puesto o acto; es el mismo tipo para tiempo, procesos y recursos, y vive en `TheGrass.ModApi.Numerics`.
**Versión del ADR**: ADR-0004 2026-11-30; ADR-0021 2026-12-03
**Ensamblado**: ModApi
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: k con `RationalAccumulator`; su resto es estado y entra en hash y guardado; ninguna división pierde el resto; `checked` e intermedios en 128 bits.
- Prohibido: acumular en `double`.
- Límite: una división entera por acto.

## Criterios de aceptación
- [ ] CA-N003-1: GIVEN el factor 1461/240 WHEN se hacen n actos de 1 unidad, para cada n hasta 10⁷ THEN lo entregado en total es exactamente ⌊n·1461/240⌋ y cada acto entrega 6 o 7.
- [ ] CA-N003-2: GIVEN un solo `Take(1_000_000_000, 1461/240)` THEN entrega ⌊10⁹·1461/240⌋ = 6.087.500.000 con resto 0.
- [ ] CA-N003-3: GIVEN un acumulador a mitad de una serie WHEN se reconstruye otro desde su `Remainder` THEN los dos entregan la misma secuencia; GIVEN un resto fuera de [0, denominador) al reconstruir THEN se rechaza.
- [ ] CA-N003-4: GIVEN `cantidad × numerador` mayor que `long.MaxValue` pero con cociente que cabe THEN el resultado es exacto; si el cociente no cabe, excepción.
- [ ] CA-N003-5 (decisión del usuario, 2026-12-04): GIVEN un resto fuera de [0, denominador) al reconstruir THEN `ArgumentOutOfRangeException`; GIVEN un cociente que no cabe en `long` THEN `OverflowException`; GIVEN `default` THEN es un acumulador con resto 0 (como uno nuevo); GIVEN `Take` con cantidad negativa THEN `ArgumentOutOfRangeException` (un acto entrega y no devuelve; los ajustes se hacen con la resta de cantidades).
- [ ] Determinismo: la misma serie de actos da la misma secuencia de entregas y de restos.
- [ ] Rendimiento: sin impacto esperado — una división entera por acto.

## Notas de implementación
- Tras n actos con el mismo factor, lo entregado es ⌊n·num/den⌋. El resto forma parte del estado de quien lo usa: el tipo debe permitir exportarlo y reconstruirlo.
- El factor entra como parámetro (`Ratio`); su valor vive en `data/` y lo lee el sistema dueño.
- El caso del agua del suelo (resto de denominador 65 536, nota de ADR-0004) no es de esta historia.
- El criterio de validación 6 de ADR-0004 pide la propiedad hasta 10⁹: en la batería se llega a 10⁷ y a 10⁹ con la forma cerrada.

## Fuera de alcance
- Serialización y hash del resto (épicas bucle-y-hash y guardado-y-carga).

## Archivos
- src/ModApi/Numerics/RationalAccumulator.cs
- tests/Simulation.Tests/Numerics/RationalAccumulatorTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Numerics/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-012-ratio-default-cero.md (y, por ella, de la 013 y la 001)
- Desbloquea: Ninguna en estas tres épicas

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
