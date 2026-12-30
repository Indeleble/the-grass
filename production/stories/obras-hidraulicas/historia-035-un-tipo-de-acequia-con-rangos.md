# Historia 035: Un solo tipo de acequia, con rangos de ancho y de hondo

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH8
> **Estado**: En curso
> **Capa**: Núcleo (datos)
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r1173-tipo
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (r1173: en curso)

## Contexto
**Origen**: decisiones del usuario del 2026-12-29: ancho y hondo libres de 0,2 a 1 m, por defecto 0,5 × 0,5; pendiente 0 por defecto; corte máximo de 1,5 m. Fuente: [propuesta](../../../docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md), §6.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 1 y «Parámetros».
**Pruebas**: CA-53 (la parte de la validación).
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0020 (aprobado), D2, D10 y nota del 2026-12-29; ADR-0026 (aprobado), nombres.
**Ensamblados**: Simulation, Content y datos · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código)
- `ditch_types.jsonc` trae `narrow` y `wide`, cada uno con `ditch_width_m`, `ditch_depth_m`, `max_ditch_depth_m` 1,2, `default_ditch_slope_m_m` 0,003 y `min_ditch_curve_radius_m`.
- `DitchType` (`src/Simulation/HydraulicWorks/DitchType.cs`) da `WidthCm`, `DepthUnits`, `MaxDepthUnits`, `DefaultSlope` y `MinCurveRadiusMm`. `DitchBed` y `BuildDitchHandler` leen los dos primeros: **conservan el nombre y pasan a ser el valor por defecto**, para no tocar esos dos archivos hasta la 040.

## Criterios de aceptación
- [ ] La tabla trae un tipo, `earth`, con `min_ditch_width_m` 0,2, `max_ditch_width_m` 1, `default_ditch_width_m` 0,5, `min_ditch_depth_m` 0,2, `max_chosen_ditch_depth_m` 1, `default_ditch_depth_m` 0,5, `min_ditch_intake_depth_m` 0,05, `max_ditch_depth_m` 1,5, `default_ditch_slope_m_m` 0 y `min_ditch_curve_radius_m` 2. Test antes (aserción que falla: la tabla cargada tiene 2 tipos y se espera 1, `earth`).
- [ ] `DitchType` da también mínimos y máximos de ancho y hondo y la toma mínima, en cm y en 0,1 mm.
- [ ] La validación rechaza, nombrando la clave: mínimo > defecto o defecto > máximo (ancho y hondo), `max_chosen_ditch_depth_m` > `max_ditch_depth_m`, y los rangos de la especificación (ancho y hondo 0,2–1; tope 0,5–3; pendiente 0–0,05, con 0 admitido; toma mínima 0,05–0,2; radio 2–50). Un caso por regla.
- [ ] Un mod de datos puede añadir un segundo tipo válido (test).
- [ ] Los tests y el arnés que usaban `narrow` y `wide` pasan a `earth` con el ancho y el hondo puestos a mano donde los comprueban, **sin cambiar sus valores esperados** de agua.
- [ ] Se comprueba el hash del día 1 a las 12:00 (hoy `53c88b320adbd892`). Si cambia por el contenido, se renueva aquí, una vez, y se anota.

## Archivos
Producción: 4 (≤ 5).
- data/water/hydraulic_works/ditch_types.jsonc
- data/water/hydraulic_works/ditch_types.schema.json
- src/Simulation/HydraulicWorks/DitchType.cs
- src/Content/DitchTypeBinding.cs
Tests: `tests/Simulation.Tests/Content/DitchTypeBindingTests.cs`, `HydraulicWorks/BuildDitchTests.cs`, `HydraulicWorks/DitchesTests.cs`, `Water/ChannelFidelityTests.cs`, `Session/SessionDitchesValleyTests.cs`; `tests/WaterGpu.Harness/ChannelWaterMaps.cs`.

`[PREGUNTA: aplicada la recomendada: `schema_version` sigue en 1 y no hay migración, porque el juego no se ha publicado y ningún mod usa la tabla]`

## Fuera de alcance
- Que el jugador elija el tamaño ([039](historia-039-estado-y-guardado-con-tamano-y-bocas.md), [040](historia-040-construir-acequia-con-tamano-y-toma.md)) y los pasos de los botones ([015a](historia-015a-paso-de-pendiente-de-la-acequia.md)).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cuatro.

## Qué cambia en el hash, la huella y el soak
El hash del contenido. Ninguna partida tiene acequias, así que el estado no cambia. Lentas de `Content`, `Session` y `SimCli`.

## Dependencias
- Depende de: nada (la especificación ya está cambiada).
- Desbloquea: 039.
- En serie con: 010 y 034, si amplían `ChannelFidelityTests.cs`.

## Evidencias
**Tipo**: Datos · **Exigido**: tests de carga y validación en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DitchTypeBindingTests"`, con solo las propiedades nuevas declaradas (a cero) y la tabla sin tocar:
```
BaseData_TheOnlyType_IsEarthWithTheApprovedValues
  Assert.Equal() Failure: Values differ
  Expected: 1
  Actual:   2
Load_TypeWithoutAParameter_IsRejectedNamingIt(key: "min_ditch_width_m")
  Assert.Contains() Failure: Filter not matched in collection
Load_ValuesOutOfOrder_AreRejectedNamingTheTypeAndTheParameter(key: "max_ditch_depth_m", value: 0,99)
  Assert.Single() Failure: The collection was empty
```
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
