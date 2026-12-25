# Historia 074: Los extremos del plano que se unen entre sí comparten una parada

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (2026-12-24, sesión r759: el defecto sigue en `main` `9b27c417`; 069 integrada; 4 archivos de producción contados)
> **Capa**: Simulación (topología del plano)
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25 (r769: recontados contra `main` `f39cc591`, siguen 4 y ninguno lo reclama otra sesión; comparte `SectionResolver.cs` y `RoadPlanTopology.cs` con la 075: en serie, la 074 primero)

## Contexto
**Origen**: repaso r573 de la previa de la 069 (`production/informes/revisiones/previa-r566-069.md`), riesgo residual de m4; TD-531. Cuando un extremo del plano se une al extremo de otro tramo del plano, y ese otro extremo se une a un tercer tramo del plano (o al primero), se usa el punto dibujado y no la parada resuelta: `separacion_nodos` a 0 m (cruce en X con imán sobre una calle nueva oblicua) o a ~1 m (extremos cercanos sin imán). Rechazo seguro, sin red corrupta.
**Especificación**: `interfaz/herramientas-de-trazado` regla 11 «Unión de extremos» (aprobada). **ADR**: ADR-0016 D10 (aprobado).

## Criterios de aceptación
- [ ] CA-H074-1: cruce en X con dos trazos sobre una calle nueva oblicua del plano, con el imán activo → una sola parada compartida, plano construible. Test en los dos órdenes de trazos.
- [ ] CA-H074-2: dos extremos del plano a menos de 1,5 m sin imán → una sola parada, construible. Test en los dos órdenes.
- [ ] CA-H074-3: prioridad fija de la parada del grupo: red; después, pie sobre un tramo del plano; después, punto dibujado. En el empate, el menor (sección, extremo).
- [ ] CA-H074-4: el resultado no depende del orden en que se resuelven los tramos; aritmética entera; hash del día 1 sin cambios.

## Archivos
Producción: 4, contados contra `main` en `9b27c417`:
- `src/Simulation/Roads/SectionEnds.cs`
- `src/Simulation/Roads/SectionResolver.cs`
- `src/Simulation/Roads/RoadPlanTopology.cs` (la pasada de grupos va entre la resolución de los extremos y `Resolve`, líneas 59-61)
- `src/Simulation/Roads/PlanEndGroups.cs` (nuevo: unión de conjuntos)

**Lo que falla hoy**: `SectionEnds.cs:186-192` resuelve el extremo ajeno sin el plano (`withThePlan: false`), así que, si ese extremo se une a su vez a otro tramo del plano, devuelve el punto dibujado y `OnThePlan` (`:170-182`) usa dos paradas distintas. Con dos extremos cercanos, cada uno toma el punto dibujado del otro.

## Fuera de alcance
El pie a 1 mm sobre un tramo propio oblicuo de la 043.

## Dependencias
- Depende de: 069 (integrada).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
