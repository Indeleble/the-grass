---
titulo: Capas de información
sistema: interfaz/capas-de-informacion
estado: aprobado
fecha: 2026-11-30
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/mundo/suelo/especificacion.md
  - docs/10-sistemas/ecologia/vegetacion/especificacion.md
  - docs/10-sistemas/agricultura/cultivos/especificacion.md
  - docs/10-sistemas/produccion/zonas/especificacion.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/mundo/clima/especificacion.md
  - docs/10-sistemas/interfaz/avisos/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - docs/10-sistemas/interfaz/camara-y-controles/especificacion.md
  - docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md
---

# Capas de información

## Resumen

Las capas de información son vistas de lectura que el jugador activa sobre el mapa para leer el **estado actual** del mundo: el agua (estado, profundidad, flujo, humedad, acuífero por tramo y tramos cortados), el suelo, la vegetación, los cultivos (cultivo, fase y vigor), las zonas y los caminos. Esta especificación fija el catálogo de capas y de vistas, cómo se activan, cómo se leen (valor al cursor, escala, leyenda, accesibilidad y daltonismo) y, sobre todo, lo que **no** muestran: ninguna previsión, ninguna marca de riesgo, ninguna masa de agua como objeto. Una capa nunca da órdenes ni recomienda; solo enseña lo que hay hoy. No es dueña de ningún dato: cada capa lee lo que su sistema publica.

> **Referencia rápida** — Capa: `Presentación` · Prioridad: `MVP (agua, suelo, zonas); Alpha (vegetación, cultivos, caminos)` · Depende de: `agua/hidrologia, mundo/suelo, ecologia/vegetacion, agricultura/cultivos, produccion/zonas, logistica/caminos (datos); interfaz/camara-y-controles (acciones); débil: interfaz/herramientas-de-trazado, interfaz/ciclo-de-luz, interfaz/avisos, partida/opciones-y-mods` · Pilares: `Principio transversal. El estado del mundo se ve en el mundo; Pilar 2. Condiciones, no órdenes; el mundo sorprende`

## Origen en la descripción

- §9: los parámetros por zona son consultables.
- §2, Transversal: el estado del mundo se ve en el mundo, antes que en un panel. Las capas no sustituyen al mundo: lo **leen con más precisión** (un valor, una escala) cuando el jugador quiere saber cuánto.
- Criterios del usuario (2026-11-25 y 2026-11-26): solo el estado actual, nunca predicciones ni previsiones; marcas solo con la herramienta abierta o la obra en curso; el mundo sorprende; sin microgestión obligatoria; el agua no es una entidad.
- Decisión del usuario (2026-11-26): no hay capa de microclima en el MVP; basta la consulta de un sitio, que da el valor de la celda de microclima de 8 m que lo contiene (ADR-0023 D1; cambio admin 2026-12-03).

## Visión general

El mapa se lee a simple vista: el cauce baja, el campo se seca, el camino se corta. La capa existe para el momento en que el jugador necesita más: «¿cuánta agua hay aquí?», «¿qué tramo del acuífero está más bajo?», «¿qué parte del campo no se ha sembrado?». Activa una capa, el terreno se tiñe con una escala de colores y patrones, mira el valor exacto con el cursor y la apaga. No cambia nada del mundo, no gasta tiempo de partida y se puede usar en pausa o a cualquier velocidad.

## Fantasía del jugador

Un cartógrafo con un juego de lentes. Cada lente enseña una cosa verdadera de hoy, nunca lo que pasará mañana. Si el río crece, el jugador lo descubre cuando crece; la lente solo le dice cuánta agua hay ahora y por dónde corre.

## Diseño detallado

### Reglas

1. **Qué es una capa.** Una vista de **solo lectura** sobre el mapa. No envía comandos, no cambia la simulación, no se guarda como parte del estado del mundo y no produce avisos. Obtiene sus datos por consulta a la simulación (`src/Game` lee, no escribe). El estado de la interfaz (qué capa está activa) es una preferencia de sesión (decisión del usuario, 2026-11-30: no se guarda en la partida).

2. **Solo el estado actual (regla de oro).** Una capa enseña el valor que tiene el mundo **en el último paso publicado**. Nunca previsiones ni tendencias: ni nivel de crecida ordinaria, ni «se secará», ni «subirá», ni marcas de riesgo, ni flechas de tendencia, ni «días hasta…», ni rendimiento esperado, ni vida restante de una planta, ni tipo de año o tormentas futuras. Lo que el sistema dueño declara como «no se muestra» (clima, cultivos, vegetación, hidrología) tampoco aparece aquí aunque el dato exista.

