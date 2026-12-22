# Revisión previa: sesion/r632-023b0 (historia 023b-0)

> **Fecha**: 2026-12-22 · **Revisor**: sesión r637-previa-023b0 (solo lectura, Opus) · **Diff**: `main...sesion/r632-023b0` (6 commits, `20cafb0b..a6d7c9bc`)

## Filtro sin modelo
- `tools/comprobar-premisas.ps1`: sin hallazgos.
- `tools/comprobar-deuda.ps1 -Rama sesion/r632-023b0`: 19 deudas CARPETA de `src/Content`, ninguna EXACTA; ningún disparador lo cumple esta rama (no toca capas, nombres ni validadores cruzados).
- Batería: no se ejecuta (solo lectura); la ficha anota rápidas, lentas de Content/Session/SimCli y el punto del día 1 (`b8dd4e089ab7259d`).

## Lo comprobado sin defecto
- **TDD**: `test` 20cafb0b antes del `feat` 1293c26b; `test` fcfa36c8 y 44a7c9e8 antes del `fix` 62c25e5e. Fallo inicial con aserción (`Expected: 1024 · Actual: 0`). La desviación del ciclo (segundo `test` que relaja una aserción demasiado estricta antes del `fix`) está anotada y es correcta.
- **Criterios**: CA-1, 1b, 2, 3 tienen test; CA-4 se ve en `terrain_view.jsonc:29-45`; CA-5 en Evidencias. Ningún consumidor de `RoadInWorksColour`/`RoadPatternStepMm` en `src/Game` (grep vacío).
- **Migración** (`src/Content/TerrainViewBinding.cs:84-101`): determinista (valores fijos, `decimal`, sin orden dependiente de diccionarios); corre sobre una copia (`SchemaMigrations.TryMigrate`), sin reescribir el archivo (A-0007). Un archivo mal formado (lista que no es lista, entradas que no son objetos) se deja intacto y lo nombra la validación, no «migration failed».
- **`VersionTwoRoadValues`** (`TerrainViewBinding.cs:62-73`): excepción justificada. Una migración debe dar siempre lo mismo diga lo que diga `data/` después; leerlo de `data/` haría que un mod de versión 1 cambiara de aspecto al retocar la base. Lleva el comentario del porqué que exige CLAUDE.md. Duplica hoy los valores de `terrain_view.jsonc`, por diseño.
- **Rangos** (`terrain_view.schema.json:32-38`): fracciones 0-1, `road_tiles_resident_max` 1-2047 con `description`, enteros ≥ 1; `x-class: natural` igual que `dismantle_work_fraction`. Tests en los bordes (1, 2047, 0, 1) y fuera (0, 2048, 1,5, −0,1).
- **Hash**: tabla de presentación (ADR-0007 D11), punto del día 1 igual.

## Hallazgos
1. **Menor — la ficha y el test prometen migrar «el archivo de un mod de hoy», y los mods no se migran.** `TerrainViewDataTests.cs:212` («a file of version 1, as a mod writes it today, is migrated») y CA-H023b0-2. Los mods no traen archivos de `terrain_view`: traen capas `add`/`replace`/`patch` (ADR-0007 D5, `ContentLayer.cs`), sin `schema_version`, que `LayerTableSchema` valida contra el esquema actual (`LayerTableSchema.cs:181,192`) sin pasar por `SchemaMigrations`. Escenario: un mod con `patch` `{ "id": "default", "road_in_works_colour": "#ff0000" }`, o un `replace` de `default` copiado del archivo de versión 1, se rechaza entero (`additionalProperties: false` y siete claves requeridas que no tiene), en vez de migrarse como dice la ficha. El comportamiento es aceptable (rechazo con error, no corrupción), pero la ficha lo describe mal y nada lo fija. **Arreglo**: corregir el comentario del test y la nota de CA-H023b0-2 (la migración cubre archivos completos; una capa con las claves retiradas se rechaza nombrándolas) y añadir un test de capa `patch` con `road_in_works_colour` que compruebe el rechazo con la clave en el error. Si el usuario quiere que las capas también migren, es diseño de ADR-0007, no de esta historia: `[PREGUNTA]` en la ficha.
2. **Menor — el test del archivo mal formado no cubre la rama que dice cubrir.** `Load_VersionOneWithoutItsList_IsRejectedNamingTheList` (`TerrainViewDataTests.cs:232-241`) escribe `"terrain_view": [7]`: la lista existe, lo que no es objeto es la entrada. La rama `tree[Name] as JsonArray ?? []` (`TerrainViewBinding.cs:91`, lista ausente o que no es lista) queda sin test. Escenario: un refactor que vuelva a `tree[Name]!.AsArray()` pasaría la batería y volvería el «migration failed» opaco con `"terrain_view": {}` o sin la clave. **Arreglo**: renombrar el test a lo que prueba (`…WithAnEntryThatIsNotAnObject…`) y añadir el caso `"terrain_view": {}` (o sin la clave) con la misma aserción.

## Descartado
- La migración pisa sin mirar las siete claves nuevas: un archivo de versión 1 que ya las trajera era inválido en la versión 1 (`additionalProperties: false`) y lo normal es que una migración escriba los valores de la versión nueva. Sin consecuencia.

## Repaso (2026-12-22, commits `5dfa6cb2` y `ab8fc764`)
- **Hallazgo 1 cerrado**: comentario del test y CA-H023b0-2 corregidos (la migración cubre archivos completos; los cambios de mods no se migran), `[PREGUNTA]` de ADR-0007 anotada en la ficha, y test nuevo `LoadWithMods_PatchWithTheRemovedColourInWorks_LeavesTheModOutNamingIt` que fija el rechazo con la clave en el error.
- **Hallazgo 2 cerrado**: test renombrado a `…WithAnEntryThatIsNotAnObject…` y caso nuevo `Load_VersionOneWhoseListIsNotAList_…` (`"terrain_view": {}`); la ficha dice que se comprobó el fallo con la regresión `AsArray()`.
- Solo cambian tests y ficha; sin cambio de `src/` ni `data/`. La batería no se ejecuta (solo lectura); la ficha anota 52/52 y rápidas en verde.

Veredicto: APROBADA
Hallazgos abiertos: 0
