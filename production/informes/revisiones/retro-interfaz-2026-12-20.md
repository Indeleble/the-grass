---
estado: borrador
fecha: 2026-12-20
---
# Revisión independiente retroactiva: comandos, entidades, textos traducibles y herramientas 013-018a

Sesión de solo lectura `r436-retro-interfaz`, 2026-12-20. Regla 1 de «Revisión independiente y agentes especialistas» y «Revisión de código, siempre en dos pasos» (`.claude/rules/sesiones.md`).

## Filtro sin modelo
- `tools/comprobar-premisas.ps1`: sin hallazgos en `src/Simulation/Commands`, `src/Simulation/Entities`, `src/Simulation/Publication`, `src/Content/Locale`, `src/Presentation/Text`, `src/Presentation/Tools`, `src/Game` y `src/ModApi`.
- Última batería: `production/informes/baterias/2026-12-19-bateria-b.md` (cc04f63f, PASS, 1878 + 9474). No he compilado ni pasado tests.
- Fuera por estar ya revisado: 015b-3 a 026 (r294), 017a, 017b, 019 y 032-036 (r322), 028-033 (especialista), 018a-2 (`previa-r324`), 018b-1a (`previa-r343`). No repito nada de `hallazgos-abiertos.md`.

## Qué he leído
- Comandos: `CommandQueue`, `CommandQueueSaving` (013, 014), `PlayerCommandInbox`, `ModCommandScope` (011, 015), `CommandTypeRegistry` (forma), y el orden de `StockFlowOwners`, `RejectionCounters` y `EmitterTable` (018, 019).
- Entidades: `EntityTable`, `StructuralChangeBuffer`, `TableImport`.
- Textos: `TextCatalogue`, `LanguageChooser`; claves usadas en `src/` contra `data/locale/en` y `es`; los tests `NoLiteralsInCodeTests`, `SourceLiteralScanner` y `LocaleCoverageTests`.
- Herramientas: `PublishedRoadNetwork` (013a), `TerrainPublisher` y `ViewInterest` (014, 014a, 014b), `CaptureTerrainReader`, `CaptureEarthworksReader`, `CaptureWorkOrderSites` (015a, 015b-1, 015b-2), `ToolSelector` (017p), `RoadToolNode`, `RoadToolInput` y `GodotInputAdapter` (018a-1).

Comprobado leyendo, y está bien:
- **Comandos.** Solo `ApplyPending` aplica; cada comando pasa `Validate` antes de `Apply` (`CommandQueue.cs:302-305`). El orden es el de `CommandKey`, y los diccionarios solo se consultan o se recorren ordenados (`CommandQueueSaving.cs:181-184`, `:196-197`). Una carga lo lee y valida todo antes de tocar la cola (`:32-46`).
- **Entidades.** Los ids nunca se reutilizan: `NextId` se guarda y la importación exige que vaya por delante del último id (`TableImport.cs:24-28`). Las altas por partición se emiten en orden de partición y de llamada (`StructuralChangeBuffer.cs:78-88`).
- **Textos.** Todas las claves escritas en `src/` existen en `en` y en `es`. No hay literales asignados a textos en `.cs` ni en `.tscn` (Grep, y lo vigila CA-23). `data/` de simulación no lleva textos para el jugador. `es` cubre todas las claves de `en` y lleva los géneros (CA-24).
- **Herramientas 013-015b.** Los lectores de la captura lanzan con lo que no se ha capturado y no dan un valor por defecto (`CaptureTerrainReader.cs:33-48`). La región de la herramienta se olvida al salir del trozo (`TerrainPublisher.cs:57-67`).

## Hallazgos

