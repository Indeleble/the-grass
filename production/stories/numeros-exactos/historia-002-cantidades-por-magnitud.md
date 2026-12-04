# Historia 002: Cantidades en `long` por magnitud

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/numeros-exactos-002-cantidades-por-magnitud
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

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
- Prohibido: acumular en `double`; mm³.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-N002-1: GIVEN dos valores de la misma magnitud (`Volume`, `Mass`, `WaterVolume`, `Duration`) WHEN se suman, restan y comparan THEN el resultado es exacto en la unidad mínima, y mezclar magnitudes no compila (cada una es un tipo distinto sin conversión implícita).
- [ ] CA-N002-2: GIVEN un resultado que no cabe en `long` WHEN se suma o resta THEN se lanza `OverflowException`; GIVEN una suma de 2,88e16 cm³ (el volumen de un mapa de 12 km) THEN no desborda.
- [ ] CA-N002-3: GIVEN 1 unidad de `WaterVolume` WHEN se convierte a volumen THEN son exactamente 100 cm³.
- [ ] CA-N002-4: GIVEN 1.440 duraciones de 60.000 ms WHEN se suman THEN dan exactamente 86.400.000 ms.
- [ ] CA-N002-5 (decisión del usuario, 2026-12-04): GIVEN `default` de cada magnitud THEN vale 0 en su unidad; GIVEN 3 − 5 de la misma magnitud THEN el resultado es −2 y es un valor válido (los tipos llevan signo para diferencias y balances; impedir existencias negativas es del sistema dueño). Solo el desbordamiento lanza `OverflowException`.
- [ ] Determinismo: el resultado de sumar la misma lista en cualquier orden es idéntico.
- [ ] Rendimiento: sin impacto esperado — tipos de valor sin asignaciones.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-013-mover-ratio-a-modapi.md
- Desbloquea: production/stories/registro-de-contenido/historia-006-cantidades-desde-texto.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
