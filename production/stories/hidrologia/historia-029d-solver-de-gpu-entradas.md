# Historia 029d: Solver de GPU: entradas del paso

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r124-gpu (sobre la 029 y montaje 018, aparcada por D66)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa: permiso del usuario** (`src/WaterGpu/`, el mismo de la 029).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), Pendiente de arquitectura
**Pruebas**: revisión previa `production/informes/revisiones/gpu-equivalencia-2026-12-13.md` (E2, B2, I2, I5); tests de la historia 006 y sondas P2 y P9 de `codigo-agua-adversaria-2026-12-12.md`
**Requisitos**: TR-agua-003, TR-agua-014
**ADR**: ADR-0001 — Método del agua (aprobado), D4, D13; ADR-0004 — Cantidades exactas y números deterministas (aprobado), D10
**Resumen del ADR**: las cuentas enteras del paso son exactas y las mismas en la gemela y en la GPU; no hay tolerancia.
**Versión del ADR**: ADR-0001 2026-11-29 (con sus notas); ADR-0004 2026-11-30
**Decisiones**: D41 (enteros de 64 bits emulados con dos palabras de 32; no se exige `shaderInt64`) y D42 (historia propia para las entradas) del 2026-12-12
**Ensamblado**: WaterGpu
**APIs de Godot**: `RenderingDevice`, búferes de almacenamiento, `compute` GLSL (verificar con Context7 en 4.7.2 antes)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cada cambio del núcleo, a la vez en gemela y GPU.
- Prohibido: leer `data/`, decidir subpasos, ordenar entradas.
- Límite: 4 ms de GPU por fotograma a 60 fps.

## Criterios de aceptación
- [x] CA-HID029d-1 (E2, exacto): con el mismo estado cargado en los dos solvers y un paso en el que no se mueve agua (mapa seco, o con películas bajo `lamina_minima`), el estado exportado y lo servido (`ServedWithdrawals`, `ServedTransfers`, en el orden de la entrada) son idénticos bit a bit. Casos: los tests de la 006 y las sondas P2 y P9 (cinco peticiones de `int.MaxValue` sobre una celda: `requested` por encima de 2³²). — casos `sources-006`, `sources-p2` (30 pasos), `sources-p9` (400.000 cada una)
- [x] CA-HID029d-2 (balance entero exacto): en esos casos, total final = total inicial + aportes + río + lluvia − extracciones servidas (los traslados suman cero). — comprobado en cada paso de `Compare` (todos los casos de comparación)
- [x] CA-HID029d-3 (reparto): el núcleo `apply_sources` copia `WaterSources`: `total = mín(pedido, agua)`; cada petición recibe `(units × total) / requested` con producto y división de 64 bits emulados (D41); las unidades sobrantes van una a una en orden canónico a las peticiones que no estén servidas del todo. — `int64-emulation` (200 celdas, 1 a 6 peticiones, fronteras 0, 1, 2³⁰, `int.MaxValue`, nada pedido) y `sources-p9`
- [x] CA-HID029d-4 (orden): primero todas las extracciones y salidas de traslados, después las descargas de los traslados, después aportes y río, al final la lluvia. Lo comprueba un caso en el que una celda es a la vez origen de un traslado y destino de otro. — `sources-order`
- [x] CA-HID029d-5 (varias llegadas a una celda): varios traslados a la misma celda de descarga, y un aporte y una entrada del río en la misma celda, dan el mismo estado que la gemela. Sin dos escrituras sin orden a la misma celda. — `sources-many-arrivals`
- [x] CA-HID029d-6 (I2): una suma de entradas que desborda `int32` en una celda se marca en un contador del núcleo en vez de envolver; el arnés lo lee y comprueba que no es cero en el caso de desbordamiento (lo que hace el solver con la marca es de la 029c). — `sources-overflow` (la gemela lanza `OverflowException` en el mismo paso)
- [x] CA-HID029d-7: la lluvia de otra región se rechaza al recibir la entrada, como en la gemela (`NotSupportedException`). — `sources-other-region`

