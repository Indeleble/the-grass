# Previa de `sesion/r721-terreno-088d0` (r727, solo lectura)

Diff `main...sesion/r721-terreno-088d0` (`31134b78..995bd8fb`): historia 088d0 (TD-512), 2 archivos de producción, 2 de test y la ficha. Filtro: `comprobar-premisas.ps1` sobre `World/Terraforming` de la rama, sin hallazgos; `comprobar-historia.ps1 -Rama`, sin problemas. No he ejecutado `dotnet` ni SimCli: los resultados de tests y el hash son los que declara la sesión.

Veredicto: APROBADA
Hallazgos abiertos: 0

## Hallazgos
1. **Menor, corregido en `995bd8fb`** (la pregunta pasa a la 002 y la 003; el commit solo cambia esa línea de la ficha) (solo la ficha, el código no cambia) — `production/stories/herramientas-de-trazado/historia-088d0-un-muro-sin-altura-no-se-construye.md:69`: la `[PREGUNTA]` sobre el muro de coronación plana por debajo de todas sus bases se deja para la 088d, pero la 088d excluye la coronación plana y la pipeta (`historia-088d-muro-libre-para-embalsar.md:46`: siguen en la 002 y la 003).
   Escenario: la sesión de la 088d descarta la pregunta por estar fuera de su alcance y nadie la recoge. Al llegar la pipeta (003), una cota tomada por debajo de toda la línea da un encargo construible sin ningún segmento de muro. La regla 9a (D101) quita el segmento de cada celda con la base a la cota o por encima, pero no dice qué pasa si no queda ninguno.
   Corregir: cambiar el destino a la 003 (la pipeta) y, de paso, a la 002 (coronación plana).

## Comprobado y correcto
- **Regla:** `HasNoHeight` (`WorkOrderValidation.cs:243`) usa el mismo límite que `ConfirmWorkOrder.CheckWalls` (`height <= 0`). Un muro sin altura pedida (`null`) no se rechaza, así que los muros con desnivel y los de coronación plana siguen igual. Coincide con la regla 9a («es mayor que 0»).
- **Orden:** va después de «no está en el mapa» y «material desconocido», y antes de `WallPlan.Of`; con `int.MinValue` no se llega a sumar la altura a la base.
- **Lotes:** `PlannedSectionsOf` pasa por la misma comprobación. Antes, un muro de altura ≤ 0 tampoco daba secciones, así que las otras partes del lote no cambian.
- **Código 11:** los motivos son propios de cada comando; que `ExtractCell`, `StockpileCommands` y `ResourceCommands` usen otro 11 no choca. `IdOf` solo se aplica a los motivos de un encargo.
- **Texto:** la clave ya está en `en` y `es` («El muro no tiene altura») y en `TerrainRejectionTexts`.
- **Tests:** `test(...)` va antes que `fix(...)`, y su commit solo añade la firma, coherente con el fallo por aserción anotado. Cubren 0, −1, `int.MinValue`, el límite de 1 unidad y dos muros. El caso «no es motivo» pasa de 11 a 12 porque el 11 ya lo es; los códigos 1-10 no cambian.
- **Hash:** sin estado, formato ni versión de comando nuevos. `85950f9b58720786` es el de `caudal-r710-2026-12-23.md`.

## Para la principal (no son hallazgos de la rama)
- **TD-512:** se puede cerrar al integrar.
- **TD-504:** por lectura, cubierta por `IsAnyWalled` (muros terminados) y por el solape de encargos (sin terminar). De acuerdo con cerrarla.
- **TD-462:** EXACTA y abierta; no cabe aquí porque cambia el comando. Necesita historia propia.
- **Glosario** (`glosario-de-identificadores.md:522`): `wall_too_low` solo habla de bajar un muro; falta el caso de construirlo.
- **088b3:** `TerrainRejectionTextsTests` recorre los códigos 1-10 y añade `wall_too_low` a mano; al subir `LastCode` a 11 hay que quitar esa línea, o fallará la prueba de claves distintas.
