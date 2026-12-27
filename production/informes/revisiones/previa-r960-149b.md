# Revisión previa de `sesion/r960-149b` (herramientas 149b: de lejos, las tramas, los contornos y la silueta no encogen)

Fecha: 2026-12-27 · Sesión: r964-previa-r960 (solo lectura) · Alcance: `git diff main...sesion/r960-149b`, `c58c6d065`..`e25983b65`

Repaso: 2026-12-27 · Sesión: r967-repaso-r960 (solo lectura, sin compilar) · Alcance: `fd395a6d1` y `4b70a9cc5`

Veredicto: APROBADA
Repaso corto de la principal (vía corta, 2026-12-27): H5 es texto de la ficha y la sesión r960 lo corrigió. Aprobada.
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

H1 a H4, cerrados. Queda H5, menor: una frase atrasada de la ficha. No toca código: cabe en la vía corta y la principal puede cerrarlo leyendo el diff.

## Repaso de los arreglos
- **H1, cerrado.** La silueta va a `SilhouetteLiftM` fijo, sin el comentario. En la 02 ampliada los guiones van centrados en el camino; en la 03, sobre su misma línea de 1 px. El criterio de la ficha está ajustado.
- **H2, cerrado.** Relleno y contorno comparten altura en las capas con contorno; «en cola» sigue con la fija. En la 05 el tramo seleccionado (el de arriba) tiene borde oscuro por los dos lados; en la 06 el relleno queda en el centro de la banda.
- **H3, cerrado.** `PlanDrawing` y `RoadEditMarksDrawing` no lanzan el rayo sin nada que dibujar. Al pasar de vacío a dibujado, la escala se toma en el mismo fotograma, también si la malla llega del hilo de trabajo sin marcas.
- **H4, cerrado.** «En cola» sale entero a 1100 m (09). El rayado cruzado y el de una dirección se distinguen a 20 m (11) y a 150 m (10, donde el texto tapa parte del ajustado). El contorno cruza el borde del escarpe sin cortes a 1100 m (06).
- Los tests en verde son los que anota la ficha; no se han vuelto a pasar.

### H5 · menor · la ficha dice que falta una captura que ya está
- **Dónde.** `historia-149b-tramas-a-escala-de-pantalla.md`, «Pendiente, CA-H149b-2»: «y tampoco se ha capturado el rayado cruzado». Unas líneas antes cita la 10 y la 11, que lo enseñan.
- **Arreglo.** Quitar esa frase y poner que la 089b ya recoge la captura del área de 40 m (hoy pone «destino propuesto»).

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama`: sin problemas. `comprobar-deuda.ps1 -Rama`: sin deuda en lo que toca. `git merge-tree` con `main` (`0c7a941d8`): sin conflictos.
- No se ha compilado ni pasado ningún test (lo pide el encargo): rojo y verde son los que anota la ficha. Los hallazgos salen de leer el código, hacer cuentas y ampliar las capturas.

## Hallazgos de la primera revisión (cerrados)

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
- **CA-H149b-2 con un área de 40 m.** Ninguna herramienta dibuja aún un relleno. Destino: la 089b, que ya lo recoge en sus criterios (`64ef78018`).

## Capturas para el usuario
- **Enseñar 05 y 06**, en ese orden (Editar a 150 y 1100 m). Qué mirar: si se distinguen el tramo marcado para borrar (rojo) y el seleccionado (morado).
- **Avisar en la 05:** el tramo morado de abajo, con una raya oscura en el centro, lleva encima el contorno de «bajo el cursor» (deducido de sus colores y del código); no es un defecto. El seleccionado sin más es el de arriba.
- La 03 no conviene para el móvil: el camino mide 1 px y los guiones solo se ven ampliando. Si CA-H149b-4 vale así a 1100 m lo decide el usuario.
