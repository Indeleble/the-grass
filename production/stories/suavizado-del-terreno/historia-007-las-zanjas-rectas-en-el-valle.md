# Historia 007: Las zanjas rectas en el valle

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Rama**: `sesion/r1101-zanjas-en-el-valle` · **Última actualización**: 2026-12-29
> **Capa**: Presentación · **Tipo**: Visual · **Estimación**: L
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017 (aprobado; nota del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila 7. Notas de las fichas 003, 004 y 006.

Partida en dos, como prevé la propia ficha: **007 el terreno** (esta) y **007b la lámina de agua** (`historia-007b-la-lamina-sigue-la-forma.md`), las dos en la misma rama.

## Criterios de aceptación
- [x] En el valle, una zanja nueva se ve con la forma dibujada: campo, suelo sin excavar (color y hierba) y teselas conectados a la partida. `ValleyDugTests` (`Frame_AfterDigging_…`, `HeightsOf_…`, `Recolour_…`, `Regrass_…`, `Feed_…`) y capturas 01-05 y 08.
- [x] Sin zanjas con forma, el valle se ve como hoy (`Drawn_WithNothingDug_IsTheReplicaItself`). Caminos y hierba junto a una zanja se ven bien (captura 06).
- [x] Rellenar o volver a cavar actualiza el dibujo; sin cambios no se recalcula ni se reserva. `Frame_AfterFillingBack_…`, `Frame_WithoutChanges_…`; relleno jugado (capturas 07 y 09). Volver a cavar no se ha jugado.
- [x] **Terreno ≤ 2 ms de GPU medido en el valle**: máximo 1,57 ms (tabla abajo).
- [ ] Capturas revisadas por el usuario.

## Archivos (6)
`ValleyDug` (nuevo), `ValleyTerrainFeed`, `TerrainUploadPump`, `GreeneryFeed`, `TerrainUploader`, `ValleyView`.

## Dependencias
006, 011 y 012.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.

## Evidencias
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ValleyDugTests" -m:1`, con `ValleyDug` en firmas que no hacen nada): 8 de 11 fallan.
- `HeightsOf_UnderAShape_…`: `Assert.Equal() Failure · Expected: 100000 · Actual: 90000`.
- `Frame_AfterDigging_…`: `Assert.NotEmpty() Failure: Collection was empty`.
- Los 3 que pasan describen «sin nada excavado» o «sin cambios», que las firmas vacías ya cumplen.

**Verde final** (2026-12-29): `dotnet build TheGrass.sln -m:1` sin warnings; `dotnet format --verify-no-changes` limpio; `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: 3662 de presentación y 11324 de simulación pasan, 1 omitida, 0 fallan. Sin cambios en `src/Simulation`, `data/` ni SimCli: sin lentas, soak ni hash.

**GPU del terreno** (ventana 1600×900 con escala 3D 1,2, sin vsync, con sol; mediana menos la del fotograma sin nada en 3D, 0,142 ms; medidor temporal no incluido; datos en `production/informes/evidencias/suavizado-del-terreno-007/gpu-crudo.txt`):

| Vista | Terreno |
|---|---|
| 150 m, sin zanjas | 1,31 ms |
| 150 m, dos zanjas | 1,36 ms |
| Cerca, en el cruce | 1,57 ms |
| Rasante | 1,51 ms |

No se ha medido en la GPU mínima.

**Capturas** (`production/informes/evidencias/suavizado-del-terreno-007/`): 01-05 zanjas y cruce; 06 camino; 07 y 09 relleno; 08 zanja tras la revisión; 10 relleno con el recorte del agua apagado, para comparar. 01-07 son anteriores a los arreglos de la revisión de sombreadores.

## Pendientes
- Revisión de las capturas por el usuario. Qué mirar: borde recto de la zanja, color del agua, cruce y relleno.
- Cruce de dos zanjas de distinta profundidad: la segunda deja sin excavar unos 8 m² a los lados de la primera (aviso «Tramo sin excavar»). El corte que se ve lo cierra el dibujo, no la simulación, que no deja ningún tapón: el campo toma por talud de la primera zanja lo que ya bajó su talud. Lo arregla la historia 013 (`historia-013-el-cruce-con-talud-no-se-cierra.md`, en `main`).
- Al rellenar un tramo con agua quedan charcos en sus bordes. Salen igual con el recorte apagado (captura 10): vienen del agua por celdas.
- Volver a cavar sobre un relleno: sin jugar.

## Decisiones propias
- Partir en 007 (terreno) y 007b (agua). [PREGUNTA: aplicada la recomendada]
- Clase nueva `ValleyDug`, que entrega el suelo que se dibuja a subidas de alturas, color y hierba. [PREGUNTA: aplicada la recomendada]
- El suelo relleno desde los lados solo se dibuja en los chunks cuya tesela está en la tarjeta; sin sitio para la tesela, se ve el suelo real. [PREGUNTA: aplicada la recomendada]

## Revisión de código
Sesión propia más `godot-shaders-specialist` (solo lectura), sobre `30c960f3c`; arreglos hasta `468995ae1`. Los hallazgos de sombreadores son de la 007b y están en su ficha. En el terreno, el paso del campo a `dug_field.gdshaderinc` no cambia el comportamiento. Revisión independiente `previa-r1101-zanjas-en-el-valle.md` (2026-12-29): 4 hallazgos, arreglados; falta su repaso.
- Medio, sin zanjas cada cambio de hierba costaba 40 ms: `UndugGround` recorre ahora lo excavado o relleno y mira si hay cambios alrededor. Test antes: `Frame_WithNothingDugAndTheGrassChangedEverywhere_ReservesNothing` (`Expected: 0 · Actual: 808`); `Frame_WithTheGrassChangedEverywhere_…` guarda lo que sí se rehace. Batería rápida tras los arreglos: 3664 de presentación y 11324 de simulación pasan, 1 omitida, 0 fallan.
- Menor, nadie comprobaba que la hierba vuelva a subir: `Feed_…_RedrawsTheGroundAndItsGrass`; con la línea quitada falla (`Expected: [0] · Actual: []`).
- Menor, el corte del cruce se atribuía a la simulación: corregido en «Pendientes».
- Medio, el agua en roca: en la ficha 007b.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: capturas dadas por buenas sin verlas (los defectos saldran al jugar); decisiones menores sin recopilar
