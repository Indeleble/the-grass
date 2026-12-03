# Historia 010: Coste de la publicación con 1.000 colonos sintéticos

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/publicacion-a-la-vista-010-coste-de-la-publicacion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md` (estado: aprobado), «Pendiente de arquitectura»
**Pruebas**: criterios de ADR-0010 (validación 1, 2 y 4)
**Requisitos**: TR-capas-005
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado), «Rendimiento»
**Resumen del ADR**: copia por paso ≤ 0,3 ms p99 con 1.000 colonos; el cierre del día añade ≤ 10 ms con fichas y una capa activa; a 50x la simulación no espera nunca al conjunto.
**Versión del ADR**: 2026-12-01
**Ensamblado**: tools (SimCli)
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: SimCli acepta `--seed` y `--days`.
- Prohibido: leer reloj dentro de un paso (se mide desde fuera).
- Límite: publicación ≤ 0,3 ms p99; cierre del día ≤ 10 ms adicionales (tope propio, separado de los 50 ms).

## Criterios de aceptación
- [ ] CA-PUB010-1: GIVEN 1.000 colonos sintéticos con recorridos WHEN SimCli corre con publicación activada THEN informa el p99 de la fase 7 y es ≤ 0,3 ms.
- [ ] CA-PUB010-2: GIVEN fichas diarias sintéticas y una capa diaria activa de 4 km WHEN se cierra el día THEN la fase 7 añade ≤ 10 ms respecto de sin publicación.
- [ ] CA-PUB010-3: GIVEN ritmo equivalente a 50x durante 10 minutos con una vista falsa THEN contador de esperas = 0 y el número de fusiones queda registrado.
- [ ] Determinismo: el hash con la opción de medir es el mismo que sin ella.
- [ ] Rendimiento: las tres cifras de arriba; si una no cabe, se para y se consulta (no se relaja el presupuesto).

## Notas de implementación
- Criterio de validación 3 (cambio de estación con 10⁶ plantas) es de la épica de vegetación; el 10 (lámina en tormenta), de la del agua.

## Fuera de alcance
- Optimizar lo que no cumpla: historia nueva.

## Archivos
- tools/SimCli/PublicationBenchmark.cs
- tools/SimCli/SyntheticPublishers.cs
- tools/SimCli/Program.cs
- tests/Simulation.Tests/Publicacion/PublicationPoolStressTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test de esperas = 0 escrito antes y en verde; salida de SimCli con las tres medidas en el informe de la historia; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-004-interes-de-la-vista-y-capas-diarias.md; production/stories/publicacion-a-la-vista/historia-007-marcos-de-colonos-y-recorrido.md; épica bucle-y-hash (SimCli)
- Desbloquea: ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
