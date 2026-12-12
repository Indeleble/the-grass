# Historia 018: Infiltración en dos clases

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/hidrologia-018-infiltracion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F2
**Pruebas**: `pruebas.md` (en borrador), CA-09a, CA-09b, CA-09c, CA-09d, CA-29, CA-42
**Requisitos**: TR-agua-017
**ADR**: ADR-0013 — Humedad y acuífero (aprobado), D3, D4
**Resumen del ADR**: la de la tormenta es un evento (el exceso queda como lluvia pendiente); la de la lámina que ya hay es una tasa lenta por subpaso. W va en 0,1 L / 65.536 más un resto.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo enteros; traspasos de 0,1 L enteros con resto por celda.
- Prohibido: descartar un resto; `float`.
- Límite: sin despacho aparte para la lluvia pendiente.

## Criterios de aceptación
- [ ] CA-09a a CA-09d y CA-29: valores de F2, igual con 15 y 90 días por estación.
- [ ] CA-42: en el primer paso de la tormenta I entra en W y el exceso queda pendiente y se vierte con el hietograma, suma exacta; una lámina permanente infiltra por subpaso con capacidad × `factor_calendario`.
- [ ] Balance exacto con lámina, W, restos y pendiente.
- [ ] D19 (2026-12-12): la infiltración actúa también en las celdas de trozos que la superficie no calcula (películas, historia 040): el resultado es el mismo que calculando todos los trozos.

## Notas de implementación
- `factor_infiltracion_camino`, cobertura y `mejora_veg` llegan como argumentos (caminos y vegetación sin implementar: 1, 0 y el dato provisional).

## Fuera de alcance
- 020: evaporación y percolación.

## Archivos
- src/Simulation/Water/Infiltration.cs
- src/Simulation/Water/SoilWater.cs
- src/Simulation/Water/StormRain.cs
- tests/Simulation.Tests/Water/InfiltrationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-014-lluvia-de-la-tormenta.md; historia-017-capas-derivadas-del-suelo.md
- Desbloquea: historias 020 y 024 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
