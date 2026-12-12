# Historia 030: Correcciones de la gemela y decisiones D8 a D10

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r15-fix-agua
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Origen**: `production/informes/revisiones/codigo-hidrologia-002-004-2026-12-12.md` (hallazgos 1 a 4) y `production/informes/decisiones-2026-12-12.md` (D8, D9, D10).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), reglas 1 y 6
**Pruebas**: `pruebas.md` (en borrador), CA-01b, CA-08b
**Requisitos**: TR-agua-003, TR-agua-008
**ADR**: ADR-0001 — Método del agua (aprobado), D16; ADR-0004 — Números deterministas (aprobado), D10
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] Ninguna conversión de `double` a entero en `SurfaceFlux` sin función que compruebe el rango (ADR-0004 D10).
- [ ] CA-08b: con dos labios iguales y terreno simétrico, desborde por los dos en espejo exacto; un mapa traspuesto da el resultado traspuesto.
- [ ] El test de guardar y cargar compara también el resto de cada cara.
- [ ] CA-01b: en llano la lámina queda horizontal con la tolerancia medida a largo plazo, escrita en `pruebas.md`.
- [ ] `agua-nucleo` §2 recoge el resto por cara como estado guardado y en el hash; las historias 015, 016 y 029 lo anotan.

## Fuera de alcance
- El hash (historia 015), la sección de guardado (016) y el búfer de GPU (029).
- La estabilidad del núcleo y del planificador.

## Archivos
- src/Simulation/Water/SurfaceFlux.cs
- tests/Simulation.Tests/Water/CpuWaterSolverFlowTests.cs
- docs/10-sistemas/agua/hidrologia/pruebas.md
- docs/20-arquitectura/agua-nucleo.md

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en verde.
**Fallo inicial**:
**Verde final**:

## Dependencias
- Depende de: historia-004-gemela-nucleo-de-superficie.md
- Desbloquea: historia 005

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
