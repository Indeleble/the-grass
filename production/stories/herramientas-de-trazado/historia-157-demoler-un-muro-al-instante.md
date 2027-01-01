# Historia 157: Demoler un muro al instante: la orden y la marca (primera parte)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación · **Tipo**: Integración · **Estimación**: M
> **Origen**: decisión del usuario, 2026-12-28; sale de la parte «demoler» de la herramientas 005 (CA-92).
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada); `interfaz/herramientas-de-trazado` (aprobada) · **ADR**: ADR-0016 D2 (aprobado)
> **Última actualización**: 2026-12-30

## Partición (2026-12-30)
Contada contra el código, la historia entera pasa de 5 archivos (publicación, lógica de la marca, textos, entrada de Editar, confirmación, dibujo de la marca y montaje). Se parte:
- **157 (esta):** el muro publicado dice cuál es, y la lógica de señalar, marcar, confirmar y devolver la orden. Sin Godot.
- **157-2, 157-3 y 157-4:** la tecla y el envío, el diálogo, y la marca visible con las capturas. **Hasta la 157-3, el jugador todavía no puede demoler desde el juego.**

## Criterios de aceptación
- [x] Señalar un muro construido lo marca, y confirmar envía `terraforming.demolish_wall` del muro entero (lógica; la tecla, en 157-2; la marca visible, en 157-4). Test antes. — `WallDemolitionControllerTests`
- [x] En la partida, el muro desaparece sin colonos, en el paso siguiente, con el terreno como estaba. — `DemolishingThePublishedWall_TakesItDownInTheNextStep_...` (muro sin desnivel)
- [x] No crea piedra ni madera (el muro no consumió material; terraformación 042). — el mismo test (acopios a 0)
- [x] Un muro sin terminar se rechaza con su motivo, en inglés y español. — `WallDemolitionTests` (rechazo), `TextOf_EachReasonOfADemolition_HasItsOwnText` y los dos `tools.po`
- [x] Guardar, cargar y continuar da el mismo hash. — `ADemolition_SavedLoadedAndContinued_GivesTheSameHash`
- [x] Demoler por trozos, subir, bajar y recortar quedan fuera (herramientas 005, terraformación 030-033).

La malla del muro que desaparece y el agua retenida que baja se comprueban a la vista en 157-4.

## Archivos
- src/Simulation/World/Terraforming/WallSupport.cs
- src/Presentation/Tools/WallDemolitionController.cs (nuevo)
- src/Presentation/View/RoadFieldTile.cs
- data/locale/en/tools.po
- data/locale/es/tools.po

## Dependencias
Terraformación 012b (hecha) y herramientas 088d4b. Comparte la herramienta de borrar con caminos 040.

## Evidencias
**Fallo inicial** (con las firmas puestas y sin comportamiento):
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WallDemolitionSessionTests" -m:1` → 3 fallan de 3: `Assert.NotEqual() Failure: Values are equal · Expected: Not WallId { Value = 0 } · Actual: WallId { Value = 0 }` (`ThePublishedSections_SayWhichWallTheyAreOf`) y `Command 'terraforming.demolish_wall' is malformed: it has no wall` (los otros dos).
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~WallDemolitionControllerTests" -m:1` → 14 fallan de 14: `System.NotImplementedException`.

**Verde final** (2026-12-30):
- `dotnet build -m:1` → 0 advertencias; `dotnet format --verify-no-changes` sin cambios.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 3763 de 3763; Simulation 11699 bien, 1 fallo (la lista de tipos permitidos de `ArchitectureTests`), 1 omitido. Añadidos el comando, sus rechazos y `WallId` a la lista, `--filter "FullyQualifiedName~Architecture"` → 516 de 516. Después se quitó un `using` de un test (`396964b86`).
- Arreglos de la revisión previa (2026-12-30). Fallo inicial: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~WallDemolitionController" -m:1` → 2 fallan de 18: `Assert.Empty() Failure: Collection was not empty` (muro aceptado y aún en pie) y `Assert.All() Failure: 4 out of 4` (`tools.rejected.other`). Verde: mismo proyecto, `--filter "FullyQualifiedName~WallDemolitionController|FullyQualifiedName~Text"` → 1014 de 1014.
- `dotnet test tests/Simulation.Tests -c Release --filter "Category=Slow&FullyQualifiedName~World" -m:1` → 9 de 9.
- SimCli `-c Release -- --seed 1 --days 1` → día 1 12:00 `53c88b320adbd892` (el de referencia; el hash no cambia).

## Desviaciones y decisiones
- `[PREGUNTA: aplicada la recomendada]` «El muro entero» es el muro de la simulación (un tramo recto); un muro dibujado con un quiebro son dos.
- La demolición corta el talud del lado alto (regla 9, aprobada): con desnivel el terreno no queda «como estaba». **Decidido por el usuario (2026-12-30): se queda así.**
- Se pueden marcar varios muros y confirmar envía una orden por muro.
- Texto propio para `wall_without_support` (demoler dejaría otro muro sin apoyo); los demás motivos de obra usan los del terreno.
- `RoadFieldSection.DistanceToSegment` pasa a `internal` para no repetirla.

## Revisión de código
Autorrevisión de la sesión, 2026-12-30, sobre `ace0f7794`. **No sustituye a la revisión independiente**, que sigue pendiente (toca `src/Simulation`). Sin hallazgos abiertos propios. Visto: el campo `Wall` es solo publicado (no entra en el guardado ni en el hash); `WallDemolitionController` aún no lo usa nadie hasta la 157-2.

Revisión independiente (r1152, `previa-r1150-demoler-muro.md`, sobre `396964b86`): 4 hallazgos (1 medio, 3 menores), los 4 arreglados en la rama; falta el repaso del revisor.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2027-01-01: el usuario da por bueno el muro marcado; la senal de demolicion en cola con el juego en pausa se anade mas adelante.