### Medio
**M1. Con un botón enfocado, Enter no termina el trazo y pulsa el botón** (historia 018a-1, Implementada).
- `GodotInputAdapter.cs:112-115` impide que un control enfocado se quede con Espacio, Tab y las flechas (`IsNavigationKey`, `:134-135`), pero no con Enter ni con Enter del teclado numérico. `RoadToolNode.cs:97-114` lee Enter en `_UnhandledInput`, así que solo le llega si ningún control lo ha usado antes.
- No hay `focus_mode` en ningún archivo de `src/Game` (Grep), así que los botones del selector y del panel (Dibujar, Deshacer, Rehacer…) se quedan el foco al pulsarlos con el ratón. En Godot, `ui_accept` (Enter, Enter numérico y Espacio) activa el botón que tiene el foco.
- Escenario: el jugador pulsa «Deshacer» con el ratón, sigue trazando en el valle con clics y pulsa Enter para acabar el trazo. Si el botón conserva el foco, Enter deshace otra vez en vez de terminar el trazo. Con «Dibujar» o «Caminos» enfocados, Enter no hace nada visible y el trazo sigue abierto.
- Sin verificar en ejecución: si hacer clic en el valle quita el foco al botón. Basta una captura o `simulate_input`: pulsar «Deshacer», hacer dos clics en el valle y pulsar Enter.
- Arreglo: el mismo trato que Espacio (añadir `Key.Enter` y `Key.KpEnter` a `IsNavigationKey`), o `FocusMode = None` en los botones de las herramientas. Es una historia de ≤ 2 archivos con test de `RoadToolInput` o de entrada.

### Menor
**m1. La marca del texto ausente es `[[clave]]`, pero los documentos dicen `⟦clave⟧`** (textos-traducibles 006, Hecha).
- `TextCatalogue.cs:227` y sus tests (`[[ui.menu.greeting]]`, `[[]]`) usan corchetes dobles desde `dea3f288` («la tipografía no tiene U+27E6 ni U+27E7, aprobado por el usuario, 2026-12-11»).
- ADR-0027 D3 (aprobado), la especificación y `pruebas.md` de idioma-y-textos, el manifiesto de control y la ficha 006 (título y CA-06) siguen diciendo `⟦clave⟧`. Ninguno de ellos recoge el cambio (Grep de `[[clave]]` vacío en `docs/` y `production/stories/`).
- Escenario: quien escriba la herramienta de traductores o un test de mods según el ADR buscará `⟦…⟧` y no encontrará las claves ausentes.
- Arreglo: `/propagate-design-change` en la principal, que es quien puede editar el ADR aprobado. No toca el código.

## Descartados (verificados, sin consecuencia)
- **Un manejador que lanza deja la cola inutilizable** (`_isApplying` queda a `true`, `CommandQueue.cs:96-117`): está documentado como defecto del juego, no de la entrada.
- **`ModCommandScope.Hold` comprueba la forma pero no que haya manejador** (`:74-79`): un tipo sin manejador es un fallo de montaje, y `Commit` ya lo prevé (`:52-53`).
- **`CommandTypeRegistry` recorre `GetFields` sin orden fijo** (`:144`): solo cambia cuál de los arrays sin asignar se nombra primero en el mensaje.
- **`LanguageChooser.DefaultLanguage` cae en `en` aunque no esté instalado** (`:129`): el juego base siempre trae `en`.
- **`ToolPanel` muestra el id de un recurso sin nombre conocido** (`:294`): es de la 017b, ya revisada por r322.

## Criterios y tests
- He revisado las aserciones de CA-23 (`NoLiteralsInCodeTests`) y CA-24 (`LocaleCoverageTests`). No hay casos vacíos: cada caso afirma un número exacto de hallazgos o una lista vacía.
- El detector de literales solo mira `Text`, `TooltipText`, `PlaceholderText` y `Title`, no `AddItem` ni `SetTabTitle`. Hoy `src/Game` no los usa (Grep), así que no es un hallazgo; conviene ampliarlo cuando llegue el primer `OptionButton` o la primera pestaña.

## Veredicto por historia
| Historia | Veredicto |
|---|---|
| comandos 001-019 | APROBADAS |
| entidades 001-015 | APROBADAS |
| textos-traducibles 001-017 | APROBADAS; la 006 con la deriva documental m1 |
| herramientas 013a, 013b, 014, 014a, 014b, 015a, 015b-1, 015b-2, 017p | APROBADAS (la 016 ya la cubrió r294) |

Alcance de la pasada: he leído los archivos de la lista de arriba, no todo el módulo. De `Content/Locale` (`PoFileParser`, `LocaleMerger`), de los validadores de `Presentation/Text` y de `ChildTable`, `KeyedTable` e `IdIndex` solo he pasado el filtro: «APROBADAS» quiere decir «sin hallazgos en lo leído».
| herramientas 018a-1 | CON DEFECTOS (M1); además, captura CA-H018a1-3 pendiente |

Hallazgos: 0/1/1
