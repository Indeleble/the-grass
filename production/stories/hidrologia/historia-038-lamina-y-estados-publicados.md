# Historia 038: Lámina publicada y estados del día coherentes, sin previsiones

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/hidrologia-038-lamina-y-estados
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Relación con la [render 042](../render-del-terreno-y-camara/historia-042-el-cursor-coge-la-superficie-del-agua.md)** (el cursor coge la superficie del agua): debe haber un solo camino que publique la cota de la superficie del agua (CA-18d); la que se construya segunda reutiliza el de la primera.
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), Estados, Requisitos visuales, reglas 14 y 15
**Pruebas**: `pruebas.md` (en borrador), CA-08e, CA-18d
**Requisitos**: TR-agua-005, TR-agua-021
**ADR**: ADR-0001 (aprobado), D5; ADR-0002 (aprobado), D5
**Resumen del ADR**: la lámina se publica por paso; los estados, una vez al día con la foto del último paso.
**Versión del ADR**: ADR-0001 2026-11-29 · ADR-0002 2026-11-30 (con sus notas)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-08e: 30 días con río, tormentas y evaporación; al cerrar cada día, la profundidad publicada es ≥ `profundidad_visible_min_m` si y solo si el estado es Con agua o Inundado, y el estado no cambia entre dos cierres.
- [ ] CA-18d: lo que hidrología publica no incluye el nivel de crecida, ninguna previsión ni estado de tablero; ningún sitio de la llanura está Inundado mientras no llega el agua y sí al cubrirlo; (r53) bajo la pasarela solo se publica la cota de la superficie del agua de cada paso. Camino y pasarela son dobles del test (caminos sin implementar).

## Notas de implementación
- Manifiesto 2026-12-12b (ADR-0029 D3, D4, D7): lo que se publique sale de procesos registrados por la raíz (lista dorada de orden si cambia). Hoy la humedad de los estados por celda la da el neutro `AbsentCellMoisture`; el criterio no depende de ella.

## Presupuesto de rendimiento
`[PREGUNTA: aplicada la recomendada: lo que esta historia añade a la publicación ≤ 2 ms por cierre de día a 4 km en la máquina de referencia de agua-nucleo §10, sin ningún recorrido del mapa nuevo por paso. Valor propuesto para data/water/core/core.jsonc como water_states_publish_budget_ms = 2; se anota en Evidencias, la clave no se añade hasta que algo la lea.]`

## Fuera de alcance
- Dibujar el agua (render 026). Los avisos (interfaz). Caminos y pasarela reales (aquí, dobles). La foto de H (034b). La GPU.

## Archivos
- src/Simulation/Water/WaterPublication.cs
- src/Simulation/Water/WaterProcesses.cs
- tests/Simulation.Tests/Water/PublishedStatesTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 015, 025, 026, 028.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
