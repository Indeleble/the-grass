---
titulo: Usos reales de canales y acequias — qué puede hacer el jugador y qué falta
sistema: transversal
estado: borrador
fecha: 2026-12-31
relacionados:
  - docs/10-sistemas/agua/obras-hidraulicas/especificacion.md
  - docs/10-sistemas/agua/riego/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md
  - docs/30-investigacion/auditoria-de-diseno/README.md
  - production/epics/obras-hidraulicas.md
---
# Usos reales de canales y acequias

Parte de siete fotos del usuario. Interesa el concepto, no el aspecto. **No decide ni cambia nada.** Leído en el código (`main` en `b97eaf6d8`) y en los documentos; no se ha jugado ni compilado. **[C]**: cálculo o deducción propia. Los números entre corchetes son las fuentes del final.

Abreviaturas: **OH** = especificación de obras hidráulicas; **EOH** = `production/epics/obras-hidraulicas.md`; **H** = especificación de hidrología; **T** = la de terraformación; **P3** = `docs/30-investigacion/auditoria-de-diseno/paso-3-*.md`.

## En corto
1. **Hoy el jugador no puede hacer ninguna acequia.** El agua que corre por ella está programada; falta la herramienta (015d → 015 → 016). Muros, zanjas y rellenos sí se pueden hacer.
2. **Con lo previsto saldrían bien** la acequia excavada con ramas y los saltos donde el terreno baja solo. **No saldrían** el canal elevado, el riego desde el borde ni el salto que atraviesa un muro de bancal.
3. **La idea que falta es una:** en todas las fotos de riego **el agua va más alta que el campo**. Una acequia excavada la lleva más baja. Para subirla hacen falta **pared**, **compuerta** y una **salida lateral**.
4. **Los muros en ladera y cárcava ya se levantan, pero están secos y sin bosque.** En la partida no llueve, el suelo no absorbe y no hay árboles. Es trabajo previsto o decidido, no un hueco de diseño.
5. **El bombeo cabe** si no se cierran las siete cosas de «Qué no cerrar hoy».

## Qué se ve en cada foto
| Foto | Uso | Qué hace el agua en la realidad |
|---|---|---|
| 1 | Acequia de piedra entre bancales (tipo Tipón) | Tramos casi llanos unidos por saltos, para bajar sin erosionar [2]; en Tipón caen hasta 4,6 m [1]. Se bifurca, riega un bancal y lo que sobra o rezuma sirve al de abajo [3] |
| 2 | Canal elevado junto a un camino | Conserva la altura para que el agua llegue sola al campo o salve una vaguada [2]. No gana altura: el agua tiene que entrar ya alta [C] |
| 3 | Surcos, canal revestido, pérdidas | Los surcos piden pendiente de 0,05 a 0,5 % y hasta 3 l/s cada uno en llano [4]. En canales de más de 2 km llega el 60 % (arena), 80 % (arcilla) o 95 % (revestido) [6]. En un canal medido en Egipto, la evaporación era unas 25 veces menor que la filtración [7] |
| 4 | Acequia de tierra con tubos sifón | El tubo salta el borde si el agua de la acequia está más alta que su salida. Con 10 cm de diferencia, uno de 5 cm da 1,65 l/s. Lo más común es abrir un portillo en el borde y volver a cerrarlo [5] |
| 5 | Terrazas de piedra seca y bosque | Frenan, infiltran y sujetan tierra. En un dique de vaguada de Túnez, el suelo guardó 410 mm frente a 225 en la cárcava sin obra [8]. El agua a la vista dura poco. Plazo del bosque: **sin fuente** |
| 6 y 7 | Presas pequeñas en serie | Piedra suelta, hasta 1 m de alto, con las alas metidas en la orilla [9]; el pie de una a la altura de la cresta de la siguiente [10]. Se llenan de tierra: 37 presas retuvieron 75 t en 4 años y quitaron el 60 % de la escorrentía de las tormentas pequeñas, nada en las grandes [11] |

