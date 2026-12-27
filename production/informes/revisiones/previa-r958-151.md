# Revisión previa: `sesion/r958-151` (historia 151)

Revisor: r959, solo lectura, 2026-12-27. Diff `main...sesion/r958-151`, punta `4301d896a`. Sin compilar ni pasar tests: build, formato y pruebas son los que declara la ficha.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (vía corta, 2026-12-27): `7fcc318ed` añade la aserción; 29 tests en verde según la sesión. Aprobada.

El arreglo es correcto y cumple los tres criterios. Lo único abierto es un test que falta (una línea; cabe en la vía corta).

## Hallazgos
1. **Menor. El cambio «sin reglas no se calcula» no tiene test** (`src/Presentation/Tools/RoadPlanController.cs:99`). Antes, sin reglas de caminos, un plano de dos puntos decía «Calculando…» para siempre; ahora no. La ficha lo declara como decisión propia, pero ninguna prueba lo fija: los tests nuevos usan siempre reglas, y los dos casos sin herramienta de `RoadPlanControllerTests.cs:199` y `:216` no miran `HasSections`. Escenario: si alguien vuelve a `Plan.HasContent` para el caso sin reglas, el panel se queda otra vez en «Calculando…» y todo sigue en verde. Arreglo: en `Confirm_WithNoRules_IsAFailedQuery_AndSendsNothing`, que ya monta el controlador sin reglas, añadir `Assert.False(withoutRules.HasSections)` con un plano de dos puntos o más.

## Comprobado
- **CA-H151-1 y CA-H151-2**: `IsCalculating` y el borrado del resumen preguntan ahora lo mismo que decide si se lanza la consulta (`HasSections`), así que no pueden volver a divergir. Un trazo de un punto no da sección (`RoadPlanAssembler`, mínimo dos puntos). Con otro trazo ya terminado más un punto suelto sí hay secciones y se calcula como antes.
- **CA-H151-3**: Terreno no tiene el caso: `TerrainPlanController.HasEvaluatedPlan` mira los trazos con obra, y su `IsCalculating` y su resumen dependen de él. El test nuevo cubre el punto suelto y el deshacer.
- **Caché del ensamblado**: la clave es solo `ToolPlan.Version`, y basta: todo cambio del plano la sube (`Do`, `RaiseIf`, `Adjust`), el ensamblador y sus límites son fijos por controlador, y el resultado se construye entero (no guarda la lista viva de trazos). Un fotograma sin cambios no ensambla ni reserva; al cambiar el plano se ensambla una vez, como antes.
- **Respuestas atrasadas**: al deshacer con una consulta en vuelo, su respuesta lleva otra versión y `View` la descarta; el resumen no reaparece.
- **Marcas y herramienta cerrada**: sin cambios (`Marks is null` y `_open` se miran antes).
- **Otros consumidores**: `RoadScenarioRunner.IsWorking` lee `Feed.IsCalculating`; con un solo punto ya no espera en vano.
- **TDD y commits**: `test(...)` antes que `fix(...)`, y el fallo inicial es de aserción. El `using System.Linq` retirado no se usaba. Dos archivos de producción, dentro del tope.
- **Scripts**: `comprobar-historia.ps1` sin problemas; `comprobar-deuda.ps1`, ninguna deuda abierta en los archivos de la rama. Solo presentación: ni soak ni hash.

## Pendiente que no es hallazgo
- Decisión del usuario ya aplicada con la recomendada: sin reglas de caminos, el panel no dice «Calculando…».
- La ficha dice que la revisión independiente queda pendiente: la sesión de arreglo lo actualiza con este resultado.
