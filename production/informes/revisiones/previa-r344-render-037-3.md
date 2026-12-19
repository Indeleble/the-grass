# Revisión previa: sesion/r344-render-037-3 (historia 037-3)

> **Revisor**: sesión r345-previa-r344 (Opus, solo lectura) · **Fecha**: 2026-12-19
> **Diff**: `main...sesion/r344-render-037-3`, 5 commits (`fe248053`..`acf9a8ea`) · **Origen**: `2026-12-19-render-subida-revision-independiente.md` (r341, hallazgos 1 y 2)

## Filtro sin modelo
- `tools/comprobar-premisas.ps1` sobre la rama: sin hallazgos. Lo he confirmado leyendo: el diff no usa Godot en `src/Presentation`, ni `DateTime`, ni `Random`, ni `GetHashCode`.
- Última batería registrada: `production/informes/baterias/2026-12-19-bateria.md` (c0f6c8e2, PASS). No incluye esta rama, así que su verde es el de la ficha (rápidas: Presentation 1862 y Simulation 8672). No he compilado (hay otra sesión compilando).
- Orden de los commits correcto: `test` → `feat` cola → `refactor` del adaptador (aparte) → `feat` comprobación → ficha.

## Verificado sin hallazgo
- **Equivalencia de `StaleRegionQueue` con `PickOldestStale`**:
  - La antigüedad se fija en la primera escritura y no se renueva (antes `TryAdd`, ahora `Contains` y return).
  - Los números de orden son únicos, así que el desempate por índice no llega a usarse nunca. Aun así coincide: el recorrido por índice con `<` estricto deja ganar al índice menor.
  - Capacidad: el lote no pasa de `min(regionsMax, Count, batch.Length)`. Con `regionsMax ≤ 0` devuelve 0, igual que antes.
  - `MarkRefreshed` equivale al antiguo `Remove`.
  - Una escritura posterior al refresco vuelve a la cola detrás de las demás. Lo cubre el test `MarkWritten_AfterTheRefresh…`.
  - Sin Godot y sin reservas tras el constructor. El test de 0 B lo comprueba.
- **Refresco tras la última escritura** (`Terrain3DView.cs:136-166` de la rama):
  - Todo es de un solo hilo: entre `PickOldest` y `MarkRefreshed` no hay ninguna escritura.
  - Con la nueva comprobación de `_pending`, ninguna escritura sin subir llega al `update_maps` de mipmaps.
  - El tope por fotograma no cambia: es `regionsMax`, y `_refreshBatch` tiene el tamaño de todas las regiones.
- **Los llamadores legítimos no disparan la excepción**:
  - La bomba (`TerrainUploadPump.cs:78-99`): el fotograma de mipmaps vuelve antes de escribir, y todo fotograma con trozos termina en `CommitUploads`.
  - La sonda (`ValleyFrameProbe.cs:272-298`): mide los mipmaps justo después de un `UploadFrame` con `uploaded > 0`, que ya hizo el commit.
  - `Build` termina en `Commit(UpdateAllMaps)`.
- **¿Excepción, `Debug.Assert` o `#if TOOLS`?** Me quedo con la excepción:
  - Godot captura la excepción de C# en `_Process` y la registra, y el juego sigue. En el estado inválido (solo alcanzable si un llamador futuro rompe el contrato), la bomba vuelve a lanzar en cada fotograma de mipmaps: se paran la subida y los mipmaps, y el registro se llena de errores. Antes, en cambio, se perdía en silencio la altura de una región.
  - Es peor en ese fotograma, pero ruidoso y localizable al primer uso, que es lo que pide CA-H037-3-4.
  - `Debug.Assert` en .NET termina el proceso (`FailFast`), así que es peor que la excepción.
  - `#if TOOLS` funcionaría en `Game`, pero en las exportaciones volvería la pérdida silenciosa.
  - La alternativa «subir lo pendiente y seguir» (r341 la daba como opción) taparía el error del llamador. No la pido.
- **`SuppressMessage` CA1711**: está justificado. El nombre lo fija la ficha y ya hay precedente en el repo (`CommandQueue`, `ColonistFrame`). Renombrar no aporta nada.
- **Ficha**:
  - Recuento de 3 archivos de producción correcto.
  - **Fallo inicial** con aserción y **Verde final** presentes, más `## Revisión de código`.
  - La `[PREGUNTA]` de la carpeta (`View`, sin carpeta nueva) está bien aplicada: queda para que la confirme la principal y no es un defecto.

## Hallazgos

### 1. Menor. Limpiar la cola se ha movido de `CreateTerrain` a `CreateRegions` (cambio de comportamiento del refactor)
- **Dónde**: `src/Game/Terrain/Terrain3DView.cs:208-211` (rama). El `_staleSince.Clear()` de `CreateTerrain` se ha quitado, y ahora la cola nueva se crea en `CreateRegions` (`:258`).
- **Escenario**:
  1. Un segundo `Build` (reconstrucción) falla dentro de `CreateTerrain` después de `_regions.Clear()`, por ejemplo cuando `GD.Load<Shader>` devuelve null en `:172`.
  2. Antes, `HasStaleColourMipmaps` pasaba a `false`. Ahora sigue en `true`, con los índices de la malla vieja.
  3. La bomba llama a `RefreshColourMipmaps` y obtiene `KeyNotFoundException` en `_regions[LocationOf(..)]`, en cada fotograma de mipmaps.