3. **Catálogo de capas y vistas.** Cada capa tiene una o más **vistas**. Una **vista de relleno** pinta el valor de cada celda con una escala, fundido entre vecinas y sin casillas a la vista (D46); una **vista de contorno** dibuja líneas y etiquetas sobre el terreno.

   | Capa | Vistas (la primera es la de por defecto) | Tipo | Dueño del dato | Prioridad |
   |---|---|---|---|---|
   | **Agua** | Estado (Seco, Húmedo, Con agua, Inundado y tramos del cauce cortados) · Profundidad · Flujo (dirección y velocidad) · Humedad del suelo · Acuífero (nivel y estado por tramo) | Relleno | `agua/hidrologia` | MVP |
   | **Suelo** | Capa fértil (sí/no) · Sustrato (de la capa activa) · Materia orgánica `MO` · Salud (0–100) · `pH` · Humedad (la misma vista que en Agua) | Relleno | `mundo/suelo` | MVP |
   | **Zonas** | Zonas (contornos, etiquetas, tipos y subzonas) | Contorno | `produccion/zonas` | MVP |
   | **Vegetación** | Cobertura por celda · Herbácea (verde y seca) | Relleno | `ecologia/vegetacion` | Alpha |
   | **Cultivos** | Estado de la celda (vacía, fase de crecimiento, madura) · Vigor actual | Relleno | `agricultura/cultivos` | Alpha |
   | **Caminos** | Estado de los tramos (normal, en obra, cortado por el agua, intransitable ahora) | Contorno | `logistica/caminos` | Alpha |

   No hay capa de clima ni de microclima en el MVP (decisión del usuario, 2026-11-26). Si algún día la hay, sigue las mismas horas de la consulta de un sitio (`mundo/clima`, «Lo que aún no ha pasado no se enseña»): antes de `hora_muestra_minima` o `hora_muestra_maxima` muestra «sin datos aún», nunca el valor del día; y «por sitio» sería, como en la consulta, el valor de la celda de microclima de 8 m (ADR-0023 D1). Prioridad (decisión del usuario, 2026-11-30): MVP = agua, suelo y zonas, que son las que las especificaciones aprobadas piden para el MVP; Alpha = vegetación, cultivos y caminos, porque el mundo ya los enseña con claridad.

4. **Una sola vista de relleno a la vez; los contornos se suman.** Se puede tener activa **una** vista de relleno (de cualquier capa) y, además, las capas de contorno (Zonas, Caminos) que se quieran. Activar otra vista de relleno sustituye a la anterior; no hay mezcla de colores de dos vistas de relleno (se leería mal y, con daltonismo, peor). (decisión del usuario, 2026-11-30: una de relleno más los contornos que se quieran).

5. **Cómo se activan.** Con acciones con nombre, con tecla por defecto en `data/` (asignación de `interfaz/camara-y-controles`, regla 17) y con un botón en pantalla cada una (nada se alcanza solo con la tecla):
   - `capa_alternar_<capa>`: activa la capa en su vista de por defecto, o la apaga si ya estaba activa;
   - `capa_vista_siguiente` / `capa_vista_anterior`: cambia de vista dentro de la capa activa;
   - `capa_ninguna`: apaga la vista de relleno (los contornos se apagan uno a uno con su alternar);
   - un **selector de capas**: barra de botones con icono y texto (nombre de la capa), con la vista activa resaltada con un contorno y no solo con color.

   Las acciones declaran contexto («partida en curso, sin diálogo modal») y funcionan **con la partida en pausa y a cualquier velocidad** y **con o sin herramienta activa** (regla 6). Activar una capa no pausa ni cambia la velocidad.

6. **Capas y herramientas de trazado.** Con una herramienta abierta (caminos, canales, zonas, terraformación, edificios) la capa activa **sigue visible** debajo, y la vista previa de la herramienta se dibuja siempre por encima y manda sobre cualquier marca de la capa. Es lo que `interfaz/herramientas-de-trazado` pide como opcional («capa de pendiente o de agua mientras se traza»): aquí se resuelve con «las capas de este catálogo, sin una capa de pendiente propia» (decisión del usuario, 2026-11-30: sin capa de pendiente; la pendiente de cada tramo ya la da la herramienta de caminos). Al abrir la herramienta de zonas, el contorno de las zonas existentes se ve sin tener que activar la capa Zonas (lo pide la herramienta, no la capa). La herramienta de edificios hace lo mismo con los **contornos de las zonas urbanas** al abrirse, como la de zonas (extensión de trazado, regla 43; cambio admin 2026-11-30).

7. **Marcas.** Una capa **no dibuja marcas propias** de riesgo, de aviso ni de «aquí pasará algo». Las marcas de estado de los avisos (isla, «atrapado», «nadie llega») son de `interfaz/avisos` y siguen sus reglas, tengan o no capa activa. Las marcas de edición (nodos, cotas, celdas inválidas) solo existen con la herramienta abierta o con la obra en curso, y son de la herramienta o de la obra. Lo que sí dibujan las capas es **estado**: un tramo del cauce cortado o un camino intransitable ahora **ya lo están**, y se ven como tales en el mundo y en la capa (hidrología y caminos; sin aviso para el cauce cortado).

8. **Valor exacto al cursor.** Con una vista activa, al pasar el cursor por una celda un cuadro junto al cursor dice, **con texto y número con unidad**, el valor de la vista («Profundidad: 0,35 m», «`pH`: 6,8», «Fase: floración») y su clase de la leyenda. Ninguna vista depende solo del color (hidrología y suelo, Requisitos de interfaz). El cuadro es una lectura de la capa, no la **ficha de consulta de un sitio**: la ficha completa (velocidad relativa, clima de hoy, planta, etc.) es de `interfaz/herramientas-de-trazado` (regla 16, «consultar un sitio»), que sigue funcionando con la capa activa. Una pulsación en la capa **no** abre la ficha por sí sola (decisión del usuario, 2026-11-30: la ficha sigue siendo la acción «consultar un sitio»).

