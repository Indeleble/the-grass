# Historia 041: El faldón sigue al terreno cuando cambian las celdas del borde

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: Lógica (con captura)
> **Estimación**: S
> **Rama**: sesion/r860-render-041
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26 (arreglo del hallazgo H1 de la revisión previa). Antes: 2026-12-24 (decisión del usuario: el faldón se rehace; ADR-0017 D6 cambiado)

## Contexto
**Origen**: TD-534 (`previa-r695`, hallazgo 3 de la [020a](historia-020a-faldon-y-borde-del-mapa.md)). Su disparador se cumple con la herramientas 088c, la primera que deja cambiar celdas del borde.
**Especificación**: `interfaz/camara-y-controles` (aprobada), borde del mapa (CA-46b).
**Requisitos**: TR-render-001.
**ADR** (aprobados): ADR-0017, D6 (cambiado el 2026-12-24): «un faldón, una malla sencilla que prolonga el borde del mapa hacia fuera con la altura del borde, hasta `distancia_vision_m` […]. Se genera al cargar y se rehace cuando cambian la altura o el sustrato de celdas del borde del mapa»; ADR-0010, D4 (réplica por trozos). CA-H020a-5 de la 020a («se construye una vez […] no se reconstruye») describe lo que entregó aquella historia y **queda superado por esta** en lo que toca a la reconstrucción; la 020a no se reescribe.
**Ensamblados**: Presentation, Game · **APIs de Godot**: `Node.AddChild`, `Node.QueueFree`

### Qué hay hoy (leído en el código, `af97825f`, r789)
- `ValleyView.BuildSkirt` crea el faldón una sola vez y anula `_skirtSource` (`src/Game/Valley/ValleyView.cs:233-243`; la fábrica, `:198-202`). Para sustituirlo hay que conservar la fábrica y la referencia al nodo. La réplica (`mirror`) es local de `Start` (`:137`): la suscripción se hace ahí y se quita en `_ExitTree`.
- `MapSkirt.Create` lee altura y sustrato de la celda del borde en la réplica (`src/Game/Terrain/MapSkirt.cs:83-95`): volver a llamarlo da el faldón al día.
- `ViewMirror.ChunkApplied` avisa de cada trozo que entra en la réplica (`src/Presentation/View/ViewMirror.cs:42-60`).

## Decisión del usuario (2026-12-24)
El faldón **se rehace** cuando cambia el terreno del borde. Consecuencia asumida: fuera del mapa se prolonga lo que haya en la última casilla del borde, así que una zanja que llegue al borde se ve como un surco recto que sigue hasta donde alcanza la vista, y un relleno, como una loma recta.

## Criterios de aceptación
- [x] (`SkirtStalenessTests`) Una clase de `Presentation` sin Godot marca el faldón como viejo cuando entra un trozo de relieve o de sustrato que toca el borde del mapa (los cuatro lados y las esquinas), y no con un trozo interior ni con otra capa. Test antes que la implementación (firma que compile primero; aserción que falla: tras aplicar un trozo de relieve del borde oeste, no está viejo).
- [x] (`TakeStale_AfterSeveralEdgeChunks_IsTrueOnlyOnce`, `TakeStale_WithoutChunks_IsFalse`) La marca se consume: varios trozos del borde en el mismo fotograma dan una sola reconstrucción, y sin trozos nuevos no hay ninguna. Test.
- [x] (lectura de `ValleyView.BuildSkirt`; la captura lo confirma) Cableado: `ValleyView` rehace el faldón (nunca quedan dos) cuando la marca está puesta y el terreno ya está construido; la construcción inicial sigue siendo una. Sin trozos del borde no se reserva memoria por fotograma (se comprueba leyendo el código en la revisión).
- [ ] **Coste de una reconstrucción**: la sesión mide con una sonda cuánto tarda rehacer el faldón entero (unos 16.000 vértices, en el hilo principal) y lo compara con `docs/20-arquitectura/rendimiento.md`; la cifra queda en Evidencias. Si no puede medir en reposo, queda como pendiente en la ficha. Un relleno largo junto al borde puede rehacerlo en muchos fotogramas seguidos: si una reconstrucción no cabe en el fotograma, la sesión para y lo consulta (no inventa un límite de frecuencia ni reparte el trabajo).
- [ ] **Captura** (la revisa el usuario): excavar una zanja que llegue al borde oeste o norte y otra al este o sur; tras confirmar, el faldón baja con las celdas del borde, sin escalón ni hueco en la costura. **Qué debe mirar el usuario**: el surco que la zanja deja fuera del mapa, prolongado en línea recta hasta el límite de la vista (es consecuencia de la decisión, no un fallo de la captura); la costura, y en el este y el sur que las celdas del margen de D125 hayan bajado igual que el faldón (si el margen se queda viejo, es otro defecto y se anota como deuda).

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
- Depende de: render 020a (integrada); herramientas 088c (para la captura; `Implementada` y en `main`). `ValleyView.cs` sin reclamos a 2026-12-25.
- En serie con: toda historia que toque `ValleyView.cs` (088c, 091).

