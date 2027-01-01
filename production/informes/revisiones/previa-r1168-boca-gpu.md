# Revisión previa: r1168-boca-gpu (obras 038, la boca de la acequia en la GPU)

Sesión r1170-revisar-boca-gpu, independiente y de solo lectura, 2026-12-30. Diff `main...sesion/r1168-boca-gpu`, commit `dfe1425ac` (último con código, `235f0ace8`).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso r1172 (2026-12-30), hasta `0937162bb`: los dos hallazgos están cerrados (ver «Repaso» al final). La primera pasada, r1170, dio CON DEFECTOS, con 2 hallazgos y 2 deudas; lo que sigue es su texto.

Serios 0 · medios 1 · menores 1. **El formato nuevo, la caída y el remanso están bien**: el sombreador hace lo mismo que la gemela y todos los casos del arnés pasan. Los dos hallazgos tienen la misma causa: la rejilla admite canales que el registro de la GPU no puede guardar. Se arreglan juntos, en esta rama.

## Hallazgos

### 1. Menor: un hondo de zanja de más de 4.194.303 unidades se trunca sin aviso
`src/Simulation/Water/GpuChannelRecords.cs:299` (`Pack`) y `:410` (`(uint)depth << DepthShift`).

- **Escenario:** en terreno llano, una fila con solera de 4.194.304 unidades (419,4 m). `ThrowIfUnsupported` la acepta y el hondo pierde el bit alto: la GPU recibe hondo 0 y la gemela 419 m. Los dos solvers divergen sin error. `[calculado sobre el código; no ejecutado en la GPU]`
- **Lo amplía la rama:** antes, una solera de más de 65.535 se rechazaba. Ahora pasan todas las de 4.194.304 a 8.388.607. Con un desnivel de unos 419 m entre celdas vecinas ya ocurría.
- **Por qué es menor:** ninguna orden llega ahí, porque el esquema limita el hondo a 3 m. Haría falta un guardado editado o un relieve imposible.
- **Decisión propia de la ficha («se deja»): no la acepto.** El método dice «Refuses what the record cannot say», y el arreglo es pequeño.

### 2. Medio: una acequia con una cara de más de 5,11 m se construye y después para el agua en la GPU
`src/Simulation/World/Terrain/TerrainEditor.cs`, `IsWellFormed`, frente a `GpuChannelRecords.cs:108`. Es anterior a la rama (011); sale de buscar casos parecidos al 1.

- **Escenario ejecutado** (prueba temporal en mi worktree, sobre `main`, ya retirada): orden `BuildDitch` con los puntos (200, 200), (1800, 200), (200, 1000), (1800, 1000) y (3000, 1800) mm. El trazado zigzaguea en una celda y cruza una sola cara, a la que tocan 6.431 mm.
  - La orden **se aplica**.
  - `ThrowIfUnsupported` lanza `('643') must be less than or equal to '511'`.
- **Consecuencia:** `GpuWaterSolver.BeginStep` lanza con la acequia ya en la rejilla. Con la gemela la misma partida sigue, así que el resultado depende del equipo.
- **Por qué no lo para nada:** `ChannelFault.FaceTooLong` solo salta por encima de 65.535 mm, y el radio mínimo solo mira los arcos.
- **Por qué es medio:** el juego aún no tiene herramienta de acequias. Hoy solo llega por una orden de un mod o una grabación; con la herramienta llegará a cualquier jugador.

**Casos parecidos** (la rejilla los admite y la GPU los rechaza; comprobado con `CanApply`):
- ancho de 300 cm: la GPU admite 200;
- solera de 8.388.608: fuera de los 24 bits.

Los dos exigen un guardado editado u otro emisor de `ChannelPlacement`: el tipo limita el ancho a 1 m. El conducto y la compuerta a media apertura también se rechazan en la GPU, pero son de OH5 y OH7 y ninguna orden los crea.

## Arreglo recomendado para los dos
`TerrainEditor.cs` está libre desde que se integró la 044, y **sí se arregla en esta rama**. La rama sale de antes de la 044: primero hay que traer `main` (`git merge main`, lo pide la principal).

1. **`TerrainEditor`** rechaza con `InvalidChannel` lo que el registro no puede guardar:
   - ancho de más de 200 cm;
   - largo de más de 5.114 mm, que ya redondea a 512 cm;
   - solera fuera de 24 bits con signo;
   - hondo de más de 4.194.303 unidades. El hondo es la cota efectiva de la celda más alta de la cara menos la solera absoluta (cota de la más baja menos `BedUnits`).

   Al cargar se usa la misma regla, así que también cubre los guardados.
