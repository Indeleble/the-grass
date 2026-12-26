# Revisión previa: r844-veg-030 (`main...sesion/r844-veg-030`, `f1b73284`)

> **Fecha**: 2026-12-26 · **Sesión**: r848 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 3.ª (1.ª sobre `5fda0bcd` y 2.ª sobre `5481f051`: CON DEFECTOS, H1 a H5)
> **Historias**: vegetación 030 y publicación 019, 020, 021 y 022

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

H4, H5 y la deuda pendiente de la 2.ª pasada están cerrados. En los commits nuevos no he encontrado defectos.

## Filtro sin modelo
- `comprobar-premisas.ps1` (`Publication`, `Vegetation`, `Session`): sin hallazgos. `comprobar-historia.ps1 -Rama`: 7 historias, sin problemas. `validar-docs.ps1`: 0 errores. `git diff --check`: limpio.
- Tests y build: **no los he ejecutado**. Según las fichas: 0 avisos en Debug y Release; rápidas, 9972 y 2492 sin fallos; hash del día 1 igual (`1622e6deff71784a` a las 12:00, el mismo que da la ficha de montaje 041 en `main`).

## El script compartido `/tmp/ed.py`
- El que queda (06:49) es el de r844, para la publicación 019. Sus 22 sustituciones están en `90620356`; al final de la rama siguen 21, y la otra la reescribió la 022 a propósito.
- La rama no toca `Roads`, `World` ni `Preview` de `src/Simulation`, y r847 no toca `Publication` ni `Vegetation`: ni archivos en común ni cambios cruzados. El árbol de r847 está limpio.
- Los tests que citan las cinco fichas existen.
- **Límite:** solo queda la última versión del script. Las anteriores no se pueden comprobar así; las cubre la lectura del diff.

## Hallazgos cerrados
- **H1 a H3** (tiempo del cierre, memoria retenida, versión tras cargar): cerrados en la 2.ª pasada.
- **H4** (`using System;` sin uso): quitado en `ChunkBatchTests.cs`. Repasados los `using` de todos los `.cs` de la rama, buscando en cada archivo los tipos de cada espacio de nombres: ninguno sobra.
- **H5** (comentario al revés): `ChunkDeltaSet.cs:261` dice ya que `Trim` suelta el array grande.

## Comprobado en lo nuevo
- **019, filas:** cada tipo de fila tiene dueño hasta que se vacía la columna; en la partida ningún tipo lo escriben dos publicadores. Los sucesos se siguen juntando.
- **019, publicación completa:** los dos publicadores que envían trozos (terreno y hierba) mandan todos cuando se pide completa, así que la comprobación nueva no salta en una partida sana. Los de región de herramienta no cuentan. Tras cargar empieza vacía.
- **019, errores:** el modo del escritor se restaura aunque un publicador lance.
- **019, tipos:** todo lo que hoy se comparte es de un tipo `sealed` o una capa diaria, que es la excepción prevista.
- **021:** en Debug, el objeto nuevo toma los arrays después de `Release` y antes de que el búfer quede libre. En Release se reutiliza el mismo, sin reservas.
- **022, hilos:** el cambio de búfer va dentro del cerrojo y solo si no se está escribiendo; `Open` y `Submit` marcan ese tramo en el mismo cerrojo. El orden de pasos se conserva: lo fusionado es siempre lo más nuevo.
- **022, publicación completa en espera:** seguidos los casos de búfer devuelto antes de mirar si quedó retenido, después y entre dos peticiones. No se pierde ni se repite.
- **022, consumidores:** los que vacían la cola (`ValleyTerrainFeed`, `PublicationConsumer`) toman en el mismo bucle lo que sale al devolver.
- **Huella por trozo:** xxHash64 propio con semilla 0, sin `GetHashCode`; fuera del hash y del guardado. Una colisión (1 entre 2⁶⁴ por comparación) solo atrasa el dibujo de ese trozo hasta su próximo cambio.
- **Al cargar y al vaciar por obra:** `HerbaceousPublisher` no cambia desde la 2.ª pasada, que lo dio por correcto.
- **Memoria:** 540 KB del publicador a 4 km y 0,5 MB retenidos por los búferes (cifra de la ficha); el registro de trozos enviados añade un byte por trozo y capa.
- **Archivos de producción por historia:** 5 (030), 5 (019), 4 (020), 3 (021) y 3 (022). **TDD:** el test va antes que la implementación en las cinco.
- **Fusión con `main` (`485b6648`):** limpia en texto; no compilada. Los números de historia nuevos no chocan con los de `main`.

## Deuda
- **Pagadas:** TD-334, 335, 336, 337, 338, 339, 363, 364, 367 y 446. **TD-362**, medida por la sesión: unos 0,5 ms por capa a 4 km.
- **No solucionables ahora, con destino escrito en la rama:**
  - **TD-437:** cada sistema numera sus motivos desde el principio, así que no basta con llenar la tabla; espera a la tanda B5 y a los ids que apruebe el usuario. Destino: montaje 043 (Bloqueada).
  - **TD-445:** cambia el formato del guardado, el hash y la línea base, y necesita el OK del usuario. Destino: guardado 019 (Bloqueada).
- De las CARPETA que lista el script (TD-344, 365, 439, 440, 447, 475, 486, 517 y 525), ninguna trata de algo que la rama cambie.

## Para la principal
- **Al integrar:** cerrar en el registro las 10 pagadas y TD-362; pasar TD-437 y TD-445 de «Espera» a su historia. Las tablas de épicas ya vienen al día en la rama.
- **ADR-0010 (aprobado) se queda atrás en dos puntos;** proponer al usuario una nota:
  - «Interfaces», «Pautas» y «Riesgos» piden una `Generation` en Debug; la 021 usa un objeto nuevo por uso, con el mismo efecto.
  - D2 dice que lo fusionado espera al paso siguiente; con la 022 sale en cuanto la vista devuelve un búfer.
- **Pendiente, no es defecto:** la medida en reposo de la 020 contra 10 ms. En pasadas aisladas da de 8,1 a 8,3 ms de mediana; con carga, 11,7 y 13,0. Queda poco margen, y conviene medir el cierre entero junto (tanda C6 o CA-PUB010-2).
