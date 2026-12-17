# Historia 021b: Guardado de uso, barro, agua de sitio y pasos de la rejilla

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r255-caminos-021b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), «Pendiente de arquitectura»
**Pruebas**: `pruebas.md` (en borrador), CA-55 (uso, barro, estados y agua de cada sitio)
**Requisitos**: TR-cam-009, TR-cam-011
**ADR**: ADR-0012 — Guardado (aprobado); ADR-0014 D3 (aprobado: `RouteGridStep` y `DailyChangeStep` son estado); ADR-0029 — raíz de composición (aprobado)
**Resumen del ADR**: se guardan el uso, el barro, el agua de cada sitio y los dos pasos de la rejilla; la rejilla de rutas se reconstruye.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Comprobado en el código (2026-12-16)**: `WearLayer`, `MudState`, `SiteWaterState` y `Passability` son `IHashableState` (`roads.wear`, `roads.mud`, `roads.site_water`, `roads.passability`) y ninguno es `ISavableState`.
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ISavableState`; nombres en inglés.
- Prohibido: guardar derivados.

## Criterios de aceptación
- [ ] CA-C021b-1: `WearLayer` es guardable; tras exportar e importar, el uso de cada celda y lo acumulado del día en curso son iguales y el hash es el mismo.
- [ ] CA-C021b-2: `MudState` es guardable; tras cargar, las celdas con barro y lo que les queda son iguales.
- [ ] CA-C021b-3: `SiteWaterState` es guardable; tras cargar, el agua de cada sitio es igual, incluida la histéresis (un sitio entre los dos umbrales sigue como estaba).
- [ ] CA-C021b-4: `Passability` es guardable; `RouteGridStep` y `DailyChangeStep` valen lo mismo tras cargar, y la rejilla reconstruida por `RebuildDerived` es igual a la incremental.
- [ ] CA-C021b-5: en los cuatro, cerrar un día tras cargar da el mismo hash que cerrarlo sin guardar, y una sección truncada se rechaza con `InvalidDataException`.

## Hash montado
No lo cambia: entran en la raíz con [montaje 019c](../montaje/historia-019c-uso-barro-rejilla-y-rescate-en-la-raiz.md). El soak solo se compara.

## Notas de implementación
- El registro en la raíz es de montaje 019c.

## Fuera de alcance
- La red (021a). El colono que cruza (rutas).

## Archivos (4 de producción)
- src/Simulation/Roads/WearLayer.cs
- src/Simulation/Roads/MudState.cs
- src/Simulation/Roads/SiteWaterState.cs
- src/Simulation/Roads/Passability.cs
- tests/Simulation.Tests/Roads/RoadStatesSavingTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --no-build --filter "FullyQualifiedName~RoadStatesSavingTests"`, con el test compilando y ningún cambio en `src/`. Falla la aserción `Assert.IsAssignableFrom<ISavableState>` de cada uno de los cuatro sistemas, por ejemplo en `ImpossibleSection_IsRejected`:
```
Assert.IsAssignableFrom() Failure: Value is an incompatible type
Expected: typeof(TheGrass.Simulation.Saving.ISavableState)
Actual:   typeof(TheGrass.Simulation.Roads.WearLayer)
...
Actual:   typeof(TheGrass.Simulation.Roads.SiteWaterState)
...
Actual:   typeof(TheGrass.Simulation.Roads.Passability)
```
(`MudState` falla igual, en los casos `roads.mud`.)
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna sin hacer. Hechas: 014, 015, 016 y 023. Puede ir en paralelo con la [021a](historia-021a-guardado-de-la-red.md): no comparten archivos.
- Desbloquea: [montaje 019c](../montaje/historia-019c-uso-barro-rejilla-y-rescate-en-la-raiz.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
