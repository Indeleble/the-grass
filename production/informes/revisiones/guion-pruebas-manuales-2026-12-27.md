# Guion de pruebas manuales (2026-12-27)

Marca cada casilla si va bien; si no, apunta al lado qué has visto. Una captura (Win+Mayús+S) ayuda.

## Arrancar el juego (PowerShell, desde `main`)
1. Compilar: `dotnet build "C:\GameDev\The Grass\TheGrass.sln"`
2. Jugar: `& "C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --path "C:\GameDev\The Grass\src\Game"`
3. Si se queja de recursos sin importar: añade `--editor` al final, espera a que cargue y pulsa F5.

**Cámara:** WASD o flechas (mover), arrastrar con botón derecho (mover), Q/E (girar), R/F (inclinar), arrastrar con la rueda pulsada (orbitar), rueda (acercar), B (norte arriba).
**Reloj:** Espacio (pausa), teclas 1 a 5 (velocidad). Si el reloj está en pausa, las obras esperan.

## Rato 1: valle, agua y caminos (unos 20 minutos)
1. [ ] Al cargar, mira el valle de lejos. Debe verse el terreno con colores según el suelo, el borde del mapa sin huecos ni escalones, y el río. Apunta: ___
2. [ ] Acércate a una orilla y luego míralo a media distancia. El agua se funde con la orilla, cambia de tono con la profundidad, no trepa por laderas secas ni atraviesa el terreno. Apunta: ___
3. [ ] Con el reloj en marcha y luego en pausa: el agua se mueve y después se queda quieta. Apunta: ___
4. [ ] Pulsa C (Caminos) y el botón «Trazar». Haz dos o tres clics separados sobre el suelo. Aparece el plano sobre el terreno, con un adelanto que sigue al cursor. Apunta: ___
5. [ ] Sigue con un quiebro marcado. La esquina sale redondeada. Si no cabe la curva, esa parte se marca y dice «Limitada por el radio mínimo». Apunta: ___
6. [ ] Botón derecho (sin arrastrar) o «Deshacer»: quita el último punto. «Rehacer» lo devuelve. Apunta: ___
7. [ ] Doble clic termina el trazo. Traza otro que lo cruce y otro que termine encima de él. El cruce y la unión se dibujan enteros, sin trozos que falten ni picos. Apunta: ___
8. [ ] Imán: acerca el cursor a un extremo o al medio de un trazo. Sale un anillo con un texto y el punto se pega. Con Alt pulsado no se pega; la tecla I lo apaga y enciende. Apunta: ___
9. [ ] Con la pausa puesta, confirma (botón «Confirmar», Intro o un clic sobre el último punto). Sale «En cola: 1» y una marca en el suelo. Apunta: ___
10. [ ] Quita la pausa. La obra es instantánea (todavía no hay colonos) y el camino queda pintado en el suelo, con sus curvas y uniones. Míralo de cerca y de lejos. Apunta: ___
11. [ ] Traza uno nuevo que salga de una curva del ya construido y otro que acabe en mitad de un tramo recto. El imán se engancha, la rama sale suave y al confirmar queda unida. Apunta: ___
12. [ ] Intenta trazar algo imposible (una zigzag muy apretada, o pegado en paralelo a otro). Se marca el problema y el texto se entiende. Apunta: ___
13. [ ] «Descartar»: pide confirmación. Con el cuadro abierto, las teclas de cámara y reloj no responden; Esc lo cierra y conserva el plano. Apunta: ___

## Rato 2: zanjas, cambio de herramienta e idioma (unos 15 minutos)
1. [ ] Deja un camino a medio trazar y pulsa T (Terreno). El camino sin confirmar se ve tenue y «pendiente», y el botón Caminos avisa «Plano pendiente». Apunta: ___
2. [ ] Pulsa el botón «Excavar». Junto al cursor salen ancho y profundidad. Re Pág / Av Pág cambian la profundidad (menos / más); Ctrl+Re Pág / Ctrl+Av Pág o Ctrl+rueda, el ancho. Apunta: ___
3. [ ] Haz clics para trazar una zanja desde la orilla del río hacia tierra seca. La zanja se dibuja sobre la línea, con bordes rectos. Ojo: cambiar ancho o profundidad afecta hoy a todo el plano (ya apuntado). Apunta: ___
4. [ ] Confirma con la pausa quitada. El terreno se hunde al momento y no quedan huecos ni paredes raras. Apunta: ___
5. [ ] Deja correr el reloj a velocidad 4 o 5. ¿Entra el agua en la zanja? ¿Avanza de forma creíble? Apunta: ___
6. [ ] Excava una zanja que cruce un camino construido. Apunta qué dice el panel y qué pasa con el camino: ___
7. [ ] Cierra sin herramienta (Esc hasta salir). No debe quedar ningún plano sin confirmar dibujado. Apunta: ___
8. [ ] Idioma: no hay botón en el juego, sigue al de Windows al arrancar. Cierra, cambia el idioma para mostrar de Windows a inglés (puede pedir cerrar sesión) y abre. Todo sale en inglés (reloj, botones, avisos), sin textos cortados, solapados ni claves raras tipo `tools.sub.draw`. Apunta: ___
9. [ ] En cualquiera de los dos idiomas, aleja y acerca: los rótulos sobre el plano mantienen su tamaño y se leen. Apunta: ___

**No pruebes todavía:** editar o borrar caminos, Sendero, Pasarela, Nivelar, Rellenar, Plano inclinado, Terraza, Muro, cancelar una zanja ya confirmada ni guardar. Los botones pueden verse, pero no hacen nada.

---
## Qué historia cubre cada paso (para la principal)
| Paso | Historias |
|---|---|
| R1.1 | render 020a, 028b-2, 040, 041 |
| R1.2-3 | render 026, 040 |
| R1.4 | herramientas 017a, 017b, 018a-1, 046b |
| R1.5 | herramientas 040, 041, 041c |
| R1.6 | herramientas 081b |
| R1.7 | herramientas 066, 067, 082, 079b-4, 079b-6 |
| R1.8 | herramientas 045 |
| R1.9 | herramientas 081a, 018b-2a, 018b-2b-2, 018b-2b-3 |
| R1.10 | render 023b-2, 023c |
| R1.11 | herramientas 069, 070, 046b |
| R1.12-13 | herramientas 018a-2, 116, 018b-2c |
| R2.1 | herramientas 095 |
| R2.2-4 | herramientas 088c, 098; render 031 |
| R2.5-6 | render 026, 040 (agua en zanja y cruce: exploratorio) |
| R2.7 | herramientas 094 |
| R2.8 | textos 028; herramientas 027b |
| R2.9 | textos 028c |