## En el juego, pieza a pieza
**Hoy** = el jugador lo puede hacer en el valle. **Previsto** = documento aprobado o historia. **Decidido** = respuesta del usuario sin llevar aún a un documento aprobado. **No** = nadie lo ha escrito.

| Pieza | Fotos | Estado | Dónde y con qué límite |
|---|---|---|---|
| Trazar una acequia (ancho, hondo, toma, pendiente) | 1, 3, 4 | **Previsto**, cerca | Historias 015d, 015 y 016 (EOH). Ancho y hondo, de 0,2 a 1 m |
| Bifurcar | 1 | **Previsto** | OH, casos 14 y 21: una rama nace a media acequia, en T o en cruz, con su propio fondo. Falta medirlo con agua: 032 |
| Repartir a partes | 1 | **No** como mando | Hoy depende del ancho y del fondo de cada rama. Compuerta: OH, regla 6, aprobada y **sin historia** (OH7) |
| Salto donde el terreno baja solo | 1 | **Previsto** | Sale de la fórmula: el fondo baja con el terreno (`DitchBed.cs:83`) |
| Salto a través de un muro de bancal | 1, 5 | **No** | Se rechaza (`ditch_face_in_wall`, `DitchFaceUse.cs:75`). Lo aprobado es un paso cubierto bajo un muro de una celda (OH, regla 13), sin historia (OH5) |
| Revestir de piedra | 1, 2, 3 | **Aprobado a medias** | Es una de las cuatro técnicas del MVP, «menos pérdida por el lecho» (`atributos-y-habilidades/especificacion.md:258`), pero OH no la recoge: solo hay tipo de tierra. Sin historia |
| Arcilla apisonada | 3 | **Decidido** (respuesta 3) | Solo para balsas, al rellenar (P3 agua guardada). Para acequias, nada escrito |
| Pared donde el terreno no llega | 2 | **Decidido** (31-12) | Opcional, de piedra y tierra. Falta la altura máxima y pasarlo a OH; hoy el fondo va siempre bajo el terreno (OH, F1) |
| Canal elevado, sobre muro o pilares | 2 | **No** | Rodeo con la 016: rellenar un lomo y trazar encima, en ese orden; después la acequia bloquea el terreno |
| Junto a un camino, o cruzarlo | 2 | **Previsto** | Al lado sí, fuera de sus taludes. Cruzarlo, con pasarela (OH, regla 10) |
| Compuerta que sube el agua | 3, 4 | **Previsto** | OH, regla 6: cerrada retiene y sube el agua por detrás. Sin historia |
| Sacar agua a mitad de recorrido (portillo, sifón, boquera) | 4 | **No** | En un tramo recto el borde no se abre (OH, regla 3). Solo desagua por el extremo (046, implementada) o por desborde |
| Surcos | 3 | **No** como surcos | Riego, regla 2: una acequia de campo por franja y humedad a unos 2 m. De una en una, sin copiar en paralelo |
| Que la acequia moje el suelo | 1, 3, 4 | **Previsto** | Infiltración por lo que moja: H, F2, e historia 033. Suelo en la partida: hidrología 033a. Las dos, bloqueadas |
| Pérdidas: fondo, aire, derrame | 3 | **Previsto** | El derrame ya está en el cálculo del agua; fondo y aire esperan al suelo. Sin cifra de eficiencia (riego, regla 7) |
| Fugas por mal estado, robo de agua | 3 | **No** | Sin mantenimiento en el MVP (OH, regla 11). Robo: no propongo añadirlo |
| Canal grande (2 m o más) | 3 | **Hoy**, de tierra | Es una zanja excavada (OH, visión general). Revestirla: no previsto |
| Muro de contención y bancal | 1, 5 | **Hoy**, a mano | Muro de piedra de hasta 3 m y relleno detrás. La herramienta Terraza sale apagada (`ToolSelector.cs:47-50`) |
| Presas en serie | 6, 7 | **Hoy**, una a una | Embalsan y rebosan, solo con agua del río. Sin vertedero más bajo en el centro |
| Agua que corre por laderas y cárcavas | 5-7 | **Previsto y decidido** | Lluvia: H, reglas aprobadas, sin épica de clima. Tierra que se sella: respuesta 1 |
| Zanja a nivel en ladera | 5 | **Decidido** (respuesta 13) | Falta que la herramienta siga la curva del terreno; sin historia |
| Piedra que deja pasar agua | 5-7 | **No** | Regla aprobada: todo muro es estanco (H, regla de muros). El bancal sería una bañera |
| Tierra que se posa y forma escalón | 6, 7 | **Decidido** (respuesta 12) | Se guarda como tierra fértil que se recupera excavando; el terreno no sube solo |
| Árboles que beben de lo infiltrado | 5-7 | **Decidido** (respuesta 2) | Falta en vegetación e hidrología. Los árboles están aplazados (`production/epics/vegetacion.md`) |
| Quitar una acequia | todas | **Previsto**, sin historia | Desde su ficha (`extension.md`, regla 32). Importa: la acequia bloquea excavar y rellenar en sus celdas |
| Subir agua a mano (shaduf) y pozo | — | **Previsto**, sin historia | OH, reglas 7 y 8: hasta 2,5 m |
| Noria, ariete, bombas | — | **Aplazado**; ariete, **No** | OH, pregunta 1; `docs/10-sistemas/energia/` solo tiene README |