9. **Escala y clases.** Cada vista de relleno numérica usa una **escala absoluta y fija** (no relativa a lo que hay en pantalla: el mismo color significa lo mismo siempre y en cualquier zoom), repartida en **clases discretas** (`clases_por_vista` en `data/`, provisional 5) con límites con unidad. La vista de relleno categórica (Estado del agua, Sustrato, Estado del cultivo) usa una clase por categoría. Las clases discretas facilitan distinguirlas con daltonismo y dar la leyenda en texto. El valor exacto se lee siempre al cursor (regla 8).

10. **Leyenda.** Mientras hay una vista de relleno activa, una leyenda junto al selector (plegable, nunca tapa los controles de tiempo ni la lista de avisos) dice: nombre de la capa y de la vista, **unidad**, para cada clase su muestra (color **y patrón**), su rango escrito («0,05–0,30 m») y su nombre cuando es categórica; una entrada «Sin datos» y, en vistas diarias, la nota «Datos de hoy» (regla 13). Las capas de contorno tienen su propia leyenda de símbolos. Nada de la leyenda va solo en color.

11. **Accesibilidad y daltonismo.**
    - **Nunca solo color:** cada clase lleva además un **patrón** (trama de líneas, puntos o cuadros de densidad creciente, o un trazo de contorno distinto) y, en las vistas numéricas, el orden se refuerza con la luminosidad (de claro a oscuro, de poco a mucho). El patrón se puede apagar con una opción (decisión del usuario, 2026-11-30: patrón siempre activo por defecto).
    - **Paletas validadas para daltonismo:** las paletas de las vistas se comprueban con una simulación de protanopia, deuteranopia y tritanopia: dos clases contiguas deben distinguirse en las tres (diferencia de color mínima `delta_color_min_cvd`, valor que fija el ux-designer con captura y simulación). Las vistas numéricas usan escalas secuenciales de una sola gama de luminosidad creciente (no arcoíris); las categóricas, colores que difieren también en luminosidad.
    - **Paleta alternativa:** el juego trae una segunda paleta («alto contraste») y el jugador la elige en opciones (`partida/opciones-y-mods`, reglas 10, 11 y 12: paleta, patrón y reducir movimiento; cambio admin 2026-11-30). Sin ella, la paleta por defecto ya cumple lo anterior.
    - **Texto:** altura de letra de al menos `texto_min_px` píxeles lógicos (el mismo parámetro de `interfaz/avisos`) y contraste de texto WCAG 2.1 AA (4,5:1) en la leyenda y en el cuadro del cursor; todos los textos traducibles, también los que llevan números; el cuadro del cursor y la leyenda tienen un fondo propio para no depender del terreno de debajo.
    - **Sin destellos** de más de 3 por segundo y sin movimiento obligatorio: las flechas de flujo (regla 12) son estáticas en el MVP, y toda animación que se añada respeta la opción «reducir movimiento» de `partida/opciones-y-mods`.
    - **Teclado y mando:** toda acción con control en pantalla; el selector se recorre con foco; el cuadro del cursor sigue también el foco del teclado en una celda (cursor de teclado, `interfaz/camara-y-controles`).

12. **Vista Flujo.** Flechas sobre el terreno con agua en movimiento: la **dirección** es la del flujo; la **velocidad** se codifica con el **tamaño o la longitud** de la flecha en clases (y con el valor al cursor: «Flujo: del NO al SE, 0,4 m/s», con la dirección escrita y la flecha, nunca solo la flecha). La densidad de flechas se adapta al zoom (una por bloque de celdas, con la velocidad media), y el valor al cursor es siempre el de la celda. Sin agua en movimiento, no hay flecha (no se dibuja «flujo cero»). Las flechas son estáticas: se actualizan con cada paso publicado, no se animan. (decisión del usuario, 2026-11-30: flechas estáticas en el MVP).

13. **Frescura del dato.** Cada vista muestra lo último que su sistema ha publicado y declara en `data/` su **cadencia** (`diaria` o `paso`), que fija el dueño del dato. Las vistas de dato **diario** muestran «Datos de hoy»: suelo, vegetación, cultivos, **Agua/Estado** (hidrología evalúa los estados una vez al día con la foto del último paso del día) y **Humedad** (la calcula el paso diario). Las de **paso corto** (agua: profundidad y flujo, que mueve el reloj hidrológico) muestran «Ahora». *Acuífero* sigue la cadencia que publique hidrología (se anota en su vista). Por eso, un cauce que se corta a media jornada aparece en Profundidad y Flujo «Ahora» antes de que Estado lo marque «hoy»; no es una contradicción, es el dato de cada vista. La interpolación visual entre pasos es de presentación (ADR) y no cambia lo que dice el cuadro del cursor, que da siempre el valor publicado. Una capa no mezcla datos de distintas ediciones del paso en la misma vista (todo el relleno sale del mismo paso). **Refresco de la lámina de agua** (ADR-0010, P5; propagación admin 2026-12-01): las vistas de agua de paso corto (Profundidad y Flujo) y el cuadro del cursor sobre ellas leen la lámina a `capa_agua_refresco_hz` (provisional 2 Hz de reloj real), solo con la capa del agua activa; con la capa apagada no se lee la lámina. El valor mostrado es siempre el último publicado en el momento de la lectura.

