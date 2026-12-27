# Revisión previa de `sesion/r960-149b` (herramientas 149b: de lejos, las tramas, los contornos y la silueta no encogen)

Fecha: 2026-12-27 · Sesión: r964-previa-r960 (solo lectura) · Alcance: `git diff main...sesion/r960-149b`, `c58c6d065`..`e25983b65`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 0

Uno medio y tres menores, todos con arreglo corto en la propia rama.

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama`: sin problemas. `comprobar-deuda.ps1 -Rama`: sin deuda en lo que toca. `git merge-tree` con `main` (`0c7a941d8`): sin conflictos.
- No se ha compilado ni pasado ningún test (lo pide el encargo): rojo y verde son los que anota la ficha. Los hallazgos salen de leer el código, hacer cuentas y ampliar las capturas.

## Hallazgos

### H1 · medio · de lejos, la silueta se dibuja al lado del camino y casi no se ve
- **Dónde.** `src/Game/Tools/PlanDrawing.cs:187` (`SilhouetteLiftM * _scale`). Capturas 02 y 03.
- **Qué pasa.** A escala 32 la silueta flota a 3,84 m. A 1100 m un píxel son 1,6 m: son hasta 2,4 px de desvío, más que el ancho del camino. En la 03 ampliada, los guiones marrones quedan junto a la línea azul, sobre tierra marrón. En la 02 ya van pegados a un borde.
- **Por qué cuenta.** Debilita CA-H149b-4, y la especificación solo deja ensanchar el trazo, no mover el eje.
- **El motivo del comentario no se da.** Los guiones se alargan, pero `PlanSilhouette.AddPieces` los corta en trozos de `stepM` como mucho, cada uno apoyado en el suelo por sus extremos. Sin anchura no hay cinta que se hunda: eso era de la línea «en cola» (H2 de `previa-r949-149.md`).
- **Arreglo.** Altura fija de `SilhouetteLiftM`, sin `_scale`, y quitar el comentario. Ajustar el criterio añadido por la previa r949, que pedía subirla: vale para los contornos, no para la silueta. Repetir 02 y 03.

### H2 · menor · el contorno del tramo seleccionado sale por un solo lado
- **Dónde.** `src/Game/Tools/RoadEditMarksDrawing.cs:283` (relleno a 0,1 m fijos) y `:298` (contorno a 0,1 m × escala). Capturas 05 y 06.
- **Qué pasa.** El contorno sube y el relleno no. Con la cámara inclinada se separan: a 150 m hay unos 3 px oscuros arriba y uno o ninguno abajo; a 1100 m, una banda oscura con el relleno asomando por un borde.
- **Arreglo.** En las capas con contorno, dar al relleno la misma altura; su malla ya se rehace al cambiar de escalón. La capa «en cola» no tiene contorno y no se rehace: sigue con la altura fija. Repetir 05 y 06.

### H3 · menor · la escala se calcula en cada fotograma aunque no haya nada dibujado
- **Dónde.** `PlanDrawing.cs:86` y `RoadEditMarksDrawing.cs:96` (`FollowScale` sin guarda). `QueuedPlanMarks` sí sale con la cola vacía.
- **Qué pasa.** Hay tres `PlanDrawing` (caminos, terreno y fantasma de la zanja) y las marcas de Editar. Son cuatro recorridos iguales del rayo por fotograma, celda a celda, también sin herramienta abierta. Mirando al horizonte cada uno puede cruzar el mapa entero. No reserva memoria; el coste no está medido.
- **Arreglo.** Salir si no hay ni malla ni marcas (en Editar, si todas las capas están vacías). Al pasar de vacío a dibujado hay que poner la escala antes de construir, para que no salga un fotograma con la anterior.

### H4 · menor · faltan evidencias que hoy sí se pueden tomar
- **Texto «En cola» de Editar.** La captura 08 enseña «pendiente», que no tiene prueba de profundidad (`NoDepthTest`): el suelo nunca lo cortaba. El criterio añadido habla del que sí tapa el suelo (`GroundHidesText`): confirmar un borrado y capturarlo a 1100 m, en pausa.
- **Rayado cruzado.** Falta del todo. No hace falta el relleno de Terreno: basta un camino con una parte no construible, a 20 y 150 m, junto a una ajustada.
- **Terreno convexo.** El otro criterio añadido no tiene captura: un tramo marcado sobre un borde de escarpe, a 1100 m.
- **Arreglo.** Tomar las tres y citar en «Evidencias» los dos criterios añadidos.

## Comprobado y sin hallazgo
- **CA-H149b-1.** Los tests cubren otra escala, la misma y sin partes ajustadas. `test` va antes que `feat`, con fallo de aserción, y el `refactor` va aparte.
- **CA-H149b-5.** A 20 m la escala es 1: anchos, alturas y tramas iguales. Solo cambia el apoyo de los textos de Editar, que pedía el criterio.
- **CA-H149b-6.** Con el escalón quieto no se rehace ninguna malla ni se reserva memoria. Plano, fantasma, Editar y cola usan `ViewScreenScale`; en `QueuedPlanMarks` el cálculo es el mismo que había.
- **Tramas.** `Uv1Scale` llega a todos los materiales del plano y de Editar. La opacidad del plano pendiente no se toca.
- **Alcance.** 6 archivos de producción, dentro del límite de `CLAUDE.md`; sin simulación ni `data/`.
- **Tamaño.** `PlanDrawing` pasa de 296 a 325 líneas y `RoadEditMarksDrawing` de 332 a 380. No he encontrado un límite escrito y las responsabilidades no se mezclan: no lo cuento como deuda.

## Apuntado, sin solución en esta rama
- **CA-H149b-2 con un área de 40 m.** Ninguna herramienta dibuja aún un relleno. Destino: la 089b, que hoy **no** lo recoge en sus criterios; la principal tiene que añadirlo al integrar.

## Capturas para el usuario
- **Enseñar 05 y 06**, en ese orden (Editar a 150 y 1100 m), **ya repetidas tras H2**. Qué mirar: si se distinguen el tramo marcado para borrar (rojo) y el seleccionado (morado).
- La 03 no conviene enviarla antes de H1: en el móvil la silueta no se aprecia. La 01, 04 y 07 (de cerca) solo confirman que nada cambia; la 08 no prueba su criterio.
