# Historia 032: La humedad corre dentro del paso de la gemela

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-032-humedad-en-el-paso
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0, F2 a F4, F7
**Pruebas**: `pruebas.md` (en borrador), CA-45 (dentro del paso), CA-43 (dentro del paso)
**Requisitos**: TR-agua-017
**ADR**: ADR-0013 (aprobado), D1, D2, D4, D7, D12
**Resumen del ADR**: F2, F3, F4 y F7 corren en el solver, repartidos en subpasos según el calendario, sobre la lámina del solver.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Comprobado (2026-12-12)**: 018, 020 y 021 entregan las clases sueltas y 022 el calendario («quien ejecuta es la gemela en su integración posterior»); ninguna historia las ejecutaba. `IWaterSolver` no conoce el suelo.

## Criterios de aceptación
- [ ] En un paso con subpaso de humedad, la gemela aplica infiltración lenta, cubo y lateral sobre la lámina de ese paso, en el orden de ADR-0013; en los demás pasos no toca el suelo.
- [ ] Cada celda evapora como agua libre o como suelo según tenga lámina en ese subpaso, nunca las dos (CA-45).
- [ ] El resultado es igual con 1 y con 16 hilos y con el paso repartido (CA-43).
- [ ] El agua de un mundo de prueba (lámina + suelo + lo evaporado y percolado) se conserva exacta paso a paso.
- [ ] Sin capas de suelo cargadas, la superficie da el mismo resultado que antes.
- [ ] D19 (2026-12-12): en un subpaso de humedad, infiltración y evaporación recorren también los trozos que la superficie no calcula (040), y el resumen de esos trozos se rehace con el agua que queda. Igual bit a bit que calculando todos.
- [ ] (r53) ADR-0013 D4: en el primer paso de una tormenta, la gemela hace la pasada de infiltración de la tormenta (018) y vierte la lluvia pendiente dentro de la entrada de lluvia, sin pasada aparte; balance exacto con lámina, W, restos y pendiente.
- [ ] (r53) ADR-0013 D6 y D9: la percolación de cada celda se escala por el factor de su tramo que llega en la entrada del paso (sin factor recibido, 1); las capas derivadas llegan por trozos sucios en la entrada del paso.
- [ ] (r53) ADR-0013 D2 y D10: las sumas de percolación por trozo (múltiplos de 4.096 f) se acumulan en el solver como estado y se pueden leer al cierre del día (033); 034 las mete en la foto.

## Notas de implementación (r53, 2026-12-12)
- La 022 puede haber integrado ya el subpaso en `WaterStepInput` («si los contratos lo permiten»): esta historia parte de lo que haya y no lo duplica.
- Si la pasada de la tormenta no cabe en M sin pasar de 6 archivos, se para y se propone separarla en una 032b.

## Fuera de alcance
- Cierre del día, acuífero, hash y guardado (033). Foto de H (034). GPU (039).

## Archivos
- src/Simulation/Water/SoilStep.cs (nuevo)
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/IWaterSolver.cs
- src/Simulation/Water/WaterState.cs
- src/Simulation/Water/WaterStepInput.cs
- tests/Simulation.Tests/Water/SoilStepTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 005, 014, 015, 017, 018, 020, 021, 022, 040.
- Desbloquea: 033, 034, 035, 039.
- Conflictos: `CpuWaterSolver.cs` con 040 y 041; no a la vez.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
