# Revisión previa: sesion/r387-caminos-031 (caminos 031, TD-480)

> **Fecha**: 2026-12-19 · **Revisor**: sesión r391-previa-r387 (solo lectura, Opus); repaso r398-repaso-r387 (solo lectura, Opus) · **Diff**: `main...sesion/r387-caminos-031` (d8cd8b8d; repaso hasta 4b17d14f) · **Origen**: M2 de `2026-12-19-caminos-revision-independiente.md`

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre `EditRoadHandlers.cs`, `TerrainFollowingProfile.cs` y `SessionRoads.cs`: sin hallazgos. El repaso no cambia código de producción (solo un fixture y un test), así que no se repite.
- No he compilado ni pasado tests (ninguna de las dos pasadas); el verde lo declara la ficha.

## Primera pasada (resumen)
- (A) Cresta plana en CA-H031-3: legítimo por la regla 3 de `caminos` (`especificacion.md:92-95`): el suavizado a 8 m cuenta dentro de `ajuste_terreno_max_m` = 0,5; en el lomo triangular de 3 m el propio tramo queda ~0,6 m bajo la cresta. El defecto del informe (nodo 3 m bajo el suelo) queda cerrado.
- (B) Cableado `SessionRoads.cs:90` probado por el test de sesión. (C) Rasante fija cubierta; t=0/1 excluidos por `CanCutAt`. (D) `ImposedByTheNetwork` sin cambio de comportamiento. (E) Cruce con la 030 real. (F) Hash del día 1 sin cambio. (H) 3 archivos de producción; `test` antes que `fix`.
- Hallazgos: m1, m2, m3 (menores).

## Repaso (commits 40ff424e y 4b17d14f)

### m1: CERRADO
- `git diff main...sesion/r387-caminos-031 -- production/informes/deuda-tecnica.md` está vacío: 4b17d14f devuelve TD-480 y TD-481 a `Abierta` (`deuda-tecnica.md:486-487`), igual que en `main`.
- La ficha (`## Revisión de código`) dice «m1 TD-481 sigue abierta: dividir añade una llamada que recalcula el perfil entero; medir cuando se trate TD-481 (… el registro de deuda lo cambia la principal)».
- Nota para la principal (no es hallazgo): al integrar, cerrar **TD-480** en el registro (la ficha la cierra; la rama ya no lo toca). TD-481 queda abierta.

### m2: CERRADO
- CA-H031-3 (`historia-031-dividir-con-la-cota-del-perfil.md:10`) está reescrito: cita la regla 3 (`especificacion.md:92-95`, suavizado 8 m dentro de 0,5 m); (a) lomo triangular de 3 m → nodo a la cota del perfil, ~2,4 m (rango 2–3 m), ya no 3 m bajo el suelo, y el propio tramo ~0,6 m bajo la cresta, por lo que no se exige «sin ajuste»; (b) cresta plana de 8 m → unión sin `terrain_adjustment` ni excavación. Termina con «El defecto del informe queda cerrado».
- La ficha tiene una sola sección de cada (`##` Criterios, Archivos, Evidencias, Revisión de código, Dependencias, Definición de hecho): sin bloques duplicados. La cifra «0,67 m» de `## Revisión de código` frente a «~0,6 m» del criterio es la misma medida con y sin discretizar; no lo cuento.

### m3: CERRADO
- `SessionFixture.cs`: `CellMm = GridResolve.CellSizeMm` (2000, `GridResolve.cs:11`) en vez de `2_000`; `Terrain` pasa `x = col·CellMm + CellMm/2` y lo mismo en z, igual que `GridResolve` (`CentreOffsetMm`, `:13`, `:89`) y `EditRoadTests.cs:873-874`. El comentario dice ahora «the centre of its cell»: ya no engaña. `% ` y `*` son de igual precedencia y asocian a la izquierda: `cell % MapSide * CellMm` es correcto.
- Único usuario de `RequestOverRelief`: `SessionRoadsTests.cs:139`. `Request()` sin relieve no cambia (lift nulo).
- **Números del test** (`SessionRoadsTests.cs:138-162`): `peakX` = 33 000 = centro de la celda 16, así que la muestra de la cima vale 3 m exactos y coincide con el punto de división (antes la cima real quedaba 1 m al este). Muestras vecinas: 31 000 / 35 000 → 2,4 m; 29 000 / 37 000 → 1,8 m; los extremos (12 000 y 52 000, a > 10 m del pico) a `Ground`. El perfil suavizado en ±4 m da ~2,4–2,6 m → dentro de 2–3 m; la cota lineal daría `Ground` (0 m) y caería. Pasa por la razón correcta y ahora con el pico en el punto de división.

## Hallazgos nuevos
Ninguno. Los cambios del repaso son un fixture de test, un test y la ficha; sin código de producción ni datos.

Veredicto: APROBADA
Hallazgos abiertos: 0
