# Revisión previa: sesion/r770-caminos-visibles (36da7200, historia render 023b-2)

Sesión r773, 2026-12-25, solo lectura, sin subagentes. Diff `main...sesion/r770-caminos-visibles`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 1

Ninguno es serio ni medio, y ninguno afecta a cómo pinta el sombreador. Se arreglan en la rama en una pasada corta.

## Hallazgos
1. **Menor, comentario falso.** `src/Game/Terrain/terrain_surface.gdshader:22` dice que `Terrain3DRoadField` pone los parámetros; la clase se llama `TerrainRoadBinding` desde 992e7319. Quien lo busque no encuentra nada. Arreglo: cambiar el nombre.
2. **Menor, capturas anteriores al arreglo.** 04 a 14 (salvo 05b y las `-gris`) son de las 11:18-11:22; el sombreador cambió a las 11:26 (8027086e). La que importa es la 06: es la única a la distancia máxima, justo donde el arreglo cambió el dibujo, y sostiene CA-1. La ficha no lo dice. Arreglo: repetir la 06, y la 07, 08 y 14, que sostienen CA-5; repetir o fechar en la ficha el resto.
3. **Menor, falta la arcilla (CA-2 pide cinco sustratos).** La ficha lo da por imposible porque no hay un parche uniforme de 16 m, pero ese tamaño lo fija la propia muestra (`RoadFieldSampleTiles.cs:22`). Hay arcilla junto al centro: es el anillo naranja de las capturas 01, 02 y 05. Arreglo: un tramo construido y otro en obras que crucen ese anillo, con su captura en color y en gris.
4. **Menor, pendiente sin destino (es la deuda solucionable).** CA-7 concluye «historia aparte» para adaptar el color al sustrato y no cita ninguna; tampoco tiene destino el poco contraste sobre roca y grava. Arreglo: escribir la ficha en `Borrador` con la decisión del usuario como `[PREGUNTA]`, o proponer a la principal una fila en la épica, y citarla. De paso, citar `luz-y-entorno` LE4 en la captura de noche.

## Repaso de los arreglos del especialista (8027086e)
- **Centelleo lejano (medio): bien resuelto en código.** Con un píxel de más de 2 m la opacidad baja como `margen / píxel`. Reduce el centelleo, no lo anula: el campo se sigue leyendo en un punto por píxel. Si se nota en movimiento lo juzga el usuario.
- **Escalones entre construido y en obras: correcto.** La proporción se pondera solo con las esquinas con camino y se corta al 50 %, con un píxel de transición. En la 03 el corte es recto y limpio.
- **Ruido sin pintar: correcto.** La salida temprana usa el mismo alcance que la cobertura (ruido + medio píxel), así que no recorta el borde. Las derivadas se toman antes de cualquier salida.
- **Medida de GPU: válida.** El registro es de las 11:38, posterior al arreglo: 1,365 ms de mediana para el fotograma entero, por debajo de 2 ms. «Sin caminos» solo quita las teselas; la ficha lo dice. No cubre la GPU mínima.

## De 5 a 6 archivos: justificado
El sexto, `RoadFieldTile.cs`, solo añade `RoadFieldSection.Straight` (5 líneas, con su test antes). `Game` no puede nombrar `Mm2`: `ArchitectureTests` reserva la geometría a `Presentation`. No pasa del límite de 6 de CLAUDE.md, está reclamado y la ficha lo explica.

## Comprobado
- Build sin avisos, formato limpio y pruebas rápidas en verde sobre 36da7200 (Simulation 9473, Presentation 2409, 1 omitida, 0 fallos). `comprobar-premisas`: sin hallazgos.
- Contrato del campo: media celda, muestras en las esquinas, lectura sin filtro del motor y borde compartido entre teselas. Sin valores de diseño en el sombreador; `data/` sin cambios.
- La muestra y el medidor solo se compilan con `TOOLS`. TD-534 (`ValleyView.cs`) ya tiene destino: historia 041.
- Capturas en color, 12-gris, 15 y 16 miradas: sin costuras ni escalones; fuera de la franja se conserva el sustrato.

## Para el usuario (no son hallazgos)
- Color: el prototipo aprobado es marrón tierra y `data/` trae gris `#8a847a`.
- El tramo en obras casi no se ve sobre roca (12) y se ve poco sobre grava (10).
- Movimiento: no hay grabación (CA-1); se mira en vivo con `godot --path src/Game -- --road-field-sample`.

## Para la principal
- `comprobar-historia.ps1` avisa de que no hay un `test(...)` antes del primer `feat`: es la excepción de presentación pura; la única pieza con lógica sí lo tiene. Pedirá `-SinEvidencias`.
- La 023b (contrato, punto 2) aún dice «tipo de la muestra más cercana»; anotar allí la desviación. Fila 023b-2 de la épica por actualizar.
- El worktree r770 tiene sin seguimiento un registro, `src/Game/.gitignore` del puente y muchos `.uid` generados: limpiar antes de integrar.
