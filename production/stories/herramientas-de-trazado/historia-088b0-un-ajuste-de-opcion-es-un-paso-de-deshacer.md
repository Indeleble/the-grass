# Historia 088b0: Un ajuste de opción es un paso de deshacer del plano

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-24)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r683)

## Contexto
**Origen**: la zanja ajusta ancho y profundidad mientras se dibuja, y la regla 6 dice que «una altura escrita o ajustada» y «un cambio de opción» son pasos de deshacer, en la misma pila que los puntos. `ToolPlan` (`src/Presentation/Tools/ToolPlan.cs`) solo sabe deshacer puntos, trazos y planos devueltos (`PlanHistory.cs:7-74`, `IPlanStep` interno). Una pila aparte para las opciones (como proponía la `TerrainTarget` de r680) desordenaría el deshacer: Ctrl+Z tiene que quitar lo último, sea un punto o un paso de profundidad. Es genérico: lo usarán también la cota del relleno (089b) y la altura del muro (088d).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 6 (qué es un paso; un paso nuevo borra lo que se podía rehacer; con el plano vacío, deshacer no hace nada) y regla 9 (las opciones se recuerdan).
**Pruebas**: CA-19 (deshacer y rehacer), la parte de las opciones.
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0011 (aprobado), `Presentation` sin Godot.
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] `ToolPlan.Adjust(Action apply, Action revert)` aplica el ajuste y, si el plano tiene algún punto, lo apila como paso: deshacer lo revierte, rehacer lo vuelve a aplicar, en orden con los puntos. Test antes que la implementación (aserción que falla: 2 puntos, un ajuste, 1 punto; deshacer dos veces deja 2 puntos y el ajuste revertido).
- [ ] Con el plano vacío el ajuste se aplica sin paso (la opción se recuerda para el siguiente trazo y deshacer no hace nada, regla 6) `[PREGUNTA: aplicada la recomendada]`.
- [ ] Un ajuste nuevo borra lo que se podía rehacer, como un punto; descartar el plano no revierte las opciones (regla 9).
- [ ] Cada ajuste, y cada deshacer o rehacer de un ajuste, sube `ToolPlan.Version` (`ToolPlan.cs:48`), para que la consulta vuelva a evaluar.
- [ ] Los tests de `ToolPlan` y de caminos siguen en verde sin cambiarlos.

## Archivos
Producción: 2 (≤ 5).
- src/Presentation/Tools/ToolPlan.cs
- src/Presentation/Tools/PlanHistory.cs (un `IPlanStep` de ajuste que no toca `PlanContent`)
Tests: `tests/Presentation.Tests/Tools/ToolPlanTests.cs` (casos nuevos).

## Fuera de alcance
- Qué opciones hay y sus límites: 088b (zanja), 089b (relleno), 088d (muro).

## Deuda
- `comprobar-deuda.ps1`: ninguna EXACTA de estos archivos ni CARPETA de `src/Presentation/Tools/`.

## Qué cambia en el hash, la huella y el soak
Nada. Sin soak.

## Dependencias
- Depende de: nada.
- Desbloquea: 088b.
- En paralelo con: 086, 087a, 087, 088a. En serie con cualquier historia que toque `ToolPlan.cs`.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: commit `a94b0861`: los tests de `ToolPlanTests` fallaban en la aserción de profundidad de deshacer (`Assert.Equal(1, depth)`) con `Adjust` aún sin comportamiento.
**Verde final**: commit `00f0ce1b`; `ToolPlanTests` en verde (batería de Presentation filtrada, 81 superadas junto a Controls). Build sin warnings.
**Batería final (2026-12-23, `-m:1`)**: `TheGrass.sln` filtro `Category!=Slow`: 0 fallos. Lentas de Content (381), Session (30) y SimCli (27) superadas, por el cambio en `data/` de 088a.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Revisión de código
Autorrevisión de la sesión: cambio mínimo en `ToolPlan.cs`; sin Godot. Pendiente la revisión independiente previa a integrar.

## Notas de cierre
**Cerrada**: 2026-12-24 (cierre en lote) · **Evidencias**: 2026-12-24-bateria.md (commit 61e283c5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: usuario, 2026-12-24: cierra las de logica y datos con las decisiones de las sesiones tal como estan; acepta cerrar con hallazgos abiertos de la epica que no afectan a estas historias