## Huecos, por importancia
1. **El agua va por debajo del campo.** Sin pared ni compuerta, en llano una acequia solo moja su franja. Afecta a las fotos 2, 3 y 4.
2. **No hay salida lateral.** Hay que hacer una rama por cada punto de riego.
3. **Un muro corta el paso a la acequia.** La foto 1 entera es imposible: bancales con muros y agua que los atraviesa.
4. **La acequia aún no moja el suelo** (033 y 033a) y no llueve en laderas. Sin esto, todo lo demás se ve pero no sirve.
5. **No se puede quitar una acequia mal hecha.** Junto a la 016 sería mucho más cómodo.
6. **Compuerta y paso bajo muro, aprobados y sin historia.** Son lo que convierte una presa en agua guardada para verano.
7. **Revestimiento prometido como técnica del MVP,** pero la especificación de acequias no lo conoce.
8. **Piedra seca estanca.** Los bancales de las fotos drenan; los nuestros se encharcarían.
9. **Muro levantado sobre una acequia ya hecha.** La validación no lo rechaza (`WorkOrderValidation.cs:355` solo mira celdas cuyo suelo cambia) y no hay regla escrita ni test encontrado: hay que decidirlo.
10. **Comodidad:** surcos en paralelo, terraza de una vez, presas en serie, imán a la acequia existente.

**El agua que hay, en su escala.** La rama `sesion/r1219-caudal`, aún sin integrar, deja el río en 60 l/s en primavera y 6 en verano. En verano, cuatro tubos sifón de 5 cm con 10 cm de carga se lo beberían entero [C]. Repartir y guardar agua será una decisión de verdad.

## Cómo cubrirlo (propuesta, sin decidir)
**A. Terminar lo que ya está en marcha:** 015d, 015, 016 y, a la vez, quitar una acequia. Después, 033 y 033a.

**B. «Con pared», una sola opción que cubre las fotos 1 y 2.** Donde el terreno queda bajo el fondo elegido, la acequia levanta pared en vez de hundirse o derramar.
- Sirve para el canal elevado y para que el agua mande sobre el campo.
- *Idea por comprobar* [C]: tratar esa celda como un muro bajo con la zanja tallada en lo alto. Hoy el agua ya cuenta la altura del muro (`SessionWater.cs:66`) y el fondo admite cotas por encima del suelo (`FaceChannelRow.BedUnits`), pero ADR-0020 (nota del 29-12) prohíbe que el fondo de la zanja quede por encima de la celda. Pide nota de ADR y prueba con agua.
- Precio: ocupa la celda de 2 m y corta el paso como un muro. El canal sobre pilares, que deja pasar por debajo, sería otra obra, más adelante.

