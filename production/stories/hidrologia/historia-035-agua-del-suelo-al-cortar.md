# Historia 035: Agua del suelo al cortar o rellenar una columna

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/hidrologia-035-suelo-al-cortar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25 (r781: 3 archivos de producción contados contra `4366270e`; 007, 017 y 032b hechas; no espera a nada)

## Contexto
**Condición previa**: ninguna (la carpeta `src/Simulation/Water/` ya está autorizada). Va antes de la 033a: sin ella, al cavar la zanja quedaría W > W_max.
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 15
**Pruebas**: `pruebas.md` (en borrador), CA-19d
**Requisitos**: TR-agua-011, TR-agua-017
**ADR**: ADR-0013 (aprobado); ADR-0008 (aprobado), D6, D7
**Resumen del ADR**: el agua del suelo de la capa cortada llena primero la nueva capa activa y solo el exceso pasa a la lámina.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-19d: corte de 0,5 m en limo sobre limo (W = 150, sin lámina nueva) y sobre grava (W_max = 110, W = 110, lámina +40 mm); el agua total de la celda se conserva.
- [ ] (reescrito r53) GIVEN una celda rellenada con grava sobre limo WHEN llega a la gemela su trozo sucio con las capas ya recalculadas por 017 (W_max, k, W_campo) THEN el núcleo recorta W al nuevo W_max y pasa el exceso a la lámina en 0,1 L enteros con resto por celda; el agua total de la celda se conserva (ADR-0013 D9). Recalcular las capas es de 017, no de esta historia.

- [ ] Determinismo: con varias celdas en varios trozos sucios, el resultado (W, restos y lámina) es igual bit a bit con 1 y con 16 hilos y con las ediciones recibidas en otro orden; los trozos sucios se procesan en orden de índice.

## Presupuesto de rendimiento
`[PREGUNTA: aplicada la recomendada: coste proporcional a los trozos sucios, ≤ 0,2 ms por trozo de 16 × 16 en la máquina de referencia de agua-nucleo §10 y 0 sin ediciones. Valor propuesto para data/water/core/core.jsonc como soil_edit_budget_ms_per_chunk = 0.2; se anota en Evidencias, la clave no se añade hasta que algo la lea.]`

## Fuera de alcance
- Recalcular W_max, k y W_campo (017). Quién hace el corte o el relleno (terraformación). La misma regla en GPU (039c). Hash y guardado (033b).

## Archivos
- src/Simulation/Water/SoilColumnEdits.cs (nuevo)
- src/Simulation/Water/SoilStep.cs
- src/Simulation/Water/CpuWaterSolver.cs
- tests/Simulation.Tests/Water/SoilColumnEditsTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 007, 017, 032b.
- Desbloquea: 033a, 039c (la GPU repite la regla).
- Conflictos: `SoilStep.cs` y `CpuWaterSolver.cs` con 034c.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
