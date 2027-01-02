# Historia 062: Una sola pasada de GPU por subpaso (TD-490, segunda parte)

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Bloqueada (061: falta integrarla y su medida CA-HID061-6, que dice si esta hace falta)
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
**ADR**: ADR-0001 (aprobado), D2 (pide un **núcleo fusionado**; el código usa dos pasadas), D4 (balance 0), D11 (mismo hash); ADR-0020 (aprobado), D1 y D3 (acequias)
**Diseño técnico**: `docs/20-arquitectura/agua-nucleo.md` (borrador), §3, `step_fused`
**Estudio**: `docs/30-investigacion/acelerar-agua-y-suelo.md` (borrador), opción A1
**Decisiones del usuario (2027-01-02)**: primero lo que da el mismo resultado; antes de que el agua cambie, se le vuelve a preguntar.
**Ensamblado**: WaterGpu. `src/Simulation` no cambia.

**Lo que pasa hoy** (`c976c91b7`): cada subpaso son dos pasadas con una barrera en medio. `move` calcula las caras este y sur de cada celda y las escribe en `moves`; `apply` lee de ahí las cuatro caras de cada celda. En el prototipo, juntarlas bajó la crecida de 4,20 a 3,10 ms por paso, un 26 % (`spike-agua-gpu-multirresolucion.md`, hallazgo 2), sin acequias y sin el ajuste que calma el agua.

## Enfoque
- Cada celda de un trozo activo calcula el movimiento de sus cuatro caras con el estado viejo y actualiza su agua. Solo guarda el caudal y el resto de las dos suyas (este y sur).
- Una cara cuyo dueño está en un trozo inactivo no mueve nada, como hoy.

## Criterios de aceptación
- [ ] CA-HID062-1 (caso nuevo `one-pass-per-substep`; test antes): un subpaso sin refresco ni salidas lanza una sola pasada. Hoy lanza dos. Usa el contador de la 061.
- [ ] CA-HID062-2 (mismo resultado): `dispatch-hash` (061) da los mismos tres hashes con el sombreador anterior y con el nuevo en la misma máquina: río, tormenta y acequias. Los seis valores van en «Evidencias». **Si alguno cambia, la historia para y se consulta al usuario**; no se relaja a una tolerancia.
- [ ] CA-HID062-3 (balance): el agua total es exacta tras 200 pasos en los tres mapas de CA-HID062-2 y en un mapa con un trozo activo junto a uno inactivo.
- [ ] CA-HID062-4 (regresión): pasan todos los casos del arnés que no son de medida, incluidos `channel-water-*`, `carry-frontiers` y `split-*`.
- [ ] CA-HID062-5 (medida, antes y después, en reposo, tres pasadas intercaladas): los casos de CA-HID061-5. El cambio se queda solo si el embalse del 5 % gana al menos un 5 % y ni el mapa entero ni el valle empeoran más de un 5 %; si no, se descarta y se anota la cifra.
- [ ] CA-HID062-6 (cierre de TD-490): si el embalse del 5 % cabe en 70 ms de GPU por paso (1x a 60 fps con 2,8 ms por fotograma), TD-490 se cierra con la cifra. Si no, sigue abierta y el usuario elige: aceptar que el agua vaya más despacio con embalses hondos, subir el presupuesto por fotograma o aceptar que el agua cambie un poco.

`[PREGUNTA: aplicada la recomendada: TD-490 se juzga con el embalse del 5 % del mapa, no con el mapa entero inundado, que no es una partida posible]`

## Archivos (3 de producción)
- src/WaterGpu/water_step.glsl (pasada única)
- src/WaterGpu/GpuWaterCore.cs (una pasada en vez de dos)
- src/WaterGpu/GpuWaterBuffers.cs (`moves` queda solo para la sonda del acarreo, o se retira)
- Test: tests/WaterGpu.Harness/DispatchCases.cs, tests/WaterGpu.Harness/CoreCases.cs si cambia la sonda

## Fuera de alcance
- Lo que cambia el resultado y `pack` (ver la 061).

## Riesgos
- **Las dos celdas de una cara tienen que calcular el mismo entero.** Hoy lo calcula una y la otra lo lee; en una sola pasada lo calculan las dos. En el sombreador hay cuentas en coma flotante sin `precise` (`neighbour_flow`, el tope del donante), y el compilador podría redondearlas distinto en cada sitio: se perdería agua. Añadir `precise` lo evita, pero puede cambiar el hash de hoy: es el caso de parada de CA-HID062-2.
- **Las acequias** obligan a calcular también el canal de las caras oeste y norte: la ganancia ahí puede ser menor que en el prototipo.

## Evidencias
**Tipo**: Integración · **Exigido**: fallo inicial con la aserción de CA-HID062-1, arnés en verde, los seis hashes y la tabla de medidas. La sesión necesita lanzar Godot con ventana.

## Dependencias
- Depende de: [061](historia-061-calcular-solo-los-trozos-con-agua.md) integrada y medida. Si con ella el embalse del 5 % ya cabe en 70 ms, se pregunta al usuario si esta se hace.
- En serie con: 034a y 039a a 039c (comparten `src/WaterGpu/`).
- Paga: TD-490.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