## Evidencias
**Tipo**: Lógica (con captura) · **Exigido**: test xUnit escrito antes que la implementación y en verde; captura revisada por el usuario.
**Fallo inicial** (con firmas vacías que compilan): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~SkirtStalenessTests"` → 22 fallan, 4 pasan (los negativos); p. ej. `Mark_AReliefChunkOnTheEdge_LeavesTheSkirtStale(chunk: 1)`: `Assert.True() Failure · Expected: True · Actual: False`.
**Verde final**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~View"` → 359 pasan, 0 fallan (26 de `SkirtStalenessTests`); `src/Game` compila sin avisos; `dotnet format --verify-no-changes` de los 4 archivos, limpio; premisas sin hallazgos.
**Capturas**: PENDIENTE (usuario). Ver «Qué debe mirar el usuario» en el criterio de captura: excavar una zanja hasta el borde oeste o norte y otra hasta el este o sur; el faldón debe bajar sin escalón ni hueco en la costura; en este y sur, comprobar que el margen de D125 baja igual que el faldón (el bombeo de subida ya copia cada trozo del borde lejano en los bloques del margen, `TerrainRenderGrid.BlockCountOf`; falta verlo).
**Coste de una reconstrucción (antes del arreglo H1)**: sonda temporal (no está en ningún commit) con el juego en ventana, mapa real, 16.392 vértices, 12 reconstrucciones seguidas: mediana ≈ 4,5 ms (4,3–6,2 ms; un pico de 12,8 ms), en el hilo principal, sin contar la subida a la GPU del motor. Con los ≈ 5,9 ms de CPU del fotograma de `rendimiento.md` queda dentro de 16,7 ms, así que no se consulta ni se limita la frecuencia. **Medida hecha con otra sesión compilando: PENDIENTE repetirla en reposo.**

**Coste tras el arreglo H1 (2026-12-26)**: el faldón conserva nodo, malla, material y matrices, y solo reescribe alturas y colores. Sonda temporal (sin commit), 60 reconstrucciones, una por fotograma, Debug, carga de la máquina no controlada:

| | Mediana | Máximo | Bytes gestionados por reconstrucción |
|---|---|---|---|
| Antes | 3,81 y 4,05 ms | 5,64 y 5,85 ms | 3 705 544 (máx. 3 751 752) |
| Después | 2,75 y 2,86 ms | 3,05 y 3,09 ms | 440 |

Vértices, normales, colores e índices de la malla: mismo SHA-256 antes y después. **PENDIENTE repetir los tiempos en reposo.**

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED (autorrevisión; la independiente es de la principal) · Archivos: `SkirtStaleness.cs`, `ValleyView.cs`, `MapSkirt.cs` (solo comentario), `SkirtStalenessTests.cs`
- Sin cambios obligatorios ni sugerencias. TDD: `e2a301eb` (test) antes del `feat`. Sin reservas de memoria por fotograma sin trozos del borde: `BuildSkirt` solo lee un `bool`.
- Tras la revisión previa de r860 (H1): `MapSkirt` es un objeto descartable con `Rebuild`; presentación pura, verificada con la sonda (sin test).
- Excepción de tamaño: `ValleyView.cs` ya pasaba de 300 líneas; es la raíz de composición de la vista (cableado), y partirla queda fuera de esta historia.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