## Notas de implementación
- La CPU no ordena ni agrupa: sube las peticiones y llegadas agrupadas por celda que da la función pública de la 042 (CA-HID042-5). El núcleo trabaja con un hilo por grupo de peticiones y otro por celda de destino.
- Llegadas: `[PREGUNTA: aplicada la recomendada: pasada agrupada por destino (cada celda de destino suma sus llegadas en el orden de Apply, con comprobación de desbordamiento), no suma atómica: permite marcar el desbordamiento y no depende del orden de los hilos]`. Las descargas de traslados leen lo servido que escribió la pasada de extracciones del mismo paso.
- Enteros de 64 bits (D41): dos palabras de 32 bits (`uvec2` o par de `uint`), con producto 32 × 32 → 64 y división de 64 entre 64 hechas a mano; se prueban en el arnés contra `long` de C# con las fronteras de P9 (`int.MaxValue`, `requested` > 2³²).
- Lo servido se lee en el arnés con una lectura bloqueante (solo en el arnés); la lectura asíncrona y su entrega con el resumen del paso son de la 029c.
- Las entradas de cada paso marcan sus trozos como candidatos a calcular en el subpaso 0 (I4, regla 1); la activación en sí es de la 029b.

## Fuera de alcance
- Movimiento del agua y salida del río (029b). Lecturas asíncronas y solver inválido ante la marca (029c).

## Archivos
- src/WaterGpu/water_sources.glsl (nuevo)
- src/WaterGpu/GpuWaterSources.cs (nuevo)
- src/WaterGpu/GpuWaterSolver.cs
- src/WaterGpu/GpuWaterBuffers.cs
- src/WaterGpu/WaterGpu.csproj (el GLSL como recurso incrustado; 5 de 6)
- Test: tests/WaterGpu.Harness/SourceCases.cs (nuevo), GpuHarness.cs (`--case a,b,c`), HarnessCases.cs (comparte `Parameters` y `Difference`)

## Casos de prueba
Casos del arnés: `sources-006`, `sources-p2`, `sources-p9`, `sources-order`, `sources-many-arrivals`, `sources-overflow`, `sources-other-region`, `int64-emulation` y, de la revisión, `sources-beyond-the-map`.