14. **Sin datos y fuera de alcance.** Una celda sin dato de la vista (por ejemplo, **Sustrato bajo agua**, `MO` en roca desnuda, **Cultivos** fuera de una zona `cultivo`, **Acuífero** donde no hay tramo) se pinta con la clase «Sin datos» (patrón propio, neutro) y el cuadro del cursor dice por qué en una frase («Sin cultivo: fuera de una zona de cultivo»). No se inventa un valor ni se rellena por interpolación con el vecino.

15. **El agua no es una entidad.** Ninguna vista de Agua nombra, cuenta, mide ni lista **charcas, lagos, ríos o manantiales como objetos**: ni «el lago tiene X m³», ni «charca a punto de secarse», ni áreas de captación o cuencas con nombre. El agua es **un valor por celda** (profundidad, flujo, humedad) más **el estado del cauce y del acuífero por tramo**. Un **tramo** del cauce o del acuífero es una porción del mapa con un valor, sin nombre propio ni lista de tramos; el jugador lo lee pasando el cursor. El tramo cortado se enseña como un estado de la geometría del cauce (la vista Estado lo marca con su contorno y su patrón), nunca con un aviso.

16. **Las capas de contorno.** *Zonas*: contornos, etiquetas con el nombre y el tipo de cada zona y sus subzonas, con las celdas válidas e inválidas **solo mientras la herramienta de zonas está abierta o la obra está en curso**. Se abre y se cierra a voluntad; no es un aviso (`produccion/zonas`, Requisitos de interfaz). *Caminos*: dibuja cada tramo por su estado con color, patrón de trazo y texto al cursor («Cortado: agua 0,7 m sobre el tablero»), usando los estados de `logistica/caminos` (reglas 9 y 15) sin añadir vistas de uso (`uso` como fracción de `umbral_sendero` se queda en la ficha del tramo) (decisión del usuario, 2026-11-30: sin vista de uso del camino).

17. **Cultivos: estado y vigor, nada más.** La vista Estado pinta cada celda anual con una clase: Vacía, cada **fase** actual (emergencia, vegetativa, floración, llenado) y Madura. La vista Vigor pinta el vigor **actual** de la celda en clases. **No muestran**: rendimiento esperado, cosecha prevista, días hasta la cosecha, fin de la ventana de cosecha ni ningún indicador de «a tiempo / tarde» (serían predicciones; `agricultura/cultivos`, Requisitos de interfaz). El cuadro del cursor da cultivo, fase y vigor de hoy.

18. **Vegetación.** Cobertura por celda (0–100 %) y herbácea verde y seca (dos clases de estado, con su valor). No muestran viabilidad para plantar, ni especie «recomendada», ni edad o esperanza de vida, ni causa futura de muerte; la causa del estrés **de hoy** de una planta es de la consulta de un sitio (`ecologia/vegetacion`, regla 16 de la herramienta y regla 23). La viabilidad al plantar queda para las especificaciones que la pidan (`colonos/ciclo-de-vida`, `ecologia/reforestacion`) (decisión del usuario, 2026-11-30: sin vista de viabilidad en las capas).

19. **Agua: lecturas.** *Estado*: cada celda con su estado (Seco, Húmedo, Con agua, Inundado), con texto y patrón, y los tramos cortados marcados. *Profundidad*: lámina de agua visible en m. *Flujo*: regla 12. *Humedad*: humedad del suelo en % (misma vista que en Suelo). *Acuífero*: por **tramo**, el nivel actual y su estado, pintados en las celdas de superficie del tramo; **no** se muestra tendencia del nivel ni «cuánto durará». Ninguna vista muestra el nivel de crecida ordinaria, la orilla más `margen_inundacion_m` ni cuánto crece el río: el jugador lo descubre cuando lo ve (`agua/hidrologia`, regla 6, criterio del usuario).

20. **Suelo: lecturas.** *Capa fértil*: sí/no por celda. *Sustrato*: material de la capa activa (clase por material, con patrón). *`MO`*, *Salud (0–100)*, *`pH`*: escalas absolutas con clases. *Humedad*: alias de la de Agua, un solo dato de hidrología (decisión del usuario, 2026-11-30: una sola vista de humedad, accesible desde Agua y desde Suelo; la lámina de agua es la vista Profundidad). Sin acciones del jugador sobre el suelo desde la capa (las enmiendas las aplican los colonos al ejecutar el trabajo de las zonas) y sin aviso (`mundo/suelo`, regla 13). Ninguna vista sugiere qué enmienda o qué cultivo «conviene».

21. **Sin microgestión.** Las capas son una **consulta voluntaria**, no una obligación: ninguna decisión del juego exige abrir una capa (el mundo y los avisos bastan) y ninguna capa pide una acción («corrige esto»). Activar o cambiar de vista es un solo gesto.

