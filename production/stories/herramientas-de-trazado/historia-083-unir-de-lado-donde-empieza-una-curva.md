# Historia 083: Unir de lado justo donde empieza una curva cerrada

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Borrador (medir primero el umbral por ancho; contar archivos)
> **Capa**: Simulación (geometría de uniones)
> **Tipo**: Lógica
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: CA-H078-5 (a+1°) y previa r612. `JunctionBuilder` rechaza con `overlap` una unión de 30° a 50° por el lado exterior de un arco de 90° de r = 3 m (a 1,5 m y 4 m de ancho); ya pasaba antes de la 078. Decisión del usuario (2026-12-22): **se permite**, alargando la esquina del cruce dentro de la curva.

## Criterios de aceptación
- [ ] CA-H083-1: medir y anotar el ángulo mínimo por ancho (1,5 m y 4 m) antes de tocar nada.
- [ ] CA-H083-2: con la unión a `union_angulo_min_grados + 1°` (según `data/`) por el lado exterior de un arco de 90° de radio mínimo, el plano es construible; activar el test omitido de la 078.

## Archivos
`src/Simulation/Geometry/JunctionBuilder.cs` y lo que salga; contar.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: punto del día 1 sin cambios.
