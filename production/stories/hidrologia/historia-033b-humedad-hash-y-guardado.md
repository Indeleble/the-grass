# Historia 033b: Hash y guardado de la humedad y el acuífero

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-033b-humedad-hash-y-guardado
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
Parte de la [033](historia-033-cierre-del-dia-de-la-humedad-hash-y-guardado.md).
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 17
**Pruebas**: `pruebas.md` (en borrador), CA-22a, CA-22d (parte de suelo y acuífero)
**Requisitos**: TR-agua-007, TR-agua-008, TR-agua-017
**ADR**: ADR-0013 (aprobado), D10; ADR-0012 (aprobado); ADR-0002 (aprobado); ADR-0029 (aprobado), D3
**Resumen del ADR**: todo lo pendiente de la humedad y el acuífero es estado: entra en el hash y en la sección de guardado del agua.
**Versión del ADR**: ADR-0013 2026-12-01 · ADR-0029 2026-12-12
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] El hash incluye el agua del suelo y sus restos, la lluvia pendiente, el acuífero, la descarga pendiente y su resto, los factores por tramo y las sumas de percolación en curso (CA-22a; ADR-0013 D10). Un test por cada campo: cambiar solo ese campo cambia el hash.
- [ ] CA-22d: guardar a mitad del día, con percolación y descarga pendientes, cargar y continuar da el mismo hash que no parar.
- [ ] Guardar en el primer paso de una tormenta con lluvia pendiente, cargar y continuar da el mismo hash (revisión de la 018).
- [ ] Una partida sin suelo montado (solver de GPU hasta la 039c) guarda y carga como antes.
- [ ] TD-439: al cargar una partida cuya cabecera tiene un `SubstepsPerNaturalDay` distinto del de `data/`, el calendario de subpasos de humedad usa el de la cabecera (como el paso del mundo y el calendario, montaje 028). Hoy no lo lee nadie.

## Presupuesto de rendimiento
`[PREGUNTA: aplicada la recomendada: el suelo y el acuífero añaden ≤ 30 ms a un hash o a una exportación del agua a 4 km en la máquina de referencia de agua-nucleo §10, y 0 a los pasos que no hacen hash ni guardan. Valor propuesto para data/water/core/core.jsonc como soil_export_budget_ms = 30; se anota en Evidencias, la clave no se añade hasta que algo la lea.]`

## Fuera de alcance
- Hash y guardado de la foto de H y de la capa dispersa (034b). GPU (039a a 039c).

## Archivos
- src/Simulation/Water/SoilDayClose.cs
- src/Simulation/Water/WaterSimulation.cs
- src/Simulation/Water/WaterStateHashing.cs
- src/Simulation/Water/WaterSaving.cs
- src/Simulation/Session/SessionLoad.cs (TD-439)
- Test: tests/Simulation.Tests/Water/SoilSavingTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 016, 033a.
- Desbloquea: 034b, 036, 039b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