- **Arreglo**: añadir `_stale.Clear();` junto a los demás reseteos de `CreateTerrain` (como antes) y dejar en `CreateRegions` solo el redimensionado. No necesita test: es Godot y devuelve el código a como estaba.

### 2. Menor. El test de 4096 trozos no comprueba que los mipmaps se intercalen
- **Dónde**: `tests/Presentation.Tests/View/StaleRegionQueueTests.cs:149-171`.
- **Escenario**:
  - Con una cola que nunca deja nada pendiente (por ejemplo, un `MarkWritten` vacío por error) salen 128 fotogramas, ≤ 147, y el test pasa. La propia ficha lo admite.
  - La cota solo tiene sentido si hay fotogramas de mipmaps dentro del vaciado. Con el código real salen unos 18, para 128 + 18 = 146: la cota queda muy justa y vale la pena vigilarla.
- **Arreglo**: añadir una aserción de que hubo refrescos durante el vaciado, por ejemplo `Assert.InRange(target.Refreshes, 16, 19)`, o al menos `> 0`. Así el test falla con la firma vacía.

### 3. Menor. CA-H037-3-4 se puede cubrir sin Godot por el lado del llamador
- **Dónde**: `StaleRegionQueueTests.cs:200-262` (el doble `RegionModel`) y la ficha (Evidencias, «sin test automático»).
- **Escenario**: si un cambio en `TerrainUploadPump` llama a `RefreshColourMipmaps` entre `UploadChunk` y `CommitUploads` (el «fotograma mixto» de r341), ningún test de `Presentation` se pone rojo. Solo saltaría en el juego.
- **Arreglo**:
  - Hacer que `RegionModel` imite el invariante: activar una marca en `UploadChunk`/`UploadColours`, quitarla en `CommitUploads`, y lanzar `InvalidOperationException` en `RefreshColourMipmaps` si sigue activa.
  - Los dos tests de bomba pasan entonces a vigilar el contrato.
  - La excepción de `Terrain3DView` sigue verificada por lectura, como dice la ficha.

## Recuento
0 serios, 0 medios y 3 menores, todos con arreglo de pocas líneas en la propia rama. El 2 y el 3 son de tests: se escriben primero y se comprueba que el 2 falla sin refrescos. El 1 es una línea del adaptador.

## Repaso
> **Revisor**: sesión r349-repaso-r344 (Opus, solo lectura) · **Fecha**: 2026-12-19 · **Commits**: `a73761d5` test, `e20c0b6b` fix, `14039ff0` ficha. Sin compilar ni pasar tests, solo lectura.
- **1. Cerrado.** `CreateTerrain` vuelve a llamar a `_stale.Clear()` (`Terrain3DView.cs:213`), después de `_regions.Clear()` y antes de cualquier llamada que pueda fallar. No hay otro camino de reconstrucción: el único que crea regiones es `Build`, que hace `CreateTerrain` → `CreateRegions` (cola nueva con el tamaño de la malla) → `Commit(UpdateAllMaps)` → `_stale.Clear()`.
- **2. Cerrado.** `Assert.InRange(target.Refreshes, 1, 147)`. Con la firma vacía (`MarkWritten` sin anotar), `HasStaleColourMipmaps` nunca es cierto, no hay fotogramas de mipmaps y `Refreshes` vale 0: el test falla, como anota el Fallo inicial. La cota alta de 147 es holgada, pero las otras dos aserciones ya la acotan. `Refreshes` cuenta regiones, con tope de 1 por fotograma, así que no puede pasar del número de fotogramas de mipmaps. Esos fotogramas no pasan de `frames − 128` (hacen falta 128 de trozos para 4096 a 32), y con `frames ≤ 147` eso da ≤ 19. La aserción solo aporta su cota baja, y eso es lo que se pedía. No es un defecto.
- **3. Cerrado.** `RegionModel` activa la marca en `UploadChunk` y en `UploadColours`, la quita en `CommitUploads` y lanza en `RefreshColourMipmaps` si sigue activa. Hago la mutación por lectura: si la bomba llamase a `RefreshColourMipmaps` después del bucle de trozos y antes de `CommitUploads`, el test de las 3 regiones se pondría rojo. Ese test escribe trozos en todos los fotogramas, y su primer fotograma de mipmaps lanzaría `InvalidOperationException`. Al de 4096 le pasaría lo mismo en su primer fotograma de mipmaps durante el vaciado. Con la bomba actual, el fotograma de mipmaps vuelve antes de escribir y la marca está a `false`, así que no lanza en falso. El test directo `RegionModel_RefreshBetweenWriteAndCommit_Throws` cubre los dos sentidos.
- **Sin defectos nuevos.** `Clear_ThenWrites_WaitsInTheNewOrder` usa el `Clear()` público que ya existía. El fix va en un commit aparte del test, y la ficha recoge los tres arreglos, el Fallo inicial y el verde nuevo (Presentation 1864).

Veredicto: APROBADA
Hallazgos abiertos: 0