## Evidencias
**Tipo**: Integración · **Exigido**: el arnés con ventana, con su salida anotada.
**Fallo inicial** (lo rellena /dev-story): `Godot_v4.7.2-stable_mono_win64_console.exe --path tests/WaterGpu.Harness -- --case sources-006,sources-p2,sources-p9,sources-order,sources-many-arrivals,sources-overflow,sources-other-region,int64-emulation` (con ventana, una ejecución), solver con la firma `ReadServed` y `BeginStep` sin implementar. La gemela recorre los pasos sin error antes de llegar a la GPU (y en `sources-overflow` lanza `OverflowException`, como se espera):
```
case sources-006: FAIL - NotImplementedException: The GPU runs no step yet: that is hydrology 029b, 029c and 029d.
case sources-p2: FAIL - NotImplementedException: (el mismo)
case sources-p9: FAIL - NotImplementedException: (el mismo)
case sources-order: FAIL - NotImplementedException: (el mismo)
case sources-many-arrivals: FAIL - NotImplementedException: (el mismo)
case sources-overflow: FAIL - NotImplementedException: (el mismo)
case sources-other-region: FAIL - NotImplementedException: (el mismo)
case int64-emulation: FAIL - NotImplementedException: (el mismo)
exit=1
```
**Verde final** (lo rellena /dev-story): el mismo comando, una ejecución con los casos de la 029d y los de la 029, tras el feat `03871f35` y el arreglo de la revisión `619a03c3`:
```
case sources-006: PASS · sources-p2: PASS · sources-p9: PASS · sources-order: PASS
case sources-many-arrivals: PASS · sources-overflow: PASS · sources-other-region: PASS
case int64-emulation: PASS · sources-beyond-the-map: PASS
case load-export: PASS · export-cpu-load-gpu: PASS · export-gpu-load-cpu: PASS · bed-overflow: PASS
exit=0
```
`no-compute` (con `--rendering-method gl_compatibility`): PASS. La salida de Godot no trae errores ni avisos (ningún RID sin liberar). `dotnet build` sin warnings; `dotnet format --verify-no-changes` OK en `WaterGpu` y en el arnés; `dotnet test TheGrass.sln --filter "Category!=Slow"`: 8626 pasan, 0 fallan (tras el feat; el arreglo solo toca `WaterGpu`, que no tiene tests de `dotnet test`). No cambia `Simulation` ni `data/`: sin lentas ni soak.
APIs verificadas con Context7 (docs de Godot 4.7): `ShaderCompileSpirVFromSource`, `ShaderCreateFromSpirV`, `ComputePipelineCreate`, `ComputeListBegin`/`AddBarrier`/`Dispatch`/`End`, `UniformSetCreate`.

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada]` Paso sin movimiento: el arnés usa un mapa en tablero de pozos (fondo 0) y paredes secas (fondo 500.000.000, ×4 = 2·10⁹): la superficie de un pozo nunca llega al fondo de una pared y la lluvia sobre una pared se queda en película. Así se prueban cantidades grandes (hasta 1.999.999.999 por celda) sin que la gemela mueva agua; un mapa con solo películas no deja probar las fronteras de D41.
- Las fuentes se despachan en `BeginStep` (la gemela las aplica al empezar su primer subpaso: el resultado es el mismo). `Advance`, el resumen y la lámina siguen lanzando `NotImplementedException` (029b y 029c).
- Las ediciones de cota y los trozos que despiertan las entradas (nota de I4) quedan para la 029b, donde está la activación; la 029d solo rechaza sus celdas fuera del mapa, como la gemela.
- Un desbordamiento de `int32` en una celda deja la celda en `int.MaxValue` y suma uno al contador (la gemela lanza `OverflowException`); qué hace el solver con la marca es de la 029c.
- Un núcleo con tres pasadas (`take`, `arrive`, `rain`) elegidas por constante de empuje, con barrera entre ellas, en un solo `compute list`. La división de 64 bits es larga, bit a bit (64 vueltas).
- Los búferes de las entradas se crean en cada paso y se liberan al empezar el siguiente (lo servido sigue legible hasta entonces). Una lista vacía lleva un búfer de una palabra.
- `GpuServedWater` y `ReadServed` son `internal`, visibles solo para el ensamblado del arnés (`InternalsVisibleTo`).
- La región del valle (`0`) se repite en `GpuWaterSolver` con comentario: `StormRain.ValleyRegion` es interna de `Simulation`.
- El arnés acepta `--case a,b,c` para ejecutar varios casos en un lanzamiento (código distinto de cero si falla uno).

## Desviaciones
- La rama es `sesion/r124-gpu` (sobre la 029, aún INCOMPLETE por CA-HID029-6, y montaje 018, aparcada por D66); las dependencias 029, 042 y 006 no están `Hecha`.
- 5.º archivo no listado: `src/WaterGpu/WaterGpu.csproj`, para incrustar el GLSL (el ensamblado no tiene ruta `res://`).
- Caso `sources-beyond-the-map` añadido en la revisión.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: src/WaterGpu/*, tests/WaterGpu.Harness/SourceCases.cs, GpuHarness.cs
Comprobaciones: build sin warnings, format OK, 8626 rápidas en verde · ADRs: COMPLIANT (ADR-0001 D4/D13, ADR-0004 D10, D41: solo enteros, 64 bits con dos palabras) · TDD: test `328a749e` → feat `03871f35`; test `b9a95f17` → fix `619a03c3`.
1. La GPU no rechazaba ediciones de cota ni salidas fuera del mapa, que la gemela rechaza. — Consecuencia: una entrada inválida pasaba en un solver y no en el otro. — Propuesta: arreglado en `619a03c3` (caso `sources-beyond-the-map`).
2. Ocho búferes y un `uniform set` nuevos en cada paso. — Consecuencia: asignaciones en el dispositivo principal a cada paso del agua cuando corra con la 029b. — Propuesta: deuda (disparador: historia 029b o la medición del presupuesto de 4 ms): búferes reutilizables que solo crecen.
3. `BeginStep` no comprueba que no haya un paso a medias, como hace la gemela. — Consecuencia: ninguna hoy (no hay subpasos). — Propuesta: deuda (disparador: historia 029b, al añadir `Advance`).
4. Sigue la salvedad M1 de la revisión de la 029: el dispositivo principal se usa desde el hilo que llama. — Propuesta: la misma deuda (disparador: CA-HID029-6 / 029b).

## Dependencias
- Depende de: historia-029-solver-de-gpu.md; historia-042-acceso-publico-del-agua.md; historia-006-entradas-y-extracciones.md
- Desbloquea: historia 029b de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado (APPROVED WITH SUGGESTIONS, en la propia sesión).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
