# Revisión previa: r1178-estado (obras hidráulicas 039, la acequia guarda ancho, hondo y bocas)

Sesión r1180-revisar-estado, independiente y de solo lectura, 2026-12-30. Diff `main...sesion/r1178-estado`, commits `c01e72dd4`..`34500cdd1`.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (2026-12-30): la frase del hallazgo 1 la añade la principal a la ficha al integrar (solo documento; el bloqueo de sesiones no deja escribirla en la rama). Lo que sigue es la primera revisión.

Serios 0 · medios 0 · menores 1. **El código está bien y no hay que tocarlo**; el hallazgo es de la ficha y cabe en la vía corta.

## Hallazgo

### 1. Menor: la ficha da por leída la versión 1 vacía, y en una partida real se rechaza
Ficha de la 039, tercer criterio («La versión 1 se lee **solo si está vacía**»).

- **Qué pasa:** `StateSectionSet.Restore` (`StateSectionSet.cs:66`) llama a `FormatVersionCheck.ThrowIfStateVersionsDiffer` antes de importar nada, y esa comprobación exige la versión exacta de cada sección (`FormatVersionCheck.cs:42`).
- **Escenario:** una partida guardada antes de esta rama, sin acequias. Al cargarla sale `Damaged`, con «The section 'ditches' has state version 1; this game reads 2», y no entra.
- **Los dos tests** (`Load_AnEmptySectionOfVersion1_IsRead` y `Load_ADitchOfVersion1_IsRefusedAsUnreadable`) llaman a `ImportState` directamente. Prueban el sistema, no la carga de una partida; el mensaje propio de la versión 1 tampoco llega a salir en el juego.
- **No es un fallo del código:** ADR-0012 D10 no promete compatibilidad antes del vertical slice, y la lectura en `ImportState` queda lista para cuando se quite esa puerta.
- **Arreglo:** una frase en la ficha, junto al criterio o en «Decisiones propias»: la lectura de la versión 1 vale a nivel de sistema; hoy la carga rechaza antes cualquier guardado con otra versión de sección. No hay que cambiar `FormatVersionCheck` en esta rama.

**Casos parecidos buscados:** la misma puerta deja sin efecto en el juego la lectura de versiones antiguas de `roads.network` (`RoadNetwork.Saving.cs:128`) y `world.terrain` (`TerrainGridSaving.cs`). En la ficha de la 044 ya se corrigió esto mismo.

## Guardado versión 2 y lectura de la 1
- **Escritura y lectura** en el mismo orden y con los mismos tipos: ancho, hondo, arranque y final, tras el estado. `ReadBoolean` rechaza un byte que no sea 0 ni 1.
- **Hash:** los cuatro valores entran; la sección vacía escribe los mismos bytes que en la versión 1, así que sin acequias el hash no cambia.
- **Versión 1:** con acequias se rechaza antes de leer sus filas; vacía, se lee. La 3 o posterior y la 0 las rechaza `ThrowIfUnreadable`.
- **Carga atómica:** el rechazo y las comprobaciones de cada fila van antes de `TableImport.Restore`.
- **Ancho o hondo ≤ 0:** se rechazan nombrando la acequia, al cargar y en `Ditches.Add`. Fuera de los rangos de los datos se aceptan, como pide el criterio.
- **Ancho contra la rejilla:** ahora se compara con el que guarda la acequia. Es más estricto que antes, que solo pedía que todas sus caras fueran iguales a la primera.
- **El hondo no se compara con las soleras,** y es correcto: con pendiente o terreno desigual no coinciden.

## Comprobado
- **Manejador:** la obra y el perfil salen del mismo tipo (`BuildDitchHandler.cs:41` y `:181`), así que coinciden. El tipo ya está validado cuando se registra la acequia.
- **Otros usos:** `Ditches.Add` tiene un solo llamador en producción. `DitchPublisher` sigue tomando el ancho de los canales, que la carga obliga a ser el de la acequia.
- **Filtro sin modelo:** `comprobar-antes-de-revisar.ps1 -SinCompilar` en r1178, 0 avisos: premisas, deuda, ficha y documentos. Los `using` sin uso no se han compilado, porque el script escribe en `.editorconfig`; el diff de `src/` no añade ni quita ninguno.
- **Tests** en r1178, Debug, rápidos: `Ditch`, 308 pasan; `Guardado`, `HydraulicWorks` y `GameSessionTests`, 408 pasan (se solapan). 0 fallos.
- **Orden de commits:** el test va antes que la implementación, y el fallo inicial es de aserción.
- **Alcance:** 4 archivos de producción, los de la ficha.
- **No repetido:** la solución entera, las lentas de `Session` y `SimCli` y el hash con río. Valen los de la ficha: después de ellos, según la ficha, solo cambiaron tests y una línea en blanco.

## Para la principal
- **Aviso al integrar:** los guardados de desarrollo anteriores dejan de cargar, también sin acequias.
- **Manifiesto de control,** línea 490 («Estado de una acequia»): faltan el ancho, el hondo y las bocas que añadió la nota de ADR-0020 del 2026-12-29 (D2).
- **Épica:** la fila 039 sigue en `Lista`; al integrar quedan por revisar las esperas de la 040 y la 043.
- **Para la 043,** que ya toca `DitchPublisher.cs`: puede tomar el ancho y el hondo de `Ditch.Profile` y quitar el comentario sobre el ancho del tipo.
