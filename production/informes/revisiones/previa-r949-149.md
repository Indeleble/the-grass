# Revisión previa de `sesion/r949-149` (herramientas 149: de lejos, la línea «en cola» se sigue leyendo)

Fecha: 2026-12-27 · Sesión: r953-previa-r949 (solo lectura) · Alcance: `git diff main...sesion/r949-149`, `119fca1eb`..`7e66281a2`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Repaso de los arreglos (r957-repaso-r949, 2026-12-27)
Alcance: `9eca61c0a`..`14021749c`; lo demás desde `7e66281a2` viene de `main`. Leído y con las capturas abiertas; sin compilar ni pasar tests (lo pide el encargo): rojo y verde son los de la ficha.
- **H1, cerrado.** La distancia es la del primer corte real (`TerrainPicker` sin ángulo mínimo). El test va antes (`9eca61c0a`) y cubre los dos casos del hallazgo: ladera de 14° con cámara a 10°, y 15° con 20°. No reserva memoria; con la cola vacía no se calcula. CA-H149-2 ajustado.
- **H2, cerrado por cuenta.** La altura crece con la escala (3,2 m a escala 32; el caso del hallazgo pedía 0,85 m) y a escala 1 no cambia. Sin captura sobre un borde de escarpe; la ficha lo dice.
- **H3, cerrado y visto.** En las 02 y 04 nuevas los dos «En cola» salen enteros y ningún guion los pisa. La frase de la ficha está corregida.
- `comprobar-historia.ps1`: sin problemas. `comprobar-deuda.ps1`: ninguna EXACTA. `git merge-tree` con `main`: sin conflictos. Sin hallazgos nuevos.

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama`: sin problemas. `comprobar-premisas.ps1 -Ruta src/Presentation/Tools`: sin hallazgos. `comprobar-deuda.ps1 -Rama`: ninguna EXACTA; 17 CARPETA de `src/Content`, que solo gana un campo.
- `git merge-tree` con `main`: sin conflictos.
- No se ha compilado ni pasado ningún test (lo pide el encargo): rojo y verde son los que anota la ficha. H1 y H2 salen de leer el código y hacer la cuenta, no de verlos en el juego.

## Hallazgos

### H1 · medio · mirando ladera arriba con la cámara baja, la escala salta al máximo · CERRADO (`86d8792f8`)
- **Dónde.** `src/Game/Tools/QueuedPlanMarks.cs:126-128` (`ScreenScale`) y `src/Presentation/Tools/ScreenPattern.cs:40-41`.
- **Qué pasa.** La distancia se busca en dos pasos: con la altura bajo la cámara y con la del punto al que lleva ese primer paso. En una ladera que sube hacia donde se mira, el primer paso se pasa de largo. Si allí el suelo ya está por encima de la cámara, el segundo da negativo y se devuelve `Far` (20 000 m), aunque el suelo del centro esté a 20 m.
- **Escenario.** Pivote a 20 m, inclinación 10° (el mínimo es 5°) y ladera uniforme de 14° (el mapa admite hasta 20°). La cámara queda 3,5 m sobre el pivote; el primer paso cae 28 m más allá, con el suelo 7 m por encima. A 1080 px de alto la escala pasa de 1 a 256: línea de 128 m de ancho y guiones de 256 m. Ocurre siempre que la ladera es más empinada que la inclinación y sigue lo bastante.
- **Con menos pendiente** no salta, pero se queda corta: 15° de ladera y 20° de inclinación dan el 46 % de la distancia real, un escalón o más de menos. Incumple CA-H149-1 y CA-H149-5 en relieve; las capturas son en llano.
- **Arreglo.** Usar el primer corte real de la vista con el suelo. Opciones: la profundidad del pivote, que es el centro de la vista y que `CameraNode` ya conoce; o recorrer el rayo como `TerrainPicker`, que ya lo hace sin reservar memoria. Test antes: ladera de 14° con la cámara a 10° y 20 m da unos 20 m, no la máxima. Ajustar CA-H149-2.

### H2 · medio · ensanchada, la línea se hunde en el terreno convexo · CERRADO (`86d8792f8`)
- **Dónde.** `QueuedPlanMarks.cs:155` (`aside`) y `:173` (`AddVertex`, con `LiftOverGroundM` fijo de 0,1 m).
- **Qué pasa.** A lo ancho solo hay vértices en los dos bordes. Con 0,5 m de ancho daba igual; con la escala 32 de la captura 02 son 16 m, y el suelo del centro puede quedar por encima de la cinta. Hay prueba de profundidad, así que lo tapa.
- **Escenario.** Trazo a lo largo del borde alto de un escarpe (de 2° a 14°), a 1100 m: el centro sobresale unos 0,85 m de la cinta, que flota 0,1 m. El centro del guion desaparece y quedan dos hilos en los bordes, justo lo que la historia quiere evitar.
- **Arreglo.** Multiplicar la altura sobre el suelo por la escala (0,1 m × 32 = 3,2 m; a escala 1 no cambia nada). Es una línea. Conviene una captura lejana sobre un borde de escarpe.

### H3 · medio · de lejos, el texto «En cola» sale cortado por la mitad y la línea lo pisa · CERRADO (`86d8792f8`)
- **Dónde.** `QueuedPlanMarks.cs:185` y `:190-203` (`ShowLabel`, `NewLabel`). Capturas 02 y 04.
- **Qué pasa.** En las dos capturas falta la mitad inferior de los dos textos. El texto mantiene su tamaño en pantalla, va centrado en su punto y flota 3 m fijos, unos 2 px a esa distancia: el suelo tapa lo que queda por debajo. Eso es anterior a la rama. Lo nuevo es que el primer guion, ahora ancho, se pinta encima de las letras.
- **Por qué cuenta.** El texto es lo que distingue «en cola» sin depender del color, y el archivo es el que toca la rama. La ficha lo describe al revés («el texto tapa su principio») y no avisa del corte.
- **Arreglo.** Apoyar el texto en su punto por abajo (`VerticalAlignment = Bottom`) y, si hace falta, darle más prioridad de dibujo que a la línea. Repetir 02 y 04 y corregir la frase de la ficha.

## Comprobado y sin hallazgo
- **CA-H149-1 y 3.** Potencias de 2 con el límite exacto incluido; ventana sin alto da 1. Dato, esquema (4–64, obligatorio) y carga coinciden, con tests de extremos y de ausencia.
- **CA-H149-6.** Con la cola vacía `_Process` sale; quieta, solo compara un número y no reserva memoria. `_plans` guarda listas que los dos feeds crean nuevas en cada llamada: nadie las cambia después. No depende de la herramienta abierta.
- **Eje.** Solo cambian el ancho y el ritmo de los guiones; los puntos del eje son los mismos.
- **Orden y alcance.** `test` antes que `feat`, 5 archivos de producción, nada de simulación; dato `drawing*`, fuera del hash.

## Capturas para el usuario
- **Enseñar 01 y 02**, en ese orden: distancia inicial y vista alejada (la 02, repetida tras H3, ya vale). La 01 es anterior al arreglo: ahora el texto queda algo más arriba, sin tocar el primer guion.
- La 03 (de cerca) cumple CA-H149-5 en llano; la 04 repite la 02 sin herramienta. No hace falta enviarlas.
- Para comparar: `05-vista-lejana-linea-fina.png` de la 117, donde la línea casi no se ve.

## Para la principal
- La 149b reutiliza esta escala en tramas, contornos y silueta: sus contornos ensanchados tendrían el mismo problema que H2. Ya está en sus criterios (`8d305b426`).
- `RoadEditMarksDrawing.cs:306-325` (fuera de esta rama) coloca igual los textos que el suelo tapa (`GroundHidesText`): por lectura, tendrán el mismo corte de H3. La 149b ya lo recoge en sus criterios.