**C. Salida lateral con un clic.** Un clic en el borde abre una boquera hacia ese lado; otro la cierra. Hace el trabajo del portillo, la compuertilla y el sifón sin simular tubos. Sale agua solo si está más alta que el campo, igual que en la realidad.

**D. La acequia atraviesa el muro.** Al trazarla por un muro de bancal, este se abre solo en esa celda: si al otro lado el terreno baja, el agua cae; si es una presa, pasa por debajo, que es lo ya aprobado.

- **E. Material de la acequia:** tierra o piedra, como tipos en `data/`, cada uno con su pérdida y su roce. La arcilla puede ser otro tipo después.
- **F. Presas y bancales:** mantenerlos como están; la filtración, como dato de cada material de muro, a cero hasta que haya lluvia y suelo.

**Orden sugerido:** A → C y compuerta → D → B → E → comodidad. La pared (B) es lo que más cambia, pero sin salidas (C) se nota poco.

## Bombeo futuro
| Máquina | Sube | Caudal | Qué le pide al juego |
|---|---|---|---|
| Shaduf [12] | 1-3 m | 2-4 m³/h | Una persona. Ya especificado |
| Noria de corriente [12] | 0,5-8 m | 5-50 m³/h | Agua con velocidad: leer el caudal de un sitio; mejora con una presa baja |
| Noria de animal [12] | 1,5-10 m | 5-25 m³/h | Animal y pozo |
| Ariete [12][13] | 10-100 m | A 6 veces el salto, sube un 10 % [C] | Salto de unos 0,9 m; el resto del agua sigue río abajo |
| Bomba de viento o eléctrica | Según equipo | Según equipo | Viento o electricidad; techo tecnológico ya fijado |

Todas son lo mismo para el agua: **quitar de un sitio y poner en otro más alto.** Eso ya existe en el núcleo entre dos celdas cualesquiera (`WaterTransfer`, `WaterStepInput.cs:14`), y la descarga ya puede ir al arranque de una acequia (OH, regla 8).

### Qué no cerrar hoy
1. **Fondo por encima del terreno:** que ninguna historia nueva lo dé por imposible.
2. **Distancia entre toma y descarga:** dejarla como dato de cada máquina. La de 1 celda es del shaduf.
3. **Tipo de acequia en cada trazo:** ya viaja en la orden (`DitchTraceOrder.TypeId`). La 033 debería admitir desde el principio una pérdida por tipo.
4. **Bordes que se abren:** la regla de qué lado está abierto no debe servir solo para extremos y esquinas.
5. **Caudal legible por sitio** para noria y molino. Sin historia (EOH, «Pendiente sin historia», TD-434).
6. **Muro estanco como dato,** no como supuesto de acequias, compuertas y tarjeta gráfica.
7. **Entrada de agua en cualquier celda,** no solo desde el río: la lluvia y las bombas la necesitan.

## Preguntas para el usuario
**Sentido del agua (2026-12-31):** lo decide la propia agua, que va donde hay hueco; una acequia puede unir dos depósitos y correr hacia uno u otro según cuál esté más lleno. El lado alto del fondo lo decide el terreno, no el sentido del trazo, y se puede retomar por cualquier punta. **Fondo plano:** botón «a nivel», ya activado cuando la acequia toma agua por su extremo bajo (respuesta A). **Al alargar una acequia construida**, el tramo nuevo empieza a la altura del viejo, sin escalón (respuesta A).

Respuestas (2026-12-31): **1: A** (la acequia atraviesa el muro, que se abre solo donde pasa); **2: A**, como un elemento que se coloca: una compuerta en el borde que permite regar a manta. El objetivo principal de las acequias es transportar e infiltrar agua.

1. **[PREGUNTA] ¿La acequia puede atravesar un muro?**
   - **A (recomendada):** sí, el muro se abre solo donde pasa. En un bancal el agua cae al de abajo; en una presa sale por debajo.
   - B: solo por debajo de presas, como está aprobado. En los bancales habría que dejar un hueco a mano.
