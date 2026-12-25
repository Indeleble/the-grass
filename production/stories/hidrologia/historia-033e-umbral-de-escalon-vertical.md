# Historia 033e: Desde qué desnivel una cara no deja pasar humedad

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista (2026-12-25, sesión r781: 4 archivos contados contra `4366270e`). En serie con vegetación 034 (mismos cuatro archivos y `HydrologyParametersTests.cs`)
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: historia/hidrologia-033e-escalon-vertical
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
`ClosedFaces.Derive` (021) pide `verticalStepMinUnits` y el valor no está en `data/` ni en la especificación (revisión de la 021, punto 1).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 15
**ADR**: ADR-0007 (aprobado) · **Ensamblado**: Simulation

## Criterios de aceptación
- [ ] `vertical_step_min_m` está en los datos de hidrología con esquema (mayor que 0, hasta 4) y llega a los parámetros tipados; un valor fuera de rango impide arrancar.
- [ ] El valor entra en la huella de los parámetros, como los demás.
- [ ] `[PREGUNTA: aplicada la recomendada: 0,5 m]` Con ese valor, un talud de obra con desniveles menores deja pasar la humedad y una pared de 0,5 m o más no.

## Fuera de alcance
- Usarlo (033a).

## Archivos
- data/water/hydrology/hydrology.jsonc
- data/water/hydrology/hydrology.schema.json
- src/Simulation/Water/HydrologyParameters.cs
- src/Content/HydrologyBinding.cs
- Test: tests/Simulation.Tests/Content/HydrologyParametersTests.cs (incluye el tercer criterio: `ClosedFaces.Derive` con el valor cargado, pasado a unidades de cota)

## Evidencias
**Tipo**: Datos · **Exigido**: test de carga y validación en verde.

## Dependencias
- Depende de: 021 (hecha). Desbloquea: 033a.
- Conflictos: en serie con vegetación 034 (los cuatro archivos de producción y `HydrologyParametersTests.cs`). No comparte archivos con hidrología 037 ni 039d ni con render 042.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Cambia la huella del contenido; nada lee aún el valor en la partida: comprobar el punto del día 1 a las 12:00.)
- [ ] /revisar-codigo aprobado.
