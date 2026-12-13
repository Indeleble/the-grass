# Historia 029d: Solver de GPU: entradas del paso

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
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
- [ ] CA-HID029d-1 (E2, exacto): con el mismo estado cargado en los dos solvers y un paso en el que no se mueve agua (mapa seco, o con películas bajo `lamina_minima`), el estado exportado y lo servido (`ServedWithdrawals`, `ServedTransfers`, en el orden de la entrada) son idénticos bit a bit. Casos: los tests de la 006 y las sondas P2 y P9 (cinco peticiones de `int.MaxValue` sobre una celda: `requested` por encima de 2³²).
- [ ] CA-HID029d-2 (balance entero exacto): en esos casos, total final = total inicial + aportes + río + lluvia − extracciones servidas (los traslados suman cero).
- [ ] CA-HID029d-3 (reparto): el núcleo `apply_sources` copia `WaterSources`: `total = mín(pedido, agua)`; cada petición recibe `(units × total) / requested` con producto y división de 64 bits emulados (D41); las unidades sobrantes van una a una en orden canónico a las peticiones que no estén servidas del todo.
- [ ] CA-HID029d-4 (orden): primero todas las extracciones y salidas de traslados, después las descargas de los traslados, después aportes y río, al final la lluvia. Lo comprueba un caso en el que una celda es a la vez origen de un traslado y destino de otro.
- [ ] CA-HID029d-5 (varias llegadas a una celda): varios traslados a la misma celda de descarga, y un aporte y una entrada del río en la misma celda, dan el mismo estado que la gemela. Sin dos escrituras sin orden a la misma celda.
- [ ] CA-HID029d-6 (I2): una suma de entradas que desborda `int32` en una celda se marca en un contador del núcleo en vez de envolver; el arnés lo lee y comprueba que no es cero en el caso de desbordamiento (lo que hace el solver con la marca es de la 029c).
- [ ] CA-HID029d-7: la lluvia de otra región se rechaza al recibir la entrada, como en la gemela (`NotSupportedException`).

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
- Test: tests/WaterGpu.Harness/GpuHarness.cs (casos nuevos)

## Casos de prueba
Casos del arnés: `sources-006`, `sources-p2`, `sources-p9`, `sources-order`, `sources-many-arrivals`, `sources-overflow`, `sources-other-region`, `int64-emulation`.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia-029-solver-de-gpu.md; historia-042-acceso-publico-del-agua.md; historia-006-entradas-y-extracciones.md
- Desbloquea: historia 029b de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