22. **Datos y mods.** El catálogo de capas, vistas, clases, escalas, paletas y patrones vive en `data/`, con IDs estables de texto, validado al arrancar (todo valor de escala tiene su unidad y su clase; toda clase tiene un patrón y un texto traducible). Un mod de datos puede añadir una vista a una capa existente solo si el dato que lee lo publica ya un sistema; un mod de código puede añadir una capa por `TheGrass.ModApi` publicando valores por celda y su leyenda. Una capa de mod pasa las mismas reglas (2, 7, 11): un mod que declare una capa sin patrón o sin unidad no arranca (→ ADR).

23. **Panel del colono y lista de colonos.** Siguen siendo de este subsistema (decisión del usuario, 2026-11-26, confirmada el 2026-11-30; no se crea `interfaz/panel-del-colono`). Esta especificación es la de **las capas del mapa**: el panel y la lista son pantallas de datos de colonos, con sus propios requisitos (atributos, ciclo de vida, necesidades, ocio, trabajo, transporte), y **se especifican en esta misma carpeta**: ver `panel-del-colono.md` (cambio admin 2026-11-30; su regla 23 es el resumen de la colonia, en la cabecera de la lista). Los requisitos que cada sistema de colonos deja a «interfaz/capas-de-informacion» tienen allí su pantalla.

## Fórmulas

Las capas no calculan física; solo clasifican y agrupan lo publicado. Todo límite, tamaño y umbral viene de `data/`.

**F1. Clase de una celda (vista numérica).** Con límites ordenados `l_0 < l_1 < … < l_n` de la vista:

```
clase(v) = i   si l_i ≤ v < l_(i+1)
clase(v) = 0   si v < l_0          (rotulada «< l_0»)
clase(v) = n-1 si v ≥ l_n          (rotulada «≥ l_n»)
```

Una vista con `n` clases tiene `n+1` límites. El valor fuera del rango se satura en la clase extrema con su rótulo de desbordamiento; el cuadro del cursor da siempre el valor exacto. Una vista categórica no usa F1: una categoría, una clase.

**F2. Agrupación al alejar el zoom.** Para un bloque de `k × k` celdas (`k` sale del zoom y de `celdas_min_px_capa`, el tamaño mínimo en pantalla de una muestra de la capa):

```
bloque numérico:    v_bloque = media de las v de sus celdas con dato  → F1
bloque categórico:  clase más frecuente; en empate, la de menor índice de «orden de empate» de la vista
flecha de flujo:    dirección = la del vector suma de los flujos de las celdas del bloque
                    velocidad = media de las velocidades de las celdas con agua en movimiento
```

Un bloque sin ninguna celda con dato es «Sin datos». El orden de empate está en `data/` (determinista: ningún azar de la presentación). El cuadro del cursor da el valor de la **celda**, no del bloque, en cuanto el zoom lo permite; a un zoom que agrupa, dice «promedio de k×k celdas».

**F3. Distinción de clases con daltonismo (validación de la paleta, al arrancar y en CI).** Para cada vista, cada par de clases contiguas `(c_i, c_(i+1))` y cada simulación `s ∈ {protanopia, deuteranopia, tritanopia}`:

```
diferencia_color( simular(c_i, s), simular(c_(i+1), s) ) ≥ delta_color_min_cvd
```

Para las vistas categóricas se comprueba **cada par** de clases, no solo las contiguas. El método de la diferencia de color y el de la simulación se fijan en un ADR. Si falla, la paleta no pasa la validación (regla 22).

**F4. Contraste de texto.** `(L_claro + 0,05) / (L_oscuro + 0,05) ≥ 4,5` entre el texto de la leyenda o del cuadro del cursor y su fondo propio (WCAG 2.1 AA; `L` = luminancia relativa).

## Casos límite

