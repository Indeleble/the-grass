# Historia 033: Cierre del día de la humedad y el acuífero, hash y guardado

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-033-cierre-de-humedad
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0, F3, F5, regla 17
**Pruebas**: `pruebas.md` (en borrador), CA-44, CA-22a, CA-22d (parte de suelo y acuífero)
**Requisitos**: TR-agua-007, TR-agua-008, TR-agua-017
**ADR**: ADR-0013 (aprobado), D2, D6; ADR-0012 (aprobado); ADR-0002 (aprobado)
**Resumen del ADR**: el cierre del día suma la percolación por tramo, actualiza el acuífero y reparte la descarga como caudal durante el día siguiente; todo lo pendiente es estado.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-44 en un mundo de prueba: la percolación del día (sumas por trozo del solver, 032) entra en su tramo al cierre; el factor del tramo, fijado con el hueco de ese cierre, viaja en la entrada de los pasos del día siguiente y escala su percolación; si aun así ΣP supera el hueco, el exceso sale ese mismo día como descarga; la descarga sale como un aporte igual en cada paso del día siguiente, con resto por tramo; V nunca pasa de V_max ni se pierde agua.
- [ ] El hash incluye el agua del suelo y sus restos, la lluvia pendiente, el acuífero, la descarga pendiente y su resto, los factores por tramo y las sumas de percolación en curso (CA-22a; ADR-0013 D10).
- [ ] CA-22d: guardar a mitad del día, con percolación y descarga pendientes, cargar y continuar da el mismo hash.

## Notas de implementación
- El montaje en la raíz sigue a montaje 018, que dice que cada sistema amplía `SessionWater`.

## Fuera de alcance
- Foto de H (034). Estados por celda (025).

## Archivos
- src/Simulation/Water/WaterSimulation.cs
- src/Simulation/Water/WaterProcesses.cs
- src/Simulation/Water/WaterStateHashing.cs
- src/Simulation/Water/WaterSaving.cs
- src/Simulation/Session/SessionWater.cs
- tests/Simulation.Tests/Water/SoilDayCloseTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 015, 016, 023, 032; montaje 018.
- Nota (r53): hasta la 034, el cierre lee las sumas de percolación del solver (032); la 034 las pasa a la foto sin cambiar el resultado.
- Desbloquea: 034, 036, 037.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
