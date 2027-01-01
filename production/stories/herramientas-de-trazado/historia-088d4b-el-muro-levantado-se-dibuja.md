# Historia 088d4b: El muro levantado se dibuja

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-30)
> **Rama**: sesion/r1062-088d4b
> **Capa**: Presentación · **Tipo**: Visual · **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-28 (r1062: implementada; falta la comprobación en el juego y la captura)

## Contexto
Decisión del usuario (2026-12-25): el muro construido se dibuja igual que el alzado previo ([088d3b1](historia-088d3b1-el-alzado-de-la-presa-montado.md) y [088d3b2](historia-088d3b2-el-boton-muro-se-enciende.md)), pero sólido.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 18 y 23 · **ADR**: ADR-0029 (aprobado) · **APIs de Godot**: `ArrayMesh`, `MeshInstance3D`

## Criterios de aceptación
- [ ] Tras terminar el muro se ve sobre la línea dibujada, sólido, de su coronación recta hasta el suelo y sin huecos debajo, y sigue viéndose al cambiar de herramienta o sin ninguna. Los recorridos de la [088d4](historia-088d4-el-muro-levantado-se-ve.md) se muestrean con la misma función de `WallProfile` y el mismo suelo que el alzado previo: no hay una segunda geometría.
- [x] Al demolerlo desaparece. — `TakeDrawing_AfterTheWallsAreDemolished_GivesAnEmptyDrawingOnce` y `Apply_APublicationWithoutADemolishedSection_NoLongerHasIt` (088d4). En el juego no se puede probar: no hay herramienta para pedir la demolición.
- [x] La malla se rehace cuando cambian los muros publicados o el relieve de un chunk bajo ellos o contiguo (`ViewMirror.ChunkApplied` con la capa `relief.Id`, como en la [088d3b2](historia-088d3b2-el-boton-muro-se-enciende.md)), como mucho una vez por fotograma, y no en otro caso. — `BuiltWallSightTests`: `OnChunkApplied_…`, `TakeDrawing_TheSameWallsAndGround_GivesNothingAgain`
- [ ] En el juego: con un muro levantado en ladera, excavar a su lado hasta la cota de su base (lo admite D94) no deja hueco bajo él.
- [ ] Captura (la revisa el usuario), semilla anotada: el mismo muro antes de confirmar (alzado translúcido) y ya levantado (sólido), y uno en oblicuo. Qué debe mirar: ¿es el mismo muro, apoya en el suelo y el agua queda detrás?

## Archivos (4)
`src/Presentation/Tools/BuiltWallSight.cs` (nuevo: cuándo rehacer y con qué puntos), `src/Game/Tools/BuiltWallsNode.cs` (nuevo: material sólido y `WallRibbon`), `src/Game/Valley/ValleyView.cs` (composición: crea `BuiltWalls`, lo pasa en `ValleyConsumers.Walls` y monta el nodo), `src/Game/Valley/ValleyTools.cs` (da el `WallGround` del alzado previo). `WallRibbon.cs` no cambia: admite cualquier material.
Test: `tests/Presentation.Tests/Tools/BuiltWallSightTests.cs` (nuevo).

## Dependencias
[088d3a](historia-088d3a-el-perfil-de-la-presa-y-sus-teclas.md) (`WallProfile` y su muestreo), [088d3b1](historia-088d3b1-el-alzado-de-la-presa-montado.md) (la malla `WallRibbon`), [088d3b2](historia-088d3b2-el-boton-muro-se-enciende.md) (Muro encendido, para construirlo en la captura) y [088d4](historia-088d4-el-muro-levantado-se-ve.md) (los recorridos).
**Series por archivo (cruce r796, al día el 2026-12-27, con las fichas sin cerrar)**: `ValleyView.cs`: caminos 038, herramientas 020 y 048, obras-hidráulicas 016 y 017, render 020b, vegetación 019 y herramientas 088d3b2 (la 032b ya está integrada); `WallRibbon.cs`: 088d3b1.

