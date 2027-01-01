# Historia 144: La red publicada dice qué obra reemplaza a cada tramo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Hecha (2026-12-27) · **Capa**: Núcleo · **Tipo**: Integración · **Estimación**: S
> **Origen**: previa r865, N2: un tramo en reemplazo y su obra nueva llegan los dos al mismo nodo y la vista no puede saber que son una sola rama
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 15; `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 11 · **ADR**: ADR-0010 (aprobado: la vista solo lee publicaciones)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Simulation · **Cambia la simulación**: no (solo la publicación; ni hash ni guardado).

## Criterios de aceptación
- [x] CA-H144-1: `PublishedRoadSection` da el id de la obra que lo reemplaza (`RoadNetwork.ReplacementOf`), o nada.
- [x] CA-H144-2: tras mover un nodo, cada tramo viejo publica su obra nueva; al terminar o cancelarse esa obra, la publicación siguiente ya no la da en ningún tramo vivo.

## Archivos (4)
`src/Simulation/Publication/PublishedRoadNetwork.cs` (propiedad `init` `ReplacedBy`, para no tocar a quien construye la fila), `src/Simulation/Roads/RoadNetworkPublisher.cs`, `src/Simulation/Roads/RoadNetwork.cs` (`HandOverReplacements` sube la revisión) y `src/Simulation/Roads/RoadNetwork.Saving.cs` (recibe el export, sin cambiar comportamiento).
Tests: `tests/Simulation.Tests/Roads/RoadNetworkPublisherReplacementTests.cs`.

## Dependencias
Ninguna.

## Evidencias
**Fallo inicial** (commit `62f4c76f`, solo tests y la propiedad vacía): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadNetworkPublisher"` → 4 fallan, 27 pasan.
- `Publish_AfterANodeIsMoved_GivesTheNewWorksOfEachOldSection`: `Expected: [3, 4] · Actual: [null, null]`.
- `Publish_AfterTheNewWorksEnd_NoLiveSectionGivesThem` (Built y Cancelled): `Expected: 3 · Actual: null`.
- `Publish_AfterTheReplacementsAreHandedOver_GivesTheOneThatTookThemOver`: `Expected: 4 · Actual: null`.

**Verde final**:
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 2619 + 10492 pasan, 0 fallan, 6 omitidas. Tras quitar después dos `using`: `FullyQualifiedName~Roads.`, 1215 pasan, 0 fallan, 6 omitidas.
- Lentas de `Session`, `SimCli` y `Publication`: 60 pasan, 1 omitida (antes de los dos `refactor`, que no cambian comportamiento).
- Tras el `feat`, `Roads`, `Publication`, `Preview` y `SessionRoad` sin filtro de categoría (rápidas y lentas): 1325 pasan, 6 omitidas.
- `dotnet build` sin avisos; `dotnet format --verify-no-changes` limpio.
- SimCli Release, semilla 1, 1 día, con río: 12:00 `1622e6deff71784a` (el de `sesiones.md`), 24:00 `1ba03d3a9faf04ae` (medido antes del segundo `refactor`).

**Criterios**: CA-H144-1 `Publish_ASectionThatNothingReplaces_GivesNoReplacement`, `Publish_AfterANodeIsMoved_…`, `Publish_AfterTheReplacementsAreHandedOver_…`; CA-H144-2 `Publish_AfterANodeIsMoved_…` y `Publish_AfterTheNewWorksEnd_…`.

**Deuda**: TD-465 (`RoadNetwork.cs`, filas muertas) no se paga aquí: quitar filas cambia el hash y el guardado, fuera de esta historia, y su disparador (medida del guardado o soak largo con ediciones) no se ha cumplido. Destino: `production/stories/caminos/historia-035-purgar-filas-muertas.md` (bloqueada por la 032). De las CARPETA, ningún disparador cumplido.

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED (autorrevisión de la sesión; falta la independiente) · Archivos: los cuatro de arriba y sus tests
1. `HandOverReplacements` cambiaba lo publicado sin subir la revisión — Consecuencia: publicación atrasada si no le seguía otra transición — Propuesta: arreglado en `6fe37604`.
2. `RoadNetwork.cs` pasaba de 300 líneas — Propuesta: reducido en `4e1b994a` de 397 a 335 (`RoadNetwork.Saving.cs` pasa de 214 a 276); sigue por encima del umbral orientativo. Excepción: lo que queda es el estado de la red y sus transiciones y reemplazos, que comparten campos privados; partirlo más excede esta historia.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta el 2026-12-27 el cierre de las 20 y las tres decisiones aplicadas (borrado: solo se unen tramos en los puntos tocados; profundidad en ladera desde el terreno del punto de unión; la cuña exterior entre dos anchos queda sin rellenar). Capturas aceptadas: 141, 088e2, 100b y 142.
