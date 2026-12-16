# Historia 018: Infiltración en dos clases

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/hidrologia-018-infiltracion
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F2
**Pruebas**: `pruebas.md` (en borrador), CA-09a, CA-09b, CA-09c, CA-09d, CA-29, CA-42
**Requisitos**: TR-agua-017
**ADR**: ADR-0013 — Humedad y acuífero (aprobado), D3, D4
**Resumen del ADR**: la de la tormenta es un evento (el exceso queda como lluvia pendiente); la de la lámina que ya hay es una tasa lenta por subpaso. W va en 0,1 L / 65.536 más un resto.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo enteros; traspasos de 0,1 L enteros con resto por celda.
- Prohibido: descartar un resto; `float`.
- Límite: sin despacho aparte para la lluvia pendiente.

## Criterios de aceptación
- [x] CA-09a a CA-09d y CA-29: valores de F2, igual con 15 y 90 días por estación. — `Storm_OfTheExampleOfF2_…`, `Storm_OnAFullLayer_…`, `Sheet_ShallowerThanCapacityAndRoom_…`, `Sheet_UnderARoad_…`
- [x] CA-42: en el primer paso de la tormenta I entra en W y el exceso queda pendiente y se vierte con el hietograma, suma exacta; una lámina permanente infiltra por subpaso con capacidad × `factor_calendario`. — `Sheet_Standing_…`, `Storm_Excess_…`
- [x] Balance exacto con lámina, W, restos y pendiente. — `Balance_OfSheetSoilRemaindersAndPendingRain_IsExact`
- [x] D19 (2026-12-12): la infiltración actúa también en las celdas de trozos que la superficie no calcula (películas, historia 040): el resultado es el mismo que calculando todos los trozos. — `Sheet_InChunksTheSurfaceDoesNotCompute_…`

## Notas de implementación
- `factor_infiltracion_camino`, cobertura y `mejora_veg` llegan como argumentos (caminos y vegetación sin implementar: 1, 0 y el dato provisional).

## Fuera de alcance
- 020: evaporación y percolación.

## Archivos
- src/Simulation/Water/Infiltration.cs
- src/Simulation/Water/SoilWater.cs
- src/Simulation/Water/StormRain.cs
- tests/Simulation.Tests/Water/InfiltrationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~InfiltrationTests"`, solo con las firmas: 15 de 15 fallan con `System.NotImplementedException`.
**Verde final** (lo rellena /dev-story): `InfiltrationTests` y `StormRainTests` en verde. Rápidas: Presentation 1303/1303, Simulation 7409/7409. Lentas de `Water`: 16/16. `dotnet format --verify-no-changes` limpio. Sin /soak-test (orden de la sesión).

## Desviaciones y decisiones
- El resto de la celda es agua ya salida de la lámina (0,1 L enteros) que la capa aún no ha tomado, o sobrante de la tormenta: la capa gana exactamente lo que dan capacidad y tiempo, en unidades f, sin descartar nada.
- La lluvia pendiente que quede cuando empieza otra tormenta se suma a su exceso y se vierte con el nuevo hietograma.
- `mejora_veg`, cobertura, factor de camino y umbral de agua visible llegan como argumentos (`InfiltrationConditions`); `mejora_veg` no está en `data/` (su dueño es vegetación).
- CA-29: la tormenta no recibe ningún factor de calendario; los subpasos lentos reciben los días naturales ya calculados (022).
- Nada se monta en la partida: la lluvia uniforme de `StormRain.At` sigue igual hasta la historia 032, que tiene que sustituirla por este vertido.

## Dependencias
- Depende de: production/stories/hidrologia/historia-014-lluvia-de-la-tormenta.md; historia-017-capas-derivadas-del-suelo.md
- Desbloquea: historias 020 y 024 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `Infiltration.cs`, `SoilWater.cs`, `StormRain.cs` (la hizo la misma sesión)
1. El vertido escribe en la lámina fuera de la entrada del paso del solver — Consecuencia: si 032 lo cablea así, el agua vertida en un trozo inactivo no lo reactiva y se queda quieta; además, sumar `StormRain.At` duplicaría la lluvia — Propuesta: deuda (disparador: historia 032; en GPU, 039, fundido en la entrada de lluvia).
2. `SoilWater` (agua, restos, exceso y pendiente) no está aún en el hash ni en el guardado — Consecuencia: al montarlo, cargar perdería el agua del suelo — Propuesta: deuda (disparador: historia 033).
3. Cada subpaso y cada paso de tormenta recorren todas las celdas en un hilo — Consecuencia: coste desconocido en la gemela con mapas grandes — Propuesta: medir con SimCli al montar (032).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
