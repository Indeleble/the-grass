# Previa r700-fichas-agua (historias hidrologia 051 y render 040)

Diff revisado: `main...sesion/r700-fichas-agua` (2 fichas nuevas, sin código). Solo lectura; sin dotnet ni subagentes.

## Archivos contados contra el código
- 051: `ChannelSteadyDepth.cs`, `WaterSettlingStart.cs` existen; `CompoundSection.cs` es nuevo en `src/Simulation/Water/`. 3 ≤ 5. Correcto.
- 040: `src/Game/Water/water_surface.gdshader`. El `discard` está en `:76` y los uniforms `map_cells` y `cell_side_m` existen (`:11-12`). `draw_offset_m` existe en `terrain_surface.gdshader` y `Terrain3DView.cs`. 1 archivo. Correcto.
- No hay dependencias cruzadas. La 040 depende de la 020a (integrada). La 051 no depende de ninguna historia.

## Caudal de partida (decisión del usuario, cifras pendientes)
Ninguna ficha fija una cifra de caudal, ancho o hondo. La 051 lo declara en el estado y en CA-051-6. Es coherente con la decisión.

## Hallazgos
1. **Medio** · 051 CA-051-3 (`historia-051…:25`): el criterio no tiene condición de fallo clara. «Si falla con el caudal de data/, el test dice cuánto, no lo oculta» no dice si el test queda rojo o se anota. Además corre un día de solver con suelo y acuífero reales (021c está fuera de alcance), así que la infiltración puede mover el volumen más del 10 % con el caudal ×5 y poner el test en rojo por una causa ajena. Hay que fijar: el test falla o se anota; y si los tres caudales son obligatorios. Un día de CPU probablemente supere 10 s, así que hay que añadir `[Trait("Category","Slow")]`.
2. **Medio** · 051 Notas/CA-051-2 (`:24`, `:37`): `AddRegime` hoy suma el régimen a `onRiver`, que incluye las depresiones del río, además de a las celdas del cauce (`WaterSettlingStart.cs:70-85`). La ficha no dice qué pasa con esas depresiones al repartir con un solo nivel de agua. Tampoco define «conectadas con él» (¿vecindad de 4 u 8? ¿hasta el borde del mapa?). La definición no está marcada como `[PREGUNTA]` y es diseño sin cerrar. Añadir la regla o un `[PREGUNTA: aplicada la recomendada …]`.
3. **Menor** · 051 CA-051-3: los umbrales 10 % y 5 % y los factores ×0,1 y ×5 son cifras de test sin justificar. Añadir una línea con el porqué o un `[PREGUNTA: aplicada la recomendada …]`.
4. **Menor** · 051 Estado (`:4`): dice «Lista» pero su orden recomendado es «tras fijar el caudal». CA-051-6 mide con ese caudal. Conviene que `/repartir` no la lance antes. Basta una nota en la épica o en el reparto; no hay que cambiar la ficha.
5. **Menor** · 040 CA-H040-1 (`:23`): `cell_side_m/2` mete un 0,5 fijo en el sombreador, cuando lo que se quiere es igualar el `draw_offset_m` del terreno. Si ese desplazamiento fuera un dato y no la mitad de la celda, el agua y el terreno se desalinearían. Pedir en la ficha que el sombreador use el mismo `draw_offset_m` (ya es uniform en el terreno) o que justifique con un comentario por qué es siempre media celda. No es un número de diseño nuevo.
6. **Menor** · 040 CA-H040-3: «no cambia el coste de GPU» no se puede comprobar. Reformular como «el recorte sigue siendo el mismo `discard`, sin ramas ni muestreos nuevos» (revisión del especialista).

## Sin hallazgos
- Los TR y ADR citados y la especificación existen y están aprobados.
- La 040 es una historia visual con captura del usuario y revisión del `godot-shaders-specialist`, como exige `sesiones.md`.
- La 040 anota capturas pendientes y no las da por hechas.
- Ninguna ficha edita documentos aprobados ni `descripcion-del-juego.md`.

## Repaso (diff `d3fe01e3..97b5d1c9`, solo las dos fichas)
Los seis hallazgos quedan resueltos: 1 (rojo, tres caudales obligatorios, sin suelo, `Slow`), 2 (vecindad de 4 y depresiones no conectadas intactas, con `[PREGUNTA]` aplicada), 3 (tolerancias justificadas), 4 (estado «Espera (caudal de partida)»), 5 (mismo `draw_offset_m` o comentario que lo ate), 6 (reformulado como mismo `discard`, lo revisa el especialista). Nota sin gravedad: en CA-H040-1 «no se añade ningún uniform» convive con «mismo `draw_offset_m`»; la salida con comentario lo cubre y lo decide el implementador.

Veredicto: APROBADA
Hallazgos abiertos: 0