2. **[PREGUNTA] ¿Cómo se saca agua a mitad de una acequia?**
   - **A (recomendada):** con un clic en el borde, que se abre y se cierra. Hace también de sifón.
   - B: con una acequia pequeña por cada salida, como hasta ahora.
3. **[PREGUNTA] ¿Hasta qué altura puede levantar pared una acequia?** **Respuesta: A** (hasta 1 m). En el MVP la pared es genérica. **Pendiente a medio plazo:** diseño completo y realista de formas y materiales (con tierra sola, solo unos centímetros; un canal elevado pide piedra, ladrillo, arcilla, madera...).
   - **A (recomendada):** hasta 1 m sobre el suelo. Para ir más alta, encima de un muro. Los pilares, más adelante.
   - B: solo lo justo para salvar baches, unos 30 cm; el canal elevado de la foto no se podría hacer.
4. **[PREGUNTA] ¿Qué gana una acequia de piedra?** **Respuesta: A** (pierde menos agua a cambio de piedra y trabajo; la de tierra infiltra más).
   - **A (recomendada):** pierde menos agua por el camino, a cambio de piedra y trabajo. La de tierra pierde más, pero esa agua cría árboles en su orilla: las dos valen para algo.
   - B: solo cambia el aspecto.
5. **[PREGUNTA] ¿El muro de piedra seca deja pasar agua?** **Respuesta: A** (se deja preparado, sin efecto hasta que haya lluvia y suelo).
   - **A (recomendada):** se deja preparado, sin efecto, hasta que haya lluvia y suelo; entonces se prueba.
   - B: siempre estanco: más simple, pero los bancales se encharcan.
6. **[PREGUNTA] ¿Y si levantas un muro sobre una acequia ya hecha?** **Respuesta: A** (la acequia sigue pasando).
   - **A (recomendada):** igual que en la pregunta 1: la acequia sigue pasando.
   - B: no deja; primero hay que quitar la acequia.
7. **[PREGUNTA] ¿Surcos entre las hileras de cultivo?** **Respuesta: A, con un cambio:** no salen solos; los preparan los colonos y el jugador los ve hacerlo.
   - **A (recomendada):** cuando haya cultivos: se pinta el campo y salen solos en paralelo.
   - B: nunca como surcos; basta una acequia por franja.

## Fuentes (consultadas el 2026-12-31; «extracto»: visto solo en el buscador)
- [1] ASCE, *Tipon*: https://www.asce.org/about-civil-engineering/history-and-heritage/historic-landmarks/tipon · [2] FAO R4082E, cap. 5: https://www.fao.org/3/r4082e/r4082e06.htm · [3] Ortloff (2022), *Water*: https://www.mdpi.com/2073-4441/14/1/102
- [4] FAO, *Furrow irrigation*: https://www.fao.org/4/s8684e/s8684e04.htm · [5] FAO, sifones y tomas de campo: https://www.fao.org/4/s8684e/s8684e09.htm · [6] FAO, *Irrigation efficiencies*: https://www.fao.org/3/t7202e/t7202e08.htm · [7] Canal en Egipto (2023): https://www.mdpi.com/2300-7575/23/2/5 (2,20 frente a 0,086 Mm³ al mes)
- [8] *Jessour* de Túnez (2020), *Water*: https://www.mdpi.com/2073-4441/12/1/295 · [9] FAO, *Gully control*: https://www.fao.org/4/ad082e/AD082e03.htm · [10] Ohio EPA, *Rock check dam* (extracto): https://dam.assets.ohio.gov/image/upload/epa.ohio.gov/Portals/35/storm/technical_assistance/6.4_Rock_Check_Dam.pdf · [11] Polyakov (2014), Arizona, resumen: https://rangelandsgateway.org/dlio/5346
- [12] Fraenkel (1986), FAO 43, *Water lifting*: https://www.fao.org/4/ah810e/AH810E07.htm · [13] NC State, *Hydraulic ram pumps*: https://content.ces.ncsu.edu/hydraulic-ram-pumps
- Fuga que recarga: acequias de careo de Bérchules, 48 % de la recarga (extracto): https://accedacris.ulpgc.es/handle/10553/115447
