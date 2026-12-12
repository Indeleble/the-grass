# Historia 004: Gemela: núcleo de superficie

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r5-hidrologia
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), reglas 1, 6 y 15 (escalón y muro)
**Pruebas**: `pruebas.md` (en borrador), CA-01a, CA-01b, CA-08a, CA-08b, CA-16a, CA-19e, CA-19f
**Requisitos**: TR-agua-001, TR-agua-003, TR-agua-007, TR-agua-011
**ADR**: ADR-0001 — Método del agua (aprobado), D1, D4, D10 y nota de difusión θ
**Resumen del ADR**: 2D explícito inercial local; caudal por cara a volumen entero; la cara quita y da el mismo entero.
**Versión del ADR**: 2026-11-29 (con sus notas)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: enteros de 0,1 L; tope del donante (1/4); `double` y `DetMath`.
- Prohibido: `float` en el cálculo; `MathF`.
- Límite: sin presupuesto propio de la gemela; sin asignaciones por celda.

## Criterios de aceptación
- [ ] CA-01a y CA-01b: el agua solo va hacia superficies más bajas y una lámina irregular en llano queda horizontal (tolerancia: la que dé la unidad de 0,1 L; se anota en el test).
- [ ] CA-08a y CA-08b: una cuenca desborda por el labio más bajo; con dos iguales, el resultado es el mismo en dos ejecuciones.
- [ ] CA-16a, CA-19e y CA-19f: ningún borde deja salir agua, el agua cae por un escalón y un muro solo se rebasa por encima.
- [ ] Balance exactamente 0 y ninguna celda bajo 0 en todos los pasos, también con la lámina creciendo.

## Notas de implementación
- La forma exacta del caudal está **(a contrastar)** en `agua-nucleo.md` §3: se toma del prototipo `prototypes/spike-agua-fotogramas-optimizacion/sim/IntWater.cs` y del remedio θ de `prototypes/spike-remedio-agua/sim/`, reescrita (no se copia a `src/`). Manda el prototipo si difiere del documento.
- La rugosidad es por celda y llega en el estado o la entrada; en esta historia, uniforme.
- Bordes cerrados; la entrada y salida del río son la historia 013.

## Fuera de alcance
- 005: activación e hilos. 006: lluvia y extracciones. 007: edición de cotas.

## Archivos
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/SurfaceFlux.cs
- tests/Simulation.Tests/Water/CpuWaterSolverFlowTests.cs
- tests/Simulation.Tests/Water/WaterTestValley.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~CpuWaterSolverFlowTests"`
```
System.NotImplementedException : The method or operation is not implemented.  (18 de 18 fallan)
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-002-estado-y-contratos.md; historia-003-planificador-de-subpasos.md
- Desbloquea: historias 005, 006, 007, 013 y 029 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