## Evidencias
**Tipo**: Visual · **Exigido**: captura revisada por el usuario.
**Fallo inicial** (lo decidible sin Godot): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~BuiltWallSight" -m:1` → `Con error: 16, Superado: 0`; todos con `System.NotImplementedException` en `BuiltWallSight.TakeDrawing` (p. ej. `TakeDrawing_AWallOnASlope_IsTheProfileOfItsLineWithTheFootSunk`).
**Verde final** (2026-12-28): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 3481 pasan; Simulation 11054 pasan y 1 omitido; 0 fallan. Lentas de `Tools` de Presentation en Release: 5/5. `dotnet build` sin warnings; `dotnet format --verify-no-changes` sin salida. Tras quitar después dos `using` del test: `BuiltWall` 34/34 y `comprobar-antes-de-revisar.ps1` sin `using` sin uso ni otros hallazgos. Sin soak ni hash (no cambia la simulación ni `data/`).
**Commits**: test `d96a644d9` → feat `56bbd6aad`.
**Arreglo de la revisión previa** (2026-12-28). Fallo inicial: `BuiltWallSight` → 2 fallan, 15 pasan; `TakeDrawing_AWallAcrossASquareWithOneHighCentre_HasItsFootUnderTheThreeLowOnes` (`3 out of 4 items`, pie a 0,21–1,19 m sobre los centros a 0 m) y `TakeDrawing_AWallOnASlope_…` (`Collections differ`). Verde final: rápidas Presentation 3482 y Simulation 11054 (1 omitido), 0 fallan; lentas de `Tools` en Release 5/5. Commits: test `685b82273` → fix `03d63c90b`; línea `f5e37bc21` (solo dibujo).

**Comprobación en el juego (pendiente, la hace la principal)**
Arranque: este worktree (o `main` ya integrado) con `--seed development`. Salida de depuración sin errores.
1. **CA-1 y primera captura.** `T`, botón Muro. En una ladera junto al cauce, dos clics (uno alto y otro bajo) y `AvPág` hasta 1,5 m. Capturar el alzado translúcido (a) antes de confirmar.
2. **CA-1 y segunda captura.** Confirmar, `Espacio`, velocidad `4` o `5` hasta que la obra termine. Capturar (b) desde la misma cámara: muro opaco gris, con la línea oscura en la coronación y los extremos, sobre la misma línea, hasta el suelo y sin luz por debajo. Antes de terminar no se ve (solo se publican los acabados; las secciones aparecen según terminan).
3. **CA-1, sin herramienta.** `Esc` (o clic derecho) hasta cerrar la herramienta y abrir Caminos con `C`: el muro sigue igual.
4. **Oblicuo (c).** Arrastrar con el botón central hasta verlo en diagonal; con agua detrás, comprobar que queda del lado de dentro. Trazar y levantar además un muro a unos 30° con un quiebro: sin escalones y sin huecos en el vértice.
5. **CA-4.** `T`, Excavar: una zanja pegada al pie del muro de la ladera, sin pisar su línea, con la profundidad que baje el suelo hasta la cota de su base. Confirmar y esperar: el pie del muro baja con el suelo y no queda hueco. Mirarlo de cerca desde ambos lados y capturar.
6. **CA-2.** No se puede en el juego (sin herramienta de demoler).

Qué debe mirar el usuario: ¿es el mismo muro que el alzado, apoya en el suelo y el agua queda detrás? ¿Se lee bien sin sombreado (color plano)?
**Capturas**: NO VERIFICADA — la sesión no puede ejecutar el juego.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] Color del muro: el `unknown_colour` de `plan_view` (gris) en opaco, con la línea de coronación y extremos oscurecida con `plan_view.border_shade`, como el alzado previo. Sin dato nuevo; color plano, sin sombreado.
- [PREGUNTA: aplicada la recomendada] El pie de cada punto baja al centro de celda más bajo que lo rodea (ningún triángulo del suelo queda por debajo) y 0,25 m más (valor técnico en `BuiltWallSight`) para la malla gruesa del terreno lejano. La línea del pie de `WallRibbon` queda por ello bajo tierra.
- «Contiguo» son los ocho chunks vecinos de la caja de cada tramo de línea.

## Revisión de código
Autorrevisión de la sesión r1062 (2026-12-28), tras `comprobar-antes-de-revisar.ps1`. No sustituye a la revisión independiente.
- **Arquitectura**: la decisión está en Presentation, con tests; `BuiltWallsNode` solo pinta. Mismo `WallProfile.Sample` y el mismo objeto `WallGround` que el alzado previo.
- **Memoria**: sin cambios, `TakeDrawing` y `OnChunkApplied` no reservan; al rehacer se reconstruyen todos los muros, como mucho una vez por fotograma.
- **Suscripción**: va dentro de `_layOnNewGround`, que `_ExitTree` ya suelta.
- **Deuda**: `comprobar-deuda.ps1 -Rama` sin avisos.
- Revisión previa r1064: dos hallazgos (pie del muro y tono de la línea), arreglados; pendiente el repaso del revisor.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
