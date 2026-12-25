# Historia 033d: El suelo en la entrada de cada paso

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Bloqueada — espera a la 033c (3 archivos de producción contados contra `4366270e`, sesión r781)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-033d-suelo-en-la-entrada
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
Parte de la [033](historia-033-cierre-del-dia-de-la-humedad-hash-y-guardado.md), sacada de la 033a el 2026-12-25.
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0, F3, F5
**Pruebas**: `pruebas.md` (en borrador), CA-44 · **Requisitos**: TR-agua-017
**ADR**: ADR-0013 (aprobado), D2, D6, D9; ADR-0002 (aprobado) · **Ensamblado**: Simulation · **APIs de Godot**: Ninguna

`WaterStepInput` ya tiene `SoilGround`, `SoilSubstep`, `Storm` y `PercolationFactorsQ16`; hoy `WaterProcesses` no los rellena.

## Criterios de aceptación
Se monta en el test con la gemela, sin la raíz. `WaterProcesses` recibe la pieza del suelo como argumento opcional.
- [ ] Sin pieza del suelo, la entrada de cada paso es la de hoy (los tests actuales siguen en verde sin cambios).
- [ ] El primer paso, y el primero tras una carga, llevan el suelo entero (capas, caras cerradas, tramos). Un paso sin cambios de terreno no lleva suelo.
- [ ] Tras editar una columna, el paso siguiente lleva solo sus trozos sucios y las caras cerradas recalculadas; las caras no se recalculan en un paso sin trozos sucios.
- [ ] El subpaso llega cuando lo dice `SoilSubstepPlanner` (022), con la ET0 de la fecha de ese paso.
- [ ] Con el suelo, la lluvia uniforme de `StormRain.At` deja de sumarse: la tormenta entra una sola vez como `Storm` (balance del día de tormenta).
- [ ] CA-44 en un mundo de prueba de un día y medio: en el paso que cierra el día, y en su frontera, se toman las sumas y se cierra el acuífero (033c); desde el paso siguiente viajan los factores y los aportes de descarga, sumados a los depósitos de la misma celda.
- [ ] No se añade ningún proceso: la lista dorada de orden no cambia.

## Presupuesto de rendimiento
`[PREGUNTA: aplicada la recomendada: SoilLayers.Refresh sin cambios ≤ 1 ms por paso a 4 km; se anota también lo que tarda ClosedFaces.Derive, que hoy recorre el mapa entero]`

## Notas de implementación
- La pieza nueva reúne capas, planificador, ET0, lluvia y `SoilDayClose`; `WaterProcesses` ya pasa de 600 líneas y no se le añade la lógica.
- El «primero tras una carga» sale del mismo aviso que ya usan los canales (`LoadedBed.TakeEveryChannel`).
- Las sumas se toman en el paso que cierra el día, no R pasos después: con la gemela es igual de determinista y no mete percolación del día siguiente. La 034b las trae con la foto.

## Fuera de alcance
- Montarlo en la partida (033a), hash y guardado (033b), GPU.

## Archivos
- src/Simulation/Water/SoilInputs.cs (nuevo)
- src/Simulation/Water/WaterProcesses.cs
- src/Simulation/Water/WaterSimulation.cs
- Test: tests/Simulation.Tests/Water/SoilInputsTests.cs (nuevo)

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 033c; 022, 032b (hechas).
- Desbloquea: 033a.
- Conflictos: `WaterProcesses.cs` con 046b y 034b; `WaterSimulation.cs` con 034b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
