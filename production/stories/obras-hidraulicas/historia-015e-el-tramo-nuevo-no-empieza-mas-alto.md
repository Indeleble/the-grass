# Historia 015e: La acequia que nace de un corte no empieza más alta que el final de la anterior

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, regla 32
> **Estado**: Bloqueada (hasta que la 015 esté integrada; la excepción a la regla 32 está aprobada y aplicada, 2026-12-31)
> **Capa**: Presentación (y la vista previa de la simulación)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1232: excepción aprobada y preguntas cerradas; creada al cerrar la revisión previa de la 015d)

## Contexto
**Origen**: criterio de la 015d que no se pudo hacer (hallazgo 4 de `previa-r1221-015d.md`). El usuario lo decidió el 2026-12-31 y aprobó ese día la excepción a la regla 32.
**Pruebas**: CE-102 de `pruebas-extension.md`.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), regla 32; `agua/obras-hidraulicas/especificacion.md` (aprobada), regla 3 y F1.
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0020 (aprobado), D2; ADR-0016 (aprobado), D3.
**Ensamblados**: Presentation y Simulation (vista previa) · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código)
- Cambiar ancho u hondo con dos o más puntos parte el trazo (`StrokeCut`). La acequia nueva toma su hondo como toma (`PlanHistory.Do`, `StrokeBed.AtItsDepth`): con menos hondo arranca más alta que el final de la anterior.
- El trazo terminado no guarda que el siguiente nació de un corte suyo.
- El final de la anterior depende del terreno: solo lo sabe la vista previa (`DitchTracePreview.Levels`). El comando ya lleva una cota absoluta (`Pins`), así que el manejador no cambia.

## Texto aprobado (usuario, 2026-12-31; ya está en las especificaciones)
- `extension.md`, regla 32, **Toma**: «Mientras el jugador no la toca, es igual al hondo y lo sigue. **La excepción es la acequia que empieza al partir un trazo por un cambio de ancho o de hondo: no empieza más alta que el final de la anterior y, si hace falta, su toma queda más honda que el hondo elegido** (decisión del usuario, 2026-12-31).»
- `obras-hidraulicas`, regla 3 (**Ancho, hondo y toma**) y variable `profundidad_toma` de F1: la misma excepción a «por defecto, igual al hondo».

## Criterios de aceptación
- [ ] Test antes, con la aserción que falla: terreno plano a 10,00 y pendiente 0; primera acequia de hondo 0,5 (final a 9,50); corte con hondo 0,3: la nueva arranca a 9,50 y no a 9,70. El manejador acepta el comando.
- [ ] En pendiente y con menos hondo tras el corte, la solera de arranque de la nueva no supera la solera final de la anterior.
- [ ] Si con el hondo elegido ya arranca igual o más baja, no cambia nada.
- [ ] Dos cortes seguidos: cada acequia se compara con la inmediatamente anterior.
- [ ] Un trazo que no nace de un corte (terminado y empezado aparte, aunque toque el final de otro) no tiene límite.
- [ ] Si la toma que hace falta pasa del máximo del tipo, el plano se rechaza con el motivo de hoy; no se arranca más alta en silencio.
- [ ] Si el jugador toca la toma de la acequia nueva, puede subirla por encima del final de la anterior.
- [ ] Si el final de la anterior cae en una boca, el límite cuenta igual, con la solera de su última cara.
- [ ] Deshacer el corte sigue siendo un solo paso, y rehacerlo devuelve el límite.

## Archivos
Producción: 4 previstos; se vuelven a contar al desbloquear.
- src/Presentation/Tools/PlanStroke.cs (que un trazo sigue a otro por un corte)
- src/Presentation/Tools/PlanHistory.cs (el corte lo marca)
- src/Simulation/Preview/DitchPlanEvaluator.cs (`DitchTrace` lo lleva y el evaluador aplica el límite)
- El archivo donde la 015 arme cada `DitchTrace` desde su `PlanStroke`

Tests: `tests/Simulation.Tests/Preview/DitchPlanEvaluatorTests*.cs` y `tests/Presentation.Tests/Tools/DitchOptionsTests.cs`.

## Fuera de alcance
- Unir las dos acequias en una sola.

## Preguntas abiertas
Ninguna. Cerradas el 2026-12-31 (decisión del usuario, las recomendadas):
- Si el jugador toca luego la toma de la acequia nueva, puede subirla por encima del final de la anterior: la excepción solo cubre la toma sin tocar.
- Si el final de la anterior cae en una boca, el límite cuenta, con la solera de su última cara.

## Qué cambia en el hash, la huella y el soak
El estado y los comandos no cambian. Toca `src/Simulation`: hash con río una vez (debe salir igual).

## Dependencias
- Depende de: 015d y 015 (integrada). El cambio de la regla 32 ya está aplicado.
- En serie con: las que toquen `PlanHistory.cs`, `PlanStroke.cs` o `DitchPlanEvaluator.cs`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
