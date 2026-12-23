# Historia 041: El faldón sigue al terreno cuando cambian las celdas del borde

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (tras herramientas 088c)
> **Capa**: Presentación
> **Tipo**: Lógica (con captura)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r725: ficha nueva, paga TD-534)

## Contexto
**Origen**: TD-534 (`previa-r695`, hallazgo 3 de la [020a](historia-020a-faldon-y-borde-del-mapa.md)). Su disparador se cumple con la herramientas 088c, la primera que deja cambiar celdas del borde.
**Especificación**: `interfaz/camara-y-controles` (aprobada), borde del mapa (CA-46b).
**Requisitos**: TR-render-001.
**ADR** (aprobados): ADR-0017, D6 (el faldón va a la altura del borde); ADR-0010, D4 (réplica por trozos).
**Ensamblados**: Presentation, Game · **APIs de Godot**: `Node.AddChild`, `Node.QueueFree`

### Qué hay hoy (leído en el código, `a4d581b9`)
- `ValleyView.BuildSkirt` crea el faldón una sola vez y anula `_skirtSource` (`src/Game/Valley/ValleyView.cs:192-201`).
- `MapSkirt.Create` lee altura y sustrato de la celda del borde en la réplica (`src/Game/Terrain/MapSkirt.cs:83-95`): volver a llamarlo da el faldón al día.
- `ViewMirror.ChunkApplied` avisa de cada trozo que entra en la réplica (`src/Presentation/View/ViewMirror.cs:42-60`).

## Criterios de aceptación
- [ ] Una clase de `Presentation` sin Godot marca el faldón como viejo cuando entra un trozo de relieve o de sustrato que toca el borde del mapa (los cuatro lados y las esquinas), y no con un trozo interior ni con otra capa. Test antes que la implementación (firma que compile primero; aserción que falla: tras aplicar un trozo de relieve del borde oeste, no está viejo).
- [ ] La marca se consume: varios trozos del borde en el mismo fotograma dan una sola reconstrucción, y sin trozos nuevos no hay ninguna. Test.
- [ ] Cableado: `ValleyView` sustituye el faldón (nunca quedan dos) cuando la marca está puesta y el terreno ya está construido; la construcción inicial sigue siendo una. Sin trozos del borde no se reserva memoria por fotograma (se comprueba leyendo el código en la revisión).
- [ ] **Captura** (la revisa el usuario): excavar una zanja que llegue al borde oeste o norte y otra al este o sur; tras confirmar, el faldón baja con las celdas del borde, sin escalón ni hueco en la costura. **Qué debe mirar el usuario**: la costura, y en el este y el sur que las celdas del margen de D125 hayan bajado igual que el faldón (si el margen se queda viejo, es otro defecto y se anota como deuda).

## Archivos
Producción: 2 (≤ 5).
- src/Presentation/View/SkirtStaleness.cs (nuevo: qué trozos dejan viejo el faldón)
- src/Game/Valley/ValleyView.cs (se suscribe a la réplica y sustituye el nodo del faldón)

Tests: `tests/Presentation.Tests/View/SkirtStalenessTests.cs` (nuevo). Si `ArchitectureTests` exige listar la clase nueva por usar `LayerId`, se añade allí (test).

## Fuera de alcance
- Rehacer solo el lado cambiado; plantas, agua, humedad o caminos pintados en el faldón (el faldón copia el sustrato, no el dibujo de caminos).

## Deuda
- Paga **TD-534**.
- `comprobar-deuda.ps1` (`MapSkirt.cs`, `ValleyView.cs`, `ViewMirror.cs`): ninguna otra EXACTA.

## Qué cambia en el hash, la huella y el soak
Nada en la simulación. Sin soak.

## Dependencias
- Depende de: render 020a (integrada); herramientas 088c (para la captura).
- En serie con: toda historia que toque `ValleyView.cs` (088c, 091).

## Evidencias
**Tipo**: Lógica (con captura) · **Exigido**: test xUnit escrito antes que la implementación y en verde; captura revisada por el usuario.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
