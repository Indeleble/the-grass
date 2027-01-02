# Historia 061: La GPU lanza solo los trozos con agua (TD-490, primera parte)

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista (empieza cuando la 046b esté integrada: ver «Dependencias»)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Modelo**: Opus, con revisión aparte y `godot-shaders-specialist` antes de `Implementada`
> **Rama**: sesion/<por asignar>
> **Versión del manifiesto**: 2027-01-02
> **Última actualización**: 2027-01-02

## Contexto
**Origen**: TD-490 (`production/informes/deuda-tecnica.md`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobada). La historia no cambia ninguna regla.
**Requisitos**: TR-agua-004, TR-agua-007, TR-agua-009
**ADR**: ADR-0001 (aprobado), D2 (despacho directo, nunca indirecto), D4 (balance 0), D11 (mismo hash en la misma máquina y solver)
**Diseño técnico**: `docs/20-arquitectura/agua-nucleo.md` (borrador), §3
**Estudio**: `docs/30-investigacion/acelerar-agua-y-suelo.md` (borrador), opción A1. Esta historia es su primera mitad; la [062](historia-062-una-sola-pasada-por-subpaso.md), la segunda.
**Decisiones del usuario (2027-01-02)**: primero lo que da el mismo resultado; no se baja a 30 fps; antes de que el agua cambie, se le vuelve a preguntar.
**Ensamblado**: WaterGpu. `src/Simulation` no cambia.
**APIs de Godot**: `RenderingDevice` (`ComputeListDispatch`), GLSL de cálculo

**Lo que pasa hoy** (`c976c91b7`): `GpuWaterCore.Run` lanza `move` y `apply` con un hilo por celda del mapa (4 millones cada una) en todos los subpasos, y `Refresh` hace lo mismo con `holds` y `still`. Cada hilo calcula su trozo y sale si está inactivo (`is_active` en `water_step.glsl`).

**Qué mide de verdad TD-490.** El «embalse de 30 m» de `measure-reservoir` y `measure-split` (`ReadbackCases.Reservoir`) es **el mapa entero de 4 km bajo 30 m de agua**, no una presa: es el caso extremo. Un embalse que ocupe una parte del mapa no se ha medido.

| Caso | ms por subpaso | ms de GPU por paso | Origen |
|---|---|---|---|
| Mapa entero a 30 m, 865 subpasos | 1,27 | 1095 | medido, 046b |
| Valle del juego recién empezado, 170 subpasos | 0,13–0,15 | 22–25 | medido, obras-hidraulicas 012a |
| Embalse de 30 m en una parte pequeña del valle, 865 subpasos | como el valle | unos 125 | **estimado**, sin medir |

Para ir a 1x, un paso tiene que caber en **70 ms de GPU**: 600 s por día y 1440 pasos son 0,417 s por paso, unos 25 fotogramas a 60 fps, con 2,8 ms cada uno.

**Lo medido en el prototipo** (`spike-agua-gpu-multirresolucion.md`, crecida del río, dos pasadas): lanzar todo, 9,09 ms por paso; lanzar solo lo necesario, 4,20. Con el mapa entero mojado no se espera ganancia.

## Enfoque
- Cada refresco de la activación deja en un búfer la lista de trozos activos, con capacidad para todos.
- Las pasadas por celda recorren esa lista. `holds` y `still` usan la del refresco anterior: solo miran trozos que estaban activos.
- **El número de grupos es una estimación que solo afecta al tiempo.** Sale del último resumen leído. Cada grupo procesa las entradas `g`, `g + G`, `g + 2G`… de la lista hasta el final, así que ningún trozo activo queda sin calcular aunque la estimación sea corta. Dimensionar con el resumen y sin ese recorrido ya perdió agua en un spike (`spike-agua-cfl-local-acequias.md`, hallazgo 10).
- Sin despacho indirecto: en Godot perdió agua (`spike-agua-gpu-multirresolucion.md`, hallazgo 1).
- El orden de la lista puede variar entre ejecuciones: no cambia el resultado, porque cada celda y cada cara las escribe un solo hilo.

