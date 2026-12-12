# Historia 016: Guardado del agua

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-016-guardado-del-agua
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 17
**Pruebas**: `pruebas.md` (en borrador), CA-22d
**Requisitos**: TR-agua-008
**ADR**: ADR-0012 — Guardado y carga (aprobado), D2, D4; ADR-0001 D16
**Resumen del ADR**: se guarda en una frontera de paso el estado completo del solver (lámina y caudales), los resúmenes pendientes y las entradas acumuladas.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ISavableState`; escritor canónico.
- Prohibido: llamar al solver de GPU desde el hilo de simulación.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] CA-22d: guardar a mitad, cargar y continuar da el mismo hash que sin guardar.
- [ ] La sección guarda lámina, caudales por sus bits, R resúmenes pendientes, láminas pedidas pendientes y peticiones sin respuesta; su nombre y versión están en inglés.
- [ ] Una sección truncada o de otra versión sin migración falla con el diagnóstico del guardado.

## Notas de implementación
- La sección guarda también el resto por cara, además de la lámina y los caudales, y CA-22d lo cubre (decisión D9 del 2026-12-12; agua-nucleo §2).
- El resto se guarda como el entero de `WaterState` (coma fija de 2⁻³⁰); la GPU usa el mismo entero (D20 del 2026-12-12), sin conversión.
- Revisar el precedente TD-408 (los comandos de recursos contra el guardado) antes de registrar la sección.

## Fuera de alcance
- Humedad y acuífero: los añaden sus historias a la misma sección.

## Archivos
- src/Simulation/Water/WaterSaving.cs
- src/Simulation/Water/WaterSimulation.cs
- tests/Simulation.Tests/Water/WaterSavingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-015-procesos-del-paso-y-hash.md; production/stories/guardado-y-carga/historia-002-contrato-isavablestate.md; production/stories/guardado-y-carga/historia-007-secciones-indice-y-pie.md
- Desbloquea: historia 024 de esta épica; production/stories/montaje/historia-018-agua-en-la-raiz.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
