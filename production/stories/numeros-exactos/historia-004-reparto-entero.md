# Historia 004: Reparto entero que conserva el total

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/numeros-exactos-004-reparto-entero
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), sección «Pendiente de arquitectura»; criterios de ADR-0004 (D3, «Criterios de validación» 7)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-09 (diferencia 0 entre calcular de una vez y por partes)
**Requisitos**: TR-determinismo-004
**ADR**: ADR-0004 — Cantidades exactas y números deterministas (estado: aprobado)
**Resumen del ADR**: repartir un total entre partes usa un reparto entero cuya suma es el total por construcción, con las partes en orden fijo.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: ninguna división pierde el resto; intermedios en 128 bits.
- Prohibido: resolver por el orden de un contenedor no estable; `double` en cantidades.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-N004-1: GIVEN un total 100 y pesos (1, 1, 1) WHEN se reparte THEN las partes suman 100 exactamente, ninguna difiere de otra en más de 1 y el resultado es el mismo en cada ejecución.
- [ ] CA-N004-2: GIVEN totales y pesos generados con una secuencia fija de casos (incluidos total 0, pesos 0 intercalados y totales cercanos a `long.MaxValue`) THEN la suma de las partes es siempre el total y una parte de peso 0 recibe 0.
- [ ] CA-N004-3: GIVEN una lista vacía de pesos, todos los pesos 0 o algún peso negativo con total distinto de 0 THEN se lanza una excepción; GIVEN un total negativo THEN también.
- [ ] Determinismo: el reparto depende solo del total y de los pesos en su orden.
- [ ] Rendimiento: sin impacto esperado — sin asignaciones (partes en un `Span<long>` del llamador).

## Notas de implementación
- `Apportion` se queda en `TheGrass.Simulation.Numerics` (ADR-0021 D1: un mod no la necesita).
- `Apportion.Split(total, weights, parts)`. A qué parte va el resto se documenta junto al método y no cambia después (cambia partidas).
- Un total negativo se rechaza: ninguna regla de ADR-0004 lo pide.

## Fuera de alcance
- Reglas de destino de un resto de cada sistema (TR-recur-002, TR-alm-002).

## Archivos
- src/Simulation/Numerics/Apportion.cs
- tests/Simulation.Tests/Numerics/ApportionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Numerics/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-001-ratio-exacto.md
- Desbloquea: Ninguna en estas tres épicas

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