1. **Vista de Agua con una crecida en curso:** muestra el estado actual de cada celda (Inundado y Con agua); no marca hasta dónde llegó antes ni hasta dónde llegará (regla 2).
2. **Tramo del cauce cortado por una presa o por falta de agua:** se ve cortado en Agua/Estado y en Caminos (si cruza un tramo de camino) sin aviso; el cuadro del cursor dice «Tramo del cauce cortado» (regla 15).
3. **Celda bajo un edificio, una pila o una obra:** el relleno de la capa se dibuja bajo el objeto, que sigue visible encima; el cuadro del cursor da el valor de la celda del terreno.
4. **Sustrato bajo agua profunda:** «Sin datos: bajo el agua» (regla 14); la vista Sustrato no «adivina» el fondo.
5. **Celda fuera de una zona `cultivo`:** en la capa Cultivos es «Sin datos»; no se ofrece el estado de un cultivo inexistente.
6. **Zoom lejano con una vista categórica:** F2 por clase más frecuente puede ocultar una celda aislada (por ejemplo, una celda Inundada entre celdas Secas); al acercar reaparece. El cuadro del cursor del bloque dice «promedio de k×k celdas» (F2).
7. **Dos vistas pedidas a la vez:** la última sustituye a la anterior (regla 4); el selector lo muestra con el contorno de la activa.
8. **Alternar con teclado una capa de contorno ya activa:** la apaga; `capa_ninguna` no apaga contornos (regla 5), para no esconder zonas sin querer.
9. **Capa activa y partida en pausa:** la capa se actualiza al reanudar y mientras tanto muestra el último paso; en pausa no hay paso nuevo. «Datos de hoy» dice qué día es (regla 13).
10. **Cargar una partida con la capa activa:** al cargar no hay capa activa (regla 1: es preferencia de sesión); el selector vuelve a «ninguna».
11. **Sin vista de relleno activa pero con contornos activos:** la leyenda enseña solo la de contornos.
12. **Mod que añade una vista numérica sin límites o con límites no ordenados:** el juego no arranca; el mensaje nombra el mod y la vista (regla 22).
13. **Luz de noche o con la luz fija:** las capas se dibujan con su luminosidad propia y siguen siendo legibles a cualquier hora del ciclo de luz (la luz no baja el contraste de la leyenda ni del patrón; `interfaz/ciclo-de-luz`).
14. **Opción «alto contraste» sin especificación de opciones:** se usa la paleta por defecto, que ya cumple F3 (regla 11).
15. **Cambio de zoom, de velocidad o de cámara con la capa activa:** no cambia lo que dice el cuadro del cursor; solo la agrupación (F2).
16. **Clima si se pidiera:** antes de la hora de muestra, «sin datos aún», nunca el valor del día (regla 3).

## Dependencias

| Sistema | Qué recibe la capa | Qué entrega la capa | Dueño |
|---|---|---|---|
| agua/hidrologia (aprobada) | Estado, profundidad, velocidad y dirección del flujo, humedad, estado y nivel del acuífero por tramo, tramos cortados con sus puntos de corte | Nada | Hidrología (el dato) |
| mundo/suelo (aprobada) | `MO`, `pH`, salud, humedad, capa fértil, sustrato de la capa activa, por celda | Nada | Suelo (el dato) |
| ecologia/vegetacion (aprobada) | Cobertura por celda, herbácea verde y seca | Nada | Vegetación (el dato) |
| agricultura/cultivos (aprobada) | Estado, fase y vigor de cada celda anual | Nada | Cultivos (el dato) |
| produccion/zonas (aprobada) | Contornos, etiquetas, tipos, subzonas | Nada | Zonas (el dato) |
| logistica/caminos (aprobada) | Estado de cada tramo (normal, en obra, cortado, intransitable) | Nada | Caminos (el dato) |
| mundo/clima (aprobada) | Nada en el MVP (sin capa de clima) | Nada | Clima |
| interfaz/camara-y-controles (aprobada) | Asignación de teclas y cursor de teclado | Las acciones de la regla 5 con su contexto y condición | Cámara: la asignación; aquí: las acciones |
| interfaz/herramientas-de-trazado (aprobada) | Orden de dibujo (la vista previa de la herramienta, encima) y la ficha de «consultar un sitio» | Nada | Herramientas |
| interfaz/avisos (aprobada) | Las marcas de estado de los avisos (se dibujan igual con o sin capa) | Nada | Avisos |
| interfaz/ciclo-de-luz (aprobada) | La capa se dibuja con luminosidad propia | Nada | Ciclo de luz |
| partida/opciones-y-mods (sin especificación) | Paleta «alto contraste», opción de patrón y «reducir movimiento» | Nada | Opciones |

Las capas **no escriben nada** en la simulación ni en el guardado (regla 1); toda su dependencia es de lectura.

## Parámetros (van a data/)

| Parámetro | Valor inicial | Rango seguro | Si es demasiado alto | Si es demasiado bajo | Usado en |
|---|---|---|---|---|---|
| `clases_por_vista` (por vista) | 5 (provisional) | 3–7 | Clases difíciles de distinguir con daltonismo | Se pierde precisión; el cursor la devuelve | Regla 9, F1 |
| `limites_clase` (por vista, con unidad) | Los fija cada vista con su dato (ux-designer + dueño del dato, con captura) | Ordenados y dentro del rango físico del dato | — | — | Regla 9, F1 |
| `opacidad_capa` | 0,6 (provisional) | 0,3–0,85 | Tapa el terreno y la vegetación | La capa no se lee | Requisitos visuales («Cómo se pinta») |
| `duracion_fundido_capa_s` | Lo fija el ux-designer con captura (provisional) | 0,1–0,5 | La capa tarda en leerse | Parece un destello (límite de 3 por segundo, regla 11) | Requisitos visuales |
| `cadencia` (por vista: `diaria` o `paso`) | La declara el dueño del dato | — | — | — | Regla 13 |
| `capa_agua_refresco_hz` | 2 (provisional) | 1–4 | La capa del agua parpadea y cuesta más lecturas | La lámina mostrada se queda atrás | Regla 13 (ADR-0010, P5) |
| `celdas_min_px_capa` | Lo fija el ux-designer con captura | — | Agrupa demasiado pronto | Cuadros ilegibles | F2 |
| `delta_color_min_cvd` | Lo fija el ux-designer con captura y simulación | — | Paleta imposible | Clases que se confunden | F3, regla 11 |
| `texto_min_px` | El de `interfaz/avisos` (un solo dueño) | — | — | El texto no se lee | Regla 11 |
| `contraste_texto_min` | 4,5 (WCAG 2.1 AA; constante universal) | — | — | — | F4 |
| Teclas por defecto de las acciones de capas | Las fija `interfaz/camara-y-controles` en `data/` | — | — | — | Regla 5 |
| `orden_empate` (por vista categórica) | Orden de severidad o de la leyenda | — | — | — | F2 |
| Textos, iconos, patrones y paletas de cada vista | `data/` con claves de traducción | — | — | — | Reglas 10, 11 |

