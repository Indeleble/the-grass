# Historia 076: El coste del camino fantasma cabe en el presupuesto

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Borrador (falta diseñar el arreglo, contar archivos y pasar /story-readiness)
> **Capa**: Presentación
> **Tipo**: Lógica (rendimiento)
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: CA-H046-4. En Release, en el plano de CA-83 (1 km, 40 nodos), el fantasma tarda 4,1-4,2 ms de geometría (p95; límite 2 ms) y 2,8-2,9 ms de malla en CPU (límite 1 ms). Causa: todo el trazo redondeado es un solo tramo de 380 vértices y cada movimiento del cursor rehace la tira entera. Lo que lo parte en tramos cortos son los nodos de curva decididos el 2026-12-21 (historia por escribir) y la 056.

## Criterios de aceptación (borrador)
- [ ] CA-H076-1: al mover el cursor solo se rehacen el tramo fantasma y las uniones que toca (cierra la segunda mitad de CA-H046-3), con test sobre un contador de piezas.
- [ ] CA-H076-2: geometría ≤ 2 ms p95 y malla ≤ 1 ms por fotograma en Release en el plano de CA-83; lo dibujado sigue siendo exactamente lo que construye el clic (sin costura en el quiebro anterior).

## Archivos
Por contar. Si salen más de 5, se parte.

## Dependencias
- Depende de: 046a; probablemente de los nodos de curva y de la 056.
