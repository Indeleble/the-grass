# Historia 141b: Cuánto dura el motivo junto al cursor

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Hecha (2026-12-27) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: hallazgo m4 de `production/informes/revisiones/previa-r924-141.md` (arreglo en la misma rama que la 141)
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 15 · **ADR**: ADR-0011 (aprobado); ADR-0017 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Presentation, Game · **Cambia la simulación**: no.

La regla que retira el motivo estaba en `RoadEditNode` (`Game`), sin test, y comparaba lo resaltado (el camino entero) en vez del tramo sobre el que actúa Supr.

## Criterios de aceptación
- [x] CA-H141b-1: sin nada seleccionado, el motivo dura mientras Supr actuaría sobre el mismo tramo. Al pasar a otro tramo se retira, aunque sea del mismo camino y el resaltado no cambie. Se dice aunque el cursor se haya movido en ese mismo fotograma.
- [x] CA-H141b-2: con algo seleccionado, el motivo dura vaya donde vaya el cursor, hasta que cambia la selección.
- [x] CA-H141b-3: se retira al cambiar la subherramienta, el plano o las marcas, y no vuelve aunque se deshaga el cambio. En Trazar no depende de lo que haya bajo el cursor.

## Archivos (4)
`src/Presentation/Tools/RoadEditReason.cs` (nuevo: la regla), `src/Presentation/Tools/RoadEditInput.cs` (`Target`: sobre qué actúa Supr), `src/Game/Tools/RoadEditNode.cs` (solo escribe y coloca el texto), `src/Game/Valley/ValleyView.cs` (lo monta).
Tests: `tests/Presentation.Tests/Tools/RoadEditReasonTests.cs` (nuevo), `RoadEditNetwork.cs` (un camino de dos tramos).

## Fuera de alcance
El dibujo del motivo y los textos (141 y 148).

## Dependencias
140 y 141.

## Rendimiento
El tramo bajo el cursor solo se busca con un motivo a la vista o al pulsar Supr, y una vez por posición.

## Evidencias
**Fallo inicial** (`afce430c1`, firmas que compilan): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadEdit" -m:1` — 5 fallan y 141 pasan, por aserción: `Assert.Null() Failure: Value is not null` (4) y `Assert.Equal() Failure: Values differ` (`Target`).

**Verde final** (`63f5d7f8e`): build sin avisos y formato correcto. Rápidas de la solución: `Presentation.Tests` 2833 pasan, `Simulation.Tests` 10694 pasan y 1 omitida, 0 fallan. Lentas de `Presentation.Tests` en `Tools`, en Release: 4 pasan. Lentas de simulación y hash con río: no se pasan, no cambian ni la simulación ni `data/`.

Jugado: con trazos sin confirmar, Supr sobre un tramo; el motivo sigue al recorrer ese tramo y se va al pasar al otro tramo del mismo camino, con el resaltado igual.

## Decisiones propias
- Volver al tramo de antes no recupera el motivo: hay que pulsar Supr otra vez.

## Revisión de código
Fecha: 2026-12-27 · Veredicto: APPROVED (autorrevisión; falta el repaso independiente) · Commit: `63f5d7f8e`
- `Game` ya no decide nada sobre el motivo. Test antes que la implementación (`afce430c1`, `1e2f6df20`).
- Encontrado por los tests y arreglado: `Target` no miraba si se seguía en Editar.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Las de la 141.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta el 2026-12-27 el cierre de las 20 y las tres decisiones aplicadas (borrado: solo se unen tramos en los puntos tocados; profundidad en ladera desde el terreno del punto de unión; la cuña exterior entre dos anchos queda sin rellenar). Capturas aceptadas: 141, 088e2, 100b y 142.