## Requisitos visuales y sonoros

- **Cómo se pinta:** el relleno se dibuja **sobre el terreno** con `opacidad_capa`, de modo que el relieve y la sombra del terreno se siguen leyendo; los edificios, las pilas, los caminos y los colonos se dibujan **encima** del relleno. Los contornos (zonas, caminos) se dibujan con un trazo de ancho y patrón propios, legibles sobre cualquier relleno.
- **Nunca casillas** (D37, D46; 2026-12-13): el relleno de todas las capas va fundido, sin bordes de celda ni de bloque a la vista, también al agrupar (F2) y donde empieza «Sin datos»; los contornos de zonas siguen la forma dibujada (D45). El cuadro del cursor sigue dando el valor exacto de la celda. Fundir es solo presentación: no cambia los datos ni se publica un valor interpolado (regla 14).
- **Una escala por vista, la misma siempre:** la paleta de una vista no cambia con la hora del día ni con el zoom (regla 9, caso límite 13).
- **Patrones:** cada clase tiene su patrón (regla 11); los patrones escalan con el zoom para no convertirse en ruido a distancia y se agrupan con F2.
- **Flechas de flujo:** estáticas, con cabeza y cola claras (regla 12); mismo color de contorno que el de la vista Flujo en su paleta.
- **Cuadro del cursor y leyenda:** fondo propio con contraste (F4); se recolocan para no salirse de la pantalla; el cuadro no tapa la celda que se consulta.
- **Transición al activar o cambiar de vista:** un fundido corto (`duracion_fundido_capa_s`, en `data/`, provisional) que se omite con «reducir movimiento»; sin destellos.
- **Rendimiento visual:** el relleno sale de **texturas de datos** por celda (una por vista activa), actualizadas por paso publicado, y las flechas y etiquetas se instancian por bloques (→ ADR). Una capa apagada no cuesta nada.
- **Sonido:** ninguno propio. Activar o cambiar una capa puede llevar el clic de interfaz de `interfaz/camara-y-controles` (no es una señal: el sonido nunca es la única señal).

## Requisitos de interfaz

- **Selector de capas:** barra con un botón por capa (icono y texto), la capa activa y su vista con contorno; un control para cambiar de vista; el botón «ninguna». Se coloca en un borde sin tapar los controles de tiempo ni la lista de avisos.
- **Leyenda plegable** (regla 10) y **cuadro del cursor** (regla 8).
- **Acciones con nombre** (regla 5), con contexto y condición, para añadirlas a la asignación de `interfaz/camara-y-controles` (que ya pide que las capas las declaren).
- **Ayuda:** cada control muestra su acción y su tecla al pasar el cursor (como los demás controles de interfaz).
- **Sin avisos propios y sin marcas propias** (reglas 2 y 7).
- **Sin panel global de capas ni de datos del mundo:** no existe «estadísticas de agua» ni «resumen del suelo»; sería agregar lo que la regla 15 prohíbe como entidad. El resumen de la colonia (comida, leña, consumo de ayer) no es de necesidades como panel aparte: lo muestra la cabecera de la lista de colonos (`panel-del-colono.md`, regla 23), que solo cuenta colonos y existencias ya publicados.

📌 Interfaz: esta especificación **es** la de las capas; la paleta de alto contraste, la opción de patrón y «reducir movimiento» están decididas en `partida/opciones-y-mods` (reglas 10, 11 y 12).

## Referencias cruzadas

| Especificación | Qué se usa | Sección |
|---|---|---|
| agua/hidrologia | Estados de celda, tramo cortado, acuífero por tramo, sin crecida ordinaria ni avisos de masas de agua | Estados; reglas 6 y 14; Requisitos de interfaz |
| mundo/suelo | Datos de la capa de suelo y consulta; sin avisos | Requisitos de interfaz; regla 13 |
| ecologia/vegetacion | Capa de cobertura; consulta; sin avisos | Requisitos de interfaz; reglas 16, 23 |
| agricultura/cultivos | Capa «cultivos»: estado, fase, vigor; qué no muestra | Estados; Requisitos de interfaz |
| produccion/zonas | Capa de zonas; no es un aviso | Requisitos de interfaz |
| logistica/caminos | Estados de tramo; «cortado»; consulta de un tramo | Reglas 9 y 15; Requisitos de interfaz |
| mundo/clima | Sin capa en el MVP; horas de muestra | Requisitos de interfaz |
| interfaz/avisos | Accesibilidad (texto, contraste, destellos); marcas de avisos | Requisitos de interfaz |
| interfaz/herramientas-de-trazado | Consulta de un sitio; vista previa por encima de la capa | Regla 16; Requisitos de interfaz |
| interfaz/camara-y-controles | Asignación de acciones; cursor de teclado | Reglas 11 y 17 |
| interfaz/capas-de-informacion/panel-del-colono.md | Panel del colono, lista y resumen de la colonia (regla 23) | Regla 23; Requisitos de interfaz |
| partida/opciones-y-mods | Paleta de alto contraste, patrón y reducir movimiento | Reglas 10, 11 y 12 |
| interfaz/ciclo-de-luz | Luminosidad propia de la capa | Requisitos visuales |
| Borrador: `docs/00-vision/borradores/water.md` (B: water, «Overlay hídrico») | Origen de la capa hídrica | — |