## Criterios de aceptación
- [ ] CA-HID061-1 (caso nuevo `dispatch-active-only`; test antes): GIVEN un mapa de 4 km con agua en como mucho el 1 % de los trozos y un resumen ya leído WHEN corre un subpaso THEN los hilos lanzados por `move` y `apply` son como mucho el 10 % de las celdas del mapa. Hoy son el 100 %. Lo cuenta un contador interno de `GpuWaterCore` para el arnés.
- [ ] CA-HID061-2 (caso nuevo `dispatch-short-estimate`): con la estimación forzada a 1 grupo, a la mitad de los activos y a todo el mapa, `ExportState` y la lista de trozos activos son iguales bit a bit tras 60 pasos, en `DamBreak`, en un mapa seco que se inunda de golpe por lluvia y en un mapa con acequias.
- [ ] CA-HID061-3 (mismo resultado que antes): el mismo caso nuevo `dispatch-hash` imprime el hash de `ExportState` tras 200 pasos en tres mapas (río, tormenta en todo el mapa y acequias). Se ejecuta en la misma máquina con el sombreador anterior y con el nuevo, y los tres hashes coinciden. Los seis valores van en «Evidencias»; no se fijan en el test, porque cambian de una tarjeta a otra.
- [ ] CA-HID061-4 (regresión): pasan todos los casos del arnés que no son de medida.
- [ ] CA-HID061-5 (medida, antes y después, máquina en reposo, tres pasadas intercaladas; caso nuevo `measure-reservoir-share`): ms de GPU por paso con un embalse de 30 m sobre el 1, 5 y 25 % del mapa y el resto seco, con el mapa entero y con `channel-valley-cost`. Se cumple si el caso del 5 % baja al menos un 5 % y ni el mapa entero ni el valle empeoran más de un 5 %. Si no se cumple, el cambio no se integra y se consulta.
- [ ] CA-HID061-6 (dato, no bloquea): la ficha anota, para cada caso, subpasos, ms por paso, segundos por paso con 2,8 ms por fotograma y si cabe en 70 ms. Con eso se decide la 062.

`[PREGUNTA: aplicada la recomendada: embalses del 1, 5 y 25 % del mapa. Ningún documento fija el tamaño del mayor embalse que se podrá construir]`

## Archivos (5 de producción)
- src/WaterGpu/water_step.glsl (lista de trozos y recorrido por trozo)
- src/WaterGpu/GpuWaterCore.cs (qué lanza cada pasada)
- src/WaterGpu/GpuWaterBuffers.cs (búfer de la lista y su enlace)
- src/WaterGpu/GpuWaterSolver.cs (pasa al núcleo los trozos con agua del último resumen)
- src/WaterGpu/GpuActiveChunks.cs (nuevo: estimación y número de grupos; `GpuWaterCore.cs` ya tiene 286 líneas y el límite orientativo es 300)
- Test: tests/WaterGpu.Harness/DispatchCases.cs (nuevo), tests/WaterGpu.Harness/GpuHarness.cs, tests/WaterGpu.Harness/ReadbackCases.cs y, si cambia algún tamaño, tests/Simulation.Tests/Architecture/size-baseline.txt

`GpuCompute.cs` no cambia: se mantienen los grupos de 64 hilos, cuatro por trozo de 16 × 16. Si hiciera falta un sexto archivo, se para y se consulta.

## Fuera de alcance
- Juntar `move` y `apply`: [historia 062](historia-062-una-sola-pasada-por-subpaso.md).
- Lo que cambia el resultado: pasos finos solo en agua honda, alargar el subpaso o subir la lámina mínima. Exige decisión del usuario.
- Guardar caudal y resto juntos (`pack`): ADR-0001 D15 lo deja fuera.
- El cálculo de subpasos por fotograma de la 046b. Con el mapa entero inundado gasta 1,09 ms de los 2,8 porque casi siempre cabe un solo subpaso; con subpasos de 0,15 ms ese redondeo no debería pesar. CA-HID061-6 lo confirma.
- Los parones del motor (revisión previa de la 046b): salen también sin agua.

## Riesgos
- **Agua perdida** si un trozo activo no se recorre. Lo cubren CA-HID061-2 y los casos de balance.
- **La estimación llega tarde** y una lluvia repentina activa todo el mapa: los primeros pasos van lentos, no mal.
- **El reloj de la GPU varía con la carga**: se comparan pasadas intercaladas, no cifras de otra sesión.

## Evidencias
**Tipo**: Integración · **Exigido**: fallo inicial con la aserción de CA-HID061-1, arnés en verde, los seis hashes de CA-HID061-3 y la tabla de medidas. La sesión necesita lanzar Godot con ventana.

## Dependencias
- Depende de: [046b](historia-046b-bomba-de-subpasos.md) integrada. Tiene reclamado `src/WaterGpu/` y cambia `GpuWaterSolver.cs`.
- En serie con: 034a y 039a a 039c (comparten `src/WaterGpu/`).
- Desbloquea: 062.
- Paga: TD-490, en parte.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