2. **`GpuChannelRecords`** expone los límites, para no escribirlos dos veces, y `Pack` lanza si el hondo no cabe. Es la red para una subida de cota posterior (`ObstacleRise`), que el editor permite junto a una acequia. Un fallo con mensaje es mejor que un hondo truncado.
3. **`BuildDitchHandler`** responde `FaceTooLong` a la cara de más de 5.114 mm, junto al `FaceTooShort` que ya tiene. Sin esto el motivo sería el genérico `RefusedByTheGround`.

Son 4 archivos de producción con el sombreador: caben en el límite de 5. El criterio de la ficha «8.388.607 se acepta» sigue valiendo para la palabra de cara; quien rechaza el hondo es el editor.

**Tests antes:**
- `CanApply` en cada límite y uno más allá, con hondo por solera y por desnivel;
- la orden de zigzag de arriba, rechazada con `ditch_face_too_long`;
- `Pack` con 4.194.303 (ida y vuelta exacta) y 4.194.304 (lanza).

**Decisión para el usuario al cerrar:** rechazar la cara larga, y no recortar su largo a 511 cm. Recomiendo rechazar: recortarlo cambiaría la pendiente sin decirlo.

## Para la principal
- Añadir a los reclamos de r1168 `TerrainEditor.cs`, `BuildDitchHandler.cs` y sus tests.
- `src/Simulation` cambia: tras el arreglo toca otra vez el hash con río del día 1. No debería moverse (`53c88b320adbd892` a las 12:00).
- La ficha debe cambiar su decisión propia sobre el hondo y su lista de archivos.

## Comprobado
- **Filtro sin modelo:** `comprobar-antes-de-revisar.ps1` completo en r1168, 0 avisos. Las cuatro deudas que lista coinciden solo por carpeta (TD-434, 452, 485 y 490) y no tocan el formato de la cara.
- **Tests rápidos** de `Water`, `HydraulicWorks` y `World.Terrain` (Debug): 1.228 pasan, 0 fallos.
- **Arnés** (RTX 4070 Laptop): 37 casos, todos PASS: los cuatro de boca, los demás de canal y `channels-rejected`. No he pasado `channel-memory` ni los de coste. En las bocas, un paso desde el mismo estado da 0 unidades de diferencia.
- **No repetido:** batería entera, lentas y SimCli con río; valen los de la ficha, sobre `235f0ace8`. Tampoco la comparación de salidas antes y después.
- **Palabra de cara:** C# y GLSL usan el mismo corte (8 y 24 bits) y desplazan con signo. Ningún otro sombreador lee esa palabra: `water_summary.glsl` solo usa la de zanja y los largos.
- **`surface_seen_from`** es `ChannelFlux.SurfaceSeenFrom`: misma condición y mismo uso en fondo, pendiente y película. Con solera negativa las paredes no rozan, en los dos.
- **Fila presente:** la palabra nunca es 0 con canal, porque el editor exige ancho mayor que 0.
- **Orden:** los dos commits de test van antes que la implementación, y el fallo inicial es de ejecución.
- **Soak:** no hace falta; ninguna partida tiene bocas y el hash no cambia.
- **Fichas 011 y 012:** describen el formato antiguo; son historia y la nota de ADR-0020 D3 ya da el nuevo.

## Repaso (r1172, 2026-12-30)
Solo `3ac76dfba` (tests), `55591405b` (arreglo) y `0937162bb` (ficha), leídos contra los dos hallazgos.

- **Hallazgo 1, cerrado.** `TerrainEditor.FitsTheGpuRecord` rechaza la zanja de más de 4.194.303 unidades, contada desde la celda más alta con lo que lleve encima. `ChannelRecordFormat.Pack` lanza si el hondo no cabe, también cuando el terreno sube después. El hondo nunca es negativo, porque `DitchCells` no pone el fondo por encima de la celda: las bocas no lanzan.
- **Hallazgo 2, cerrado.** `BuildDitchHandler` rechaza con `ditch_face_too_long` la cara de más de 5.114 mm, y el zigzag del hallazgo es ahora un test. La rejilla rechaza lo mismo, y también más de 200 cm de ancho y la solera fuera de rango.
- **Guardados:** la carga pone primero las subidas de cota y después pasa los canales por el mismo `CanApply`.
- **Límites:** salen de `GpuChannelRecords`, sin repetirse. Los tests cubren cada borde y uno más allá.
- **Orden:** el test va antes que el arreglo; la ficha anota el fallo inicial con aserción, la decisión y los 4 archivos.
- **Ejecutado en r1168:** las cuatro clases de test tocadas (Debug), 170 pasan y 0 fallan. **No repetido:** rápidas enteras, lentas, arnés y SimCli con río; valen los de la ficha.
- **Sin hallazgos nuevos.** Sigue para el usuario, al cerrar, la decisión de rechazar la cara larga en vez de recortarla.
