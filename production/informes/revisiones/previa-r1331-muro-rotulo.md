# Revisión previa: r1331-muro-rotulo (herramientas-de-trazado 161)

> Sesión `r1332-revision-161`, independiente, solo lectura · 2027-01-01 · diff `main...sesion/r1331-muro-rotulo`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 5
Deuda solucionable pendiente: 1
Commit revisado: e6dd91988b9fcdff14c5ba315cb49efd0e30fc83

Apuntar a la cara funciona y el orden de commits es correcto. Falla lo que se le dice al jugador: el resaltado no siempre es lo que se marca, una pasarela visible pierde ante el muro de debajo y «En cola» no se quita.

## Filtro
- `comprobar-antes-de-revisar` (0 avisos, 0 `using`, sin tests aflojados), `comprobar-historia`: limpios. `comprobar-deuda`: solo TD-513 (CARPETA), disparador no cumplido.
- Rápidas de `Presentation.Tests`: 4179 superados. Las de `Simulation` no se repiten (la rama no la toca).
- Los hallazgos 1 a 3 se han reproducido con tests temporales sobre `RoadEditScene`, ya borrados. No se ha abierto el juego.

## ¿Puede ver resaltado una cosa y borrar otra?
**Sí, sin nada seleccionado** (hallazgos 1 y 2). No se borra al momento: Supr solo marca, el muro marcado se dibuja distinto y falta confirmar. Por eso es medio y no serio.
**Con algo seleccionado, no**: el clic puede elegir el camino tapado, pero Supr actúa sobre esa selección, que se ve, y gana al muro.

## Hallazgos
1. **[MEDIO] Se resalta el camino tapado y Supr marca el muro.** `RoadEditInput.cs:115-133` (`Hover`) y `:150`.
   - Escenario: camino en z = 50, muro de 3 m en z = 51, cámara a 30 m de altura en z = 100, cursor en (40, 50). Resaltado: `Road 1`; tras Supr: muro marcado, ningún camino.
   - Arreglo: decidir el objetivo en un solo sitio, para el resaltado y para Supr. Mínimo: con una cara de muro bajo el cursor y nada seleccionado, `Hover` no resalta el camino. Que el clic también deje de elegir lo tapado es decisión del usuario; si no cambia, el resaltado deja de anunciar el clic y hay que corregir su comentario.
2. **[MEDIO] Una pasarela que pasa por encima de un muro pierde ante él, aunque sea lo que se ve.** `WallDemolitionController.cs:104` (`FaceUnder`) solo compara con el terreno, no con los tableros.
   - Escenario: tablero a 3,5 m a lo largo de x = 40 sobre un muro de 3 m en z = 70, misma cámara, cursor en (40, 68,42). El rayo toca antes el tablero (z ≈ 72,1). Resaltado: la pasarela; Supr marca el muro de debajo. En `main` marcaba la pasarela: es una regresión, y cruzar un muro o una presa con pasarela es un caso normal.
   - Arreglo: un tablero que el rayo corta antes que la cara la tapa (alturas de los nodos, como `RoadEditSight.DeckOf`). Test antes.
3. **[MEDIO] «En cola» sigue junto al cursor cuando ya no es verdad.** `RoadEditReason.cs:20-21`: `Circumstances` no mira la cola ni el muro apuntado.
   - Escenario: Supr sobre un muro en cola, se reanuda, el muro cae y el cursor pasa a suelo vacío en (10, 10). `Frame()` sigue dando `tools.mark.queued`. Dura hasta que cambien el objetivo de camino, las marcas, el plano o la subherramienta.
   - Arreglo: que el motivo caduque al dejar de apuntar a ese muro o al salir este de la cola. Test antes. Toca un archivo más (ver «Alcance»).
4. **[MENOR] Un suelo rasante cuenta como «sin suelo» y deja ver muros detrás.** `WallDemolitionController.cs:106-108`; `TerrainPicker.Accepted` devuelve `null` si el rayo toca el suelo a menos de 2° (`min_grazing_angle_deg`).
   - Escenario (leído en el código, no reproducido): mirando casi a ras de una loma, el corte se descarta, la distancia queda infinita y se marca un muro oculto tras ella. Tampoco se aplica el alcance de la cámara.
   - Arreglo: para tapar, usar el primer corte sin el filtro de ángulo (`TerrainPicker` ya tiene un constructor para eso).
5. **[MENOR] La 162 está `Lista` sin los archivos contados** (práctica 1 de épica). Su propia ficha dice «Sin verificar».
   - Comprobado: `PlanDrawing` ya tiene `_Process` en cada fotograma. Lo montan `RoadToolNode`, `TerrainToolNode`, `DitchToolNode` y `TrenchOverlay`, y ninguno aparece en la lista, así que 5 archivos puede quedarse corto.
   - Arreglo: contar y partir, o dejarla en borrador.

## Los dos criterios de la 162
- **Rótulo bajo el panel**: el diagnóstico es correcto. En la captura de 042c el texto cortado es el `Label3D` de `PlanLabels`; el del cursor (`RoadEditNode`, `ReasonLayer = 2`) ya va por encima. El criterio nuevo es comprobable, pero solo habla de «el panel»: que diga si incluye la barra inferior de herramientas.
- **Captura del usuario**: correcto que la tenga, pero no sustituye a la de la 161, que sigue pendiente en su ficha.
- **Es la deuda que cuento**: era un criterio de la 161 y se puede solucionar. «Antes de integrar, todo lo solucionable», punto 3, pide hacer la 162 en esta misma rama o que la rama espere. Integrar la 161 sin ella necesita el sí del usuario.

## Alcance
La rama ya usa 5 archivos de producción. Los hallazgos 1, 2 y 4 caben en ellos; el 3 añade `RoadEditReason.cs` (6, dentro del máximo de `CLAUDE.md`, por encima del objetivo de 5).

## Sin defecto
- Los cortes del rayo con la línea y la corona; muro sin suelo detrás; `Mark` e `IsQueued` eligen el mismo muro; texto en `en` y `es`; sin Godot en `Presentation` ni valores de diseño en el código.
- Tramo antiguo sin línea: se sigue apuntando por el suelo, decisión anotada en la ficha.

## Para la principal
Falta la fila de la 162 en la épica, y la de la 161 sigue en `Lista`. «Revisión de código» de la 161 dice «Pendiente»: rellenarla tras el repaso.