## Pendiente de arquitectura (→ ADR)

- Cómo `src/Game` consulta a la simulación el estado por celda y por tramo sin copiar la rejilla entera cada fotograma (contrato de lectura publicado por cada sistema).
- Textura de datos por vista, resolución y agrupación F2 en GPU o en CPU; instanciación de flechas y etiquetas por bloques.
- **Fundido sin casillas** (D46): cómo se funden valores, categorías y patrones entre celdas sin inventar clases intermedias que se confundan con las de la leyenda. Sin decidir.
- Método de la simulación de daltonismo y de la diferencia de color (F3), y dónde se valida (arranque y CI).
- Esquema de datos de capas, vistas, clases, paletas, patrones y leyendas, y cómo un mod de datos o de código por `TheGrass.ModApi` publica una capa.
- Coste con vistas diarias frente a vistas de paso corto (regla 13) y a los saltos de velocidad.

## Propuestas a especificaciones aprobadas (no se editan aquí; las lleva la sesión principal)

Estado al 2026-11-30 (cambio admin): 1, 2, 4 y 5 **aplicadas**; la 3 sigue pendiente (sin especificación) y la 6 es de la principal. La cadencia del Acuífero (`diaria`) ya la declara hidrología.

1. **[APLICADA] `interfaz/camara-y-controles`:** añadir a su asignación por defecto las acciones de la regla 5 (`capa_alternar_<capa>`, `capa_vista_siguiente`, `capa_vista_anterior`, `capa_ninguna`).
2. **[APLICADA] `interfaz/herramientas-de-trazado`:** su «capa de pendiente o de agua mientras se traza» queda resuelta como «las capas del catálogo, sin capa de pendiente» (regla 6), salvo que el usuario cambie la decisión de la regla 6 (resuelta el 2026-11-30: sin capa de pendiente). Además, su tabla de dependencias (fila «Capas», «Sin capa») pasa a «las capas del catálogo bajo la herramienta».
3. **[APLICADA] `partida/opciones-y-mods`:** paleta «alto contraste», opción de patrón y «reducir movimiento»: reglas 10, 11 y 12 de ese subsistema (cambio admin 2026-11-30).
4. **[APLICADA] `interfaz/ciclo-de-luz`:** en su regla 10 (legibilidad de noche, por capas) añadir las capas de información: el relleno, la leyenda y el cuadro del cursor se dibujan con luminosidad propia, sin sombreado de la luz del día (caso límite 13 de esta especificación).
5. **[APLICADA] `interfaz/avisos`:** anotar que `texto_min_px` se comparte con capas (su dueño sigue siendo avisos).
6. **Índices (principal):** README de este subsistema (la descripción habla de «cuencas», que `agua/hidrologia` eliminó con D37, no recoge cultivos ni caminos y debe decir que el panel del colono y la lista de colonos se especifican en esta carpeta, pendientes) y `mapa-de-sistemas.md`.

## Decisiones del usuario (2026-11-30)

Aceptadas las recomendadas 1–8, 10 y 11; la 9 cambia por decisión suya. Ya integradas en las reglas:

1. **Preferencia de sesión (regla 1):** la capa activa no se guarda en la partida.
2. **Prioridades (regla 3):** MVP = agua, suelo, zonas; Alpha = vegetación, cultivos, caminos.
3. **Combinación (regla 4):** una vista de relleno a la vez más los contornos que se quieran.
4. **Pendiente mientras se traza (regla 6):** sin capa de pendiente propia.
5. **Cursor y ficha (regla 8):** el cuadro del cursor es una lectura; la ficha sigue siendo «consultar un sitio».
6. **Patrón (regla 11):** siempre activo por defecto.
7. **Uso de los caminos (regla 16):** sin vista de uso.
8. **Viabilidad de plantar (regla 18):** sin vista en las capas.
9. **Panel del colono y lista (regla 23):** siguen en esta carpeta, sin `interfaz/panel-del-colono`; escritos en `panel-del-colono.md`.
10. **Humedad (reglas 3, 19, 20):** una sola vista de humedad, accesible desde Agua y desde Suelo.
11. **Flechas estáticas (regla 12):** sin animación en el MVP.

## Preguntas abiertas

1. ~~¿La D37 alcanza a las capas de información?~~ Cerrada el 2026-12-13 (D46, decisión del usuario, opción b, contra la recomendada): las capas también van fundidas, nunca casillas.
