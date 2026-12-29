# Historia 007: Las zanjas rectas en el valle

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: En curso
> **Rama**: `sesion/r1101-zanjas-en-el-valle` · **Última actualización**: 2026-12-29
> **Capa**: Presentación · **Tipo**: Visual · **Estimación**: L
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017 (aprobado; nota del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila 7. Notas de las fichas 003, 004 y 006.

Partida en dos, como prevé la propia ficha: **007 el terreno** (esta) y **007b la lámina de agua** (`historia-007b-la-lamina-sigue-la-forma.md`), las dos en la misma rama.

## Criterios de aceptación
- [ ] En el valle, una zanja nueva se ve con la forma dibujada: campo, suelo sin excavar (color y hierba) y teselas conectados a la partida. Test antes en lo que no es sombreador.
- [ ] Sin zanjas con forma, el valle se ve como hoy. Caminos y hierba junto a una zanja se ven bien.
- [ ] Rellenar o volver a cavar actualiza el dibujo; sin cambios no se recalcula ni se reserva.
- [ ] **Terreno ≤ 2 ms de GPU medido en el valle**; si no cabe, se informa con las medidas antes de buscar otra variante.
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
