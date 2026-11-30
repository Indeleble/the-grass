---
titulo: Pruebas — Herramientas de trazado, extensión (acequias, zonas y edificios)
sistema: interfaz/herramientas-de-trazado
estado: borrador
fecha: 2026-11-30
relacionados:
  - docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md
  - docs/10-sistemas/agua/obras-hidraulicas/pruebas.md
  - docs/10-sistemas/produccion/zonas/pruebas.md
  - docs/10-sistemas/construccion/edificios/pruebas.md
---

# Pruebas — Herramientas de trazado, extensión

Cubren `extension.md`. Las reglas de construcción se prueban en las pruebas de `agua/obras-hidraulicas`, `produccion/zonas` y `construccion/edificios`; aquí se prueba que la herramienta declara sus acciones, muestra las reglas, las respeta y envía los comandos correctos. Valen los criterios de `pruebas.md` (base) para lo común (plano, deshacer, cola, cambio de herramienta) cuando se repiten con las herramientas nuevas: CE-01 los parametriza.

- **Automático:** lógica de la herramienta (estado, historial, imán, modelo de vista, comandos enviados) y consulta de vista previa. Motivos y estados por código y parámetros, no por texto traducido.
- **Proyección, consulta y obras:** como en la base (proyección falsa, puerto de consulta falso, doble de test del puerto de obras).
- **Captura:** lo puramente visual, revisado por el usuario con «qué se mira».
- **Valores:** salvo que se diga otra cosa, los valores iniciales de `data/` de la base y de obras hidráulicas (celda de 2 m, `pendiente_trazado_defecto` 0,003, `profundidad_acequia_m` 0,3, `profundidad_max_acequia_m` 1,2, `ancho_acequia_m` 0,5 y 1), sobre terreno llano de grava a 100,00 m, sin agua ni plantas. Las fronteras se comprueban con `tolerancia_geometrica_m` (0,001) o 0,01 m.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre | Tipo |
|----|--------------------------------|-------|------|
| **Comunes** | | | |
| CE-01 | GIVEN cada herramienta nueva (acequias, zonas, edificios) con un plano de dos elementos WHEN se repiten CA-01 (0 comandos y mismo hash), CA-03 (cambiar de herramienta y volver), CA-03e (planos solo visibles con herramienta abierta), CA-04 (guardar con planos pendientes) y CA-05 (autoguardado) THEN se cumplen igual | Regla 27 | automático (parametrizado) |
| CE-02 | GIVEN el selector WHEN se abre la lista THEN hay 5 herramientas (caminos, terreno, acequias, zonas, edificios) y la que tiene plano pendiente lleva la marca; con planos pendientes en tres, las tres | Regla 27 | automático |
| CE-03 | GIVEN la tabla de acciones de la regla 28 WHEN se consulta la lista de acciones de cada herramienta THEN cada acción tiene contexto y condición, y las no aplicables se ven desactivadas con su motivo | Reglas 2 y 28 | automático |
| CE-04 | GIVEN cada herramienta nueva WHEN se arma un gesto (rectángulo, shaduf, asignar) y se pulsa clic derecho o Esc THEN el gesto se cancela y el plano no cambia; el clic derecho no deshace puntos ni sale | Regla 2b–2c de la base | automático (parametrizado) |
| CE-05 | GIVEN un plano de acequias o de zonas WHEN se confirma sin problemas THEN se envía 1 comando; un plano de edificios con 3 edificios envía 3 comandos con el mismo número de paso | Regla 27 | automático |
| CE-06 | GIVEN un plano de edificios con 3 comandos WHEN la simulación rechaza el segundo al aplicarse THEN vuelve solo ese edificio al plano de la herramienta como un solo paso de deshacer, con el problema marcado, y los otros dos siguen aplicados | Regla 27; base, regla 8 | automático |
| CE-07 | GIVEN un plano de acequias con una cara que pasa a ser no construible (aparece un camino) mientras se dibuja WHEN se pulsa confirmar THEN no se envía y la vista va a la diferencia | Regla 4 de la base; casos límite | automático |
| CE-08 | GIVEN un plano con avisos que dependen del agua de hoy o de las existencias (tramo bajo agua, material insuficiente) WHEN cambian entre ver y confirmar THEN el plano se confirma sin diferencia estructural | Regla 27 | automático |
| CE-09 | GIVEN un dato de hoy (lámina de la toma, nivel del acuífero, profundidad del agua en una celda) WHEN cambia THEN la vista se recalcula, la clase de ninguna parte cambia y no aparece ningún aviso | Regla 29 | automático |
| CE-10 | GIVEN el imán activo WHEN el cursor está a menos de `distancia_iman_px` de una cara de acequia, de la celda de descarga de un shaduf, o del borde de una zona, un edificio o un camino THEN se muestra el anillo y el anuncio; con el imán suspendido, no | Regla 30 | automático |
| CE-11 | GIVEN el CA de la base sobre «mantener o arrastrar» WHEN se arma un rectángulo de zona o de edificio con dos clics THEN el resultado es igual al del arrastre | Regla 28 | automático |
| **Acequias: trazado y perfil** | | | |
| CE-12 | GIVEN terreno llano a 100,00 m, dos puntos a 20 m y pendiente por defecto WHEN se traza THEN hay 10 caras, la solera baja 0,006 m por cara, la profundidad va de 0,300 a 0,354 m y el volumen mostrado es 3,3 m³ (± 0,05) | Regla 32; F1 de obras | automático |
| CE-13 | GIVEN el CE-12 con pendiente 0 WHEN se muestra el perfil THEN la solera es plana a 99,70 m y la profundidad es 0,300 m en todas las caras | Regla 32 | automático |
| CE-14 | GIVEN el campo de pendiente WHEN se escribe 0,05, 0,051 y «abc» THEN 0,05 se aplica; 0,051 y «abc» se rechazan con un mensaje y el campo conserva el foco | Regla 32; requisitos de interfaz de la base | automático |
| CE-15 | GIVEN el campo de pendiente WHEN se sube un paso desde 0,003 THEN pasa a 0,004 (`paso_pendiente_trazado_m_por_m` = 0,001); con el paso en 0,0001 pasa a 0,0031 | Parámetros | automático |
| CE-16 | GIVEN un trazo de 3 caras cuyo terreno sube 0,5 m por cara a partir de 100,00 m WHEN se muestra el perfil THEN la profundidad de la cara 1 es 0,806 m y la de la 2 es 1,312 m, y la solera no sube en ninguna | Regla 32; F1 | automático |
| CE-17 | GIVEN el CE-16 con el terreno de la cara 2 a 100,888 m y a 100,889 m WHEN se valida THEN con 100,888 (profundidad 1,200) es «construible»; con 100,889 (1,201) es «no construible» con el motivo `profundidad_max_acequia` | Tabla de causas; obras, regla 3 | automático |
| CE-18 | GIVEN un trazo con la solera de su tercer punto fijada por el jugador 0,10 m **por encima** de la del punto anterior WHEN se valida THEN esa parte es «ajustada» con el motivo `solera_no_sube`, la silueta original discontinua y la solera del punto anterior | Regla 32 | automático + captura (qué se mira: la silueta y su etiqueta) |
| CE-19 | GIVEN un trazo con un punto seleccionado WHEN se usa el cuentagotas sobre un punto con agua THEN toma el lecho por defecto y muestra la superficie; con el modificador toma la superficie etiquetada «superficie del agua, hoy» | Regla 32; base, caso límite del cuentagotas | automático |
| CE-20 | GIVEN un trazo A→B WHEN se invierte el sentido THEN la solera se recalcula desde B, la flecha apunta a A, y el volumen mostrado es el de F1 con B como arranque | Regla 32 | automático |
| CE-21 | GIVEN un trazo de un solo punto o con los dos puntos en la misma celda WHEN se termina THEN se descarta sin preguntar | Casos límite | automático |
| CE-22 | GIVEN un trazo que arranca sobre una cara de acequia existente WHEN se valida THEN es una rama con un nodo de unión; si usa una cara que ya tiene canal, esa parte es `cara_con_canal` y no construible | Regla 32; obras, casos límite 14 | automático |
| CE-23 | GIVEN dos acequias del mismo plano que se cruzan en una celda sin compartir cara WHEN se valida THEN es válido, con un nodo de unión; si comparten una cara, la segunda es `cara_con_canal` | Casos límite | automático |
| CE-24 | GIVEN un trazo sobre una celda con edificio, con camino de tierra o con otra obra hidráulica WHEN se valida THEN esa cara es `cara_ocupada` y no construible; sobre un camino con pasarela es construible | Regla 32; obras, reglas 3 y 10 | automático |
| CE-25 | GIVEN un trazo que cruza un río (lámina visible) WHEN se valida THEN es construible, el perfil muestra la lámina como dato, no hay aviso de crecida ni de «el agua no entrará»; las caras con agua visible llevan el aviso `tramo_bajo_agua` | Reglas 29 y 32; casos límite | automático |
| CE-26 | GIVEN un trazo con la solera por encima del agua de arranque WHEN se valida THEN es construible y sin ningún aviso | Casos límite (obras, caso 1) | automático |
| CE-27 | GIVEN un trazo que cruza un muro de terraformación con la solera 0,2 m por debajo de su coronación WHEN se valida THEN es construible con el dato «conducto bajo el muro»; con la solera sobre la coronación es `conducto_no_admitido`; y con el solver sin soporte (doble de test) también | Tabla de causas; obras, regla 13 | automático |
| CE-28 | GIVEN una cara cuyas dos celdas están a 100,00 y 100,20 m WHEN se dibuja THEN solo la de 100,00 m lleva el patrón de «ocupada»; con las dos a 100,00 m, la de menor índice | Regla 36; obras, regla 3 (N1) | automático + captura (qué se mira: una sola celda marcada) |
| CE-29 | GIVEN la herramienta de acequias abierta WHEN se traza una acequia de 0,5 m y otra de 1 m THEN junto a cada una se ve la banda de `alcance_humedad_lateral_m` (2 m con los valores por defecto) a cada lado, con su texto; al salir de la herramienta o terminar no queda ninguna marca | Regla 36; riego, regla 9 | automático + captura (qué se mira: la banda y su texto, y su ausencia fuera de la herramienta) |
| CE-30 | GIVEN un trazo con una acequia de campo WHEN se compara el perfil mostrado con el de F1 de obras hidráulicas con 10 valores aleatorios fijos THEN coinciden a 0,001 m (la herramienta no duplica F1) | Regla 32 | automático |
| CE-31 | GIVEN un trazo con volumen excavado WHEN se mira el plano THEN hay una línea al acopio junto al tramo y el resumen suma el volumen | Regla 32 | automático + captura |
| **Compuertas, pozos y shadufs** | | | |
| CE-32 | GIVEN una acequia construida WHEN se hace clic con Compuerta sobre una de sus caras THEN el plano tiene una compuerta en esa cara, abierta; un segundo clic sobre la misma cara se rechaza con «la cara ya tiene compuerta»; un clic sobre una cara sin canal, con «aquí no hay acequia» | Regla 33 | automático |
| CE-33 | GIVEN una acequia del plano (sin confirmar) WHEN se coloca una compuerta sobre ella y se confirma THEN se envía 1 comando con la acequia y la compuerta; si se descarta la acequia, la compuerta se descarta con ella | Regla 33 | automático |
| CE-34 | GIVEN una compuerta en el plano WHEN se mira la herramienta THEN no hay control para cambiar su apertura; la ficha de la compuerta (sin herramienta) ofrece las tres | Regla 33 | automático |
| CE-35 | GIVEN la subherramienta Pozo WHEN se hace clic sobre una celda con edificio, con camino de tierra, con acopio, con otra obra hidráulica o con un encargo sin terminar THEN el clic se rechaza con su causa; sobre una celda libre se coloca el pozo | Regla 34 | automático (parametrizado) |
| CE-36 | GIVEN un pozo colocado WHEN se mira el resumen THEN muestra `profundidad_pozo_m` (6 m), material y trabajo por tramo, y el tramo de acuífero con su nivel V/V_max de hoy como dato; con V/V_max bajo `nivel_pozo_seco_frac` la clase del pozo sigue siendo la misma y no hay aviso | Regla 34; regla 29 | automático |
| CE-37 | GIVEN un pozo en una celda sin acuífero propio WHEN se mira el resumen THEN dice el tramo del cauce más cercano al que se asignará | Regla 34; obras, casos límite 10 | automático |
| CE-38 | GIVEN la subherramienta Shaduf WHEN se hace un clic (toma) y otro sobre una celda a 2 celdas de distancia THEN el segundo clic se rechaza con «toma y descarga deben ser vecinas»; sobre una celda 4-vecina se coloca | Regla 35 (decisión aplicada) | automático |
| CE-39 | GIVEN un shaduf con la toma de 0,10 m de lámina y la descarga a una altura h de 2,5 m (`altura_max_shaduf_m` = 2,5) WHEN se mira THEN h se muestra como dato y la clase es construible; con h de 2,51 m y con la toma sin lámina, la clase es la misma y no hay aviso | Regla 35 | automático |
| CE-40 | GIVEN la descarga de un shaduf colocada en la celda de arranque de una acequia WHEN se mira el plano THEN lo resalta «descarga en el arranque de la acequia X» | Regla 35 | automático |
| CE-41 | GIVEN un clic de toma armado WHEN se cambia de subherramienta THEN el gesto se cancela y no queda toma en el plano | Regla 35; regla 2c de la base | automático |
| **Zonas** | | | |
| CE-42 | GIVEN la subherramienta Zona urbana WHEN se dibuja un rectángulo de 3 × 3 celdas sobre suelo libre THEN la zona tiene 9 celdas, es construible y el resumen muestra 36 m² (celda de 2 m); confirmar no envía coste ni material | Reglas 37 y 39; zonas, regla 1 | automático |
| CE-43 | GIVEN la forma polígono WHEN se dibuja un triángulo con un vértice en una celda THEN las celdas son las que tienen el centro dentro; una forma sin ninguna celda se descarta sin preguntar | E1; regla 37 | automático |
| CE-44 | GIVEN una zona dibujada con dos celdas que solo se tocan en diagonal WHEN se valida THEN la zona es `zona_no_contigua` y no construible; con un lado compartido, construible | Regla 38; zonas, regla 1 (D4) | automático |
| CE-45 | GIVEN una zona urbana existente WHEN se delimita otra con una celda de la primera THEN esa celda se marca `celda_de_otra_zona` con su causa, la parte es no construible y las celdas no se recortan | Regla 38 | automático + captura |
| CE-46 | GIVEN una zona de tala y otra de tala nueva que solapa una celda WHEN se valida THEN `celda_de_otra_zona`; una zona de explotación sobre una zona urbana es válida (otra capa) | Regla 38; zonas, regla 14 | automático |
| CE-47 | GIVEN el Bosque de difuntos WHEN se dibuja sobre una celda de una zona urbana, una de explotación u otro Bosque THEN `celda_de_otra_zona` en cada caso; en suelo libre es válido | Regla 38; zonas, regla 17 | automático (parametrizado) |
| CE-48 | GIVEN una zona con una subzona y un edificio WHEN se reduce quitando celdas de cada una THEN `celda_con_contenido` con la lista de celdas; quitando celdas libres es válido | Regla 38; zonas, regla 4 | automático |
| CE-49 | GIVEN una zona de 1 celda WHEN se reduce a 0 THEN `zona_vacia`: se rechaza y se ofrece «borrar» | Regla 38 (D7) | automático |
| CE-50 | GIVEN una zona con una subzona WHEN se mira la acción «borrar zona» THEN está desactivada con el motivo «contiene 1 subzona»; WHEN se usa «retirar todo el contenido» THEN se envía 1 comando de retirada por subzona y la zona sigue sin poder borrarse hasta que termine | Regla 38; zonas, regla 4 | automático |
| CE-51 | GIVEN una zona con un edificio WHEN se mira «borrar» THEN está desactivada con «contiene 1 edificio» y «retirar todo el contenido» no lo retira | Regla 38; zonas, regla 4 | automático |
| CE-52 | GIVEN una zona reducida a dos trozos no contiguos WHEN se valida THEN es válida (la contigüidad se exige solo al delimitar o ampliar) | Casos límite; zonas, regla 1 | automático |
| CE-53 | GIVEN un tipo de subzona con `superficie_minima_m2` de 4 WHEN se delimitan 3 m² y 4 m² (en celdas de 1 m) THEN el primero es `superficie_minima`, el segundo es válido; al reducir después a 3 m², válido | Regla 38; zonas, regla 3 (D8) | automático |
| CE-54 | GIVEN una subzona con una celda con edificio, otra fuera de su zona y otra de otra subzona WHEN se valida THEN se marcan `subzona_sobre_edificio`, `subzona_fuera` y `subzona_solapa` cada una con su celda | Regla 38 | automático |
| CE-55 | GIVEN una subzona de almacenamiento sobre una celda que el tipo no admite WHEN se valida THEN la causa es el código del tipo con su celda (no una causa de zonas) | Regla 38; zonas, regla 5 | automático |
| CE-56 | GIVEN una zona sobre un río, un camino, una pendiente o con plantas WHEN se valida THEN es construible y sin ningún aviso | Regla 38 («sin causa física») | automático |
| CE-57 | GIVEN una zona de explotación con una celda bajo un edificio, otra bajo un pozo y otra en la celda baja de una cara de acequia WHEN se mira THEN las tres llevan el patrón «no cuenta ahora» sin icono de prohibido, y el resumen descuenta sus m² | Regla 38; zonas, regla 14 | automático + captura |
| CE-58 | GIVEN una zona de explotación seleccionada WHEN se activa «asignar a edificio» y se hace clic en un edificio de trabajadores de dominio compatible THEN la asignación entra en el plano; en uno incompatible, el clic se rechaza con el motivo `asignacion_incompatible`; sobre el campamento es válido | Regla 40; zonas, regla 15 | automático |
| CE-59 | GIVEN la ficha del campamento WHEN se pulsa «crear zona» THEN se abre la herramienta con la subherramienta de explotación, la asignación puesta y 3 tipos (`tala`, `recoleccion`, `cultivo`); no se crea nada hasta confirmar | Regla 40; zonas, regla 16 | automático |
| CE-60 | GIVEN una zona urbana con 4 trabajadores genéricos y 1 asignación de zona de explotación WHEN se cambia su tipo a otro dominio THEN la parte es «construible con aviso» con N = 4 y M = 1 en el motivo; confirmar los envía | Regla 38; zonas, regla 2 | automático |
| CE-61 | GIVEN una zona seleccionada WHEN se cambia el nombre o la etiqueta THEN la parte es construible sin ningún motivo y se emite un comando | Regla 37; zonas, regla 4 | automático |
| CE-62 | GIVEN un plano de zonas WHEN se mira la acción «cancelar el último plano confirmado» THEN está desactivada con «las zonas no tienen obra» | Regla 42 | automático |
| CE-63 | GIVEN un plano de zonas confirmado en pausa WHEN se mira el mundo con una herramienta abierta y con la capa de zonas THEN se ve la marca «en cola»; sin herramienta ni capa, no se ve nada; al reanudar se aplica en el primer paso y la marca desaparece | Regla 42 | automático + captura |
| CE-64 | GIVEN dos zonas urbanas confirmadas en el mismo paso que quieren la misma celda WHEN se aplican THEN gana la primera en el orden y la segunda vuelve como plano con `celda_de_otra_zona` | Regla 42; zonas, regla 11 | automático |
| CE-65 | GIVEN la herramienta de zonas WHEN se abre sin la capa Zonas activa THEN se ven los contornos y etiquetas de las zonas existentes; al salir desaparecen y, sin capa, no queda ninguno | Regla 43; capas, regla 6 | automático + captura |
| CE-66 | GIVEN una zona existente y la herramienta abierta WHEN se hace clic dentro de la zona sin gesto armado THEN se abre su panel; con un trazo en curso, el clic dibuja | Regla 43; zonas, regla 12 | automático |
| CE-67 | GIVEN cada tipo de zona, de explotación, de subzona y el Bosque WHEN se mira su representación THEN cada uno tiene color, patrón y texto distintos y se diferencian en escala de grises | Requisitos visuales | automático + captura |
| **Edificios** | | | |
| CE-68 | GIVEN la herramienta de edificios WHEN se abre la paleta THEN muestra los tipos de `data/` ordenados por la etiqueta de la zona; un tipo añadido por un mod de datos aparece sin cambiar código | Regla 44 | automático |
| CE-69 | GIVEN un tipo con `lado_min_m` de 3 m y `lado_max_m` de 12 m WHEN se dibujan rectángulos de 3 m y 2,99 m, y de 12 m y 12,01 m de lado THEN 3 y 12 son construibles; 2,99 y 12,01 son `medida_tipo` y no construibles | Regla 44; edificios, regla 3 (decisión 7) | automático |
| CE-70 | GIVEN un tipo con `superficie_min_m2` de 9 WHEN se dibujan 9 y 8 m² THEN el primero es construible; el segundo, `medida_tipo` | Regla 44 | automático |
| CE-71 | GIVEN un rectángulo dibujado WHEN se escriben las medidas en celdas THEN el rectángulo se redimensiona y la vista previa se recalcula; una medida no numérica se rechaza con mensaje | Regla 44 | automático |
| CE-72 | GIVEN la planta rectangular WHEN se intenta dibujar una forma en L o girar el rectángulo THEN no hay acción para ello | Regla 44; edificios, MVP | automático |
| CE-73 | GIVEN un rectángulo dibujado WHEN se hace un clic en un borde THEN la puerta queda en ese borde y el cursor dice que no se podrá reorientar; sin clic, la del tipo; ningún control reorienta una puerta ya colocada | Regla 44; edificios, decisión 9 b | automático |
| CE-74 | GIVEN una huella totalmente dentro de una zona urbana WHEN se valida THEN es construible; con una celda fuera, a caballo de dos zonas o sobre suelo sin zona, `huella_fuera_de_zona` con la celda | Reglas 44–45; zonas, regla 6 | automático (parametrizado) |
| CE-75 | GIVEN una huella sobre una subzona, un almacenamiento, un acopio, un encargo sin terminar, otro edificio, un camino, una pasarela bajo su tablero, un muro o una pared de roca WHEN se valida THEN `huella_ocupada` con la causa de cada una (9 casos) | Regla 45; edificios, regla 3 | automático (parametrizado) |
| CE-76 | GIVEN `desnivel_max_huella_m` de 1,0 m WHEN la huella tiene 1,00 y 1,01 m de desnivel THEN 1,00 es construible y 1,01 es `desnivel_huella`; el resumen muestra desnivel y volumen del zócalo | Regla 45; edificios, regla 4 y F3 | automático |
| CE-77 | GIVEN una huella en la que hay agua visible, o que está sobre el cauce del río WHEN se valida THEN es construible, sin ninguna causa ni aviso de agua | Regla 45; edificios, regla 3 | automático |
| CE-78 | GIVEN una huella con 3 plantas y 2 montones WHEN se mira THEN el resumen cuenta 3 plantas y 2 montones y se señalan en el mundo; la clase es construible y no hay aviso | Regla 45 | automático + captura (qué se mira: plantas y montones señalados como en terraformación) |
| CE-79 | GIVEN un edificio de vivienda, uno de trabajadores y uno de proceso WHEN se dibuja cada uno THEN el resumen muestra respectivamente plazas de vivienda (`floor(A / m2_por_plaza_vivienda)`), aforo (F1 de zonas) y puestos de proceso, como datos | Regla 45 | automático |
| CE-80 | GIVEN dos rectángulos del mismo plano que se solapan en una celda WHEN se valida THEN `edificios_se_solapan`; con un lado compartido y sin celdas comunes, construible | Regla 44 | automático |
| CE-81 | GIVEN una huella sobre una zona de explotación WHEN se valida THEN es construible y el resumen dice que sus celdas dejarán de contar para esa zona | Regla 45; zonas, regla 14 | automático |
| CE-82 | GIVEN un edificio confirmado y sin empezar WHEN se pulsa «cancelar el último plano confirmado» THEN el botón dice qué cancela y lo cancela; con el edificio empezado, el control está desactivado con el motivo | Regla 46; base, regla 6 | automático |
| CE-83 | GIVEN la herramienta de edificios WHEN se busca una acción «demoler» o «continuar» THEN no existe; la ficha del edificio sí ofrece demoler, continuar y cancelar | Regla 46 | automático |
| CE-84 | GIVEN dos edificios de dos planos que quieren la misma celda en el mismo paso WHEN se aplican THEN gana el primero en el orden total y el segundo vuelve como plano | Casos límite | automático |
| CE-85 | GIVEN un edificio confirmado con la herramienta cerrada WHEN se mira el mundo THEN se ve la marca «en cola» o «confirmado, sin empezar» mientras la obra existe | Regla 46; base, regla 8 | automático + captura |
| **Visual y transversal** | | | |
| CE-86 | GIVEN cada marca de las tres herramientas (plano, fantasma, en cola, celdas inválidas) WHEN se mira con el ciclo de luz de noche, con niebla, lluvia y nubes THEN se dibuja sin sombreado, no la tapa el agua ni las nubes y la ocluyen el terreno y los edificios | Requisitos visuales; ciclo de luz, regla 10 | captura (qué se mira: la misma lectura de día y de noche) |
| CE-87 | GIVEN la herramienta de acequias WHEN se mira cada clase de validez THEN se distinguen en escala de grises (contorno, silueta, triángulo, rayado e icono) igual que en la base | Regla 3 de la base | captura |
| CE-88 | GIVEN un plano de 1 km de acequias, 200 celdas de zona y 20 edificios WHEN se mueve el cursor THEN el fantasma sigue al cursor en el mismo fotograma y la validación llega en menos de 100 ms, con «calculando» mientras tanto | Requisitos visuales (respuesta) | automático + medición |
| CE-89 | GIVEN cualquier causa de las tres tablas de causas WHEN aparece en un plano THEN la parte tiene la clase y el código de motivo de la tabla | Reglas 32, 38 y 45 | automático (parametrizado, como CA-12) |
| CE-90 | GIVEN la partida con planos de las tres herramientas sin confirmar WHEN se guarda a mano THEN el diálogo lista todos los planos pendientes; «seguir» no guarda nada | Regla 27; base, regla 7 | automático |
| CE-91 | GIVEN la pausa WHEN se confirma un plano de acequias, uno de zonas y uno de edificios THEN los tres quedan en cola, se pueden retirar y, al reanudar, se aplican en el orden en que se dieron | Regla 27; base, regla 8 | automático |

## Cobertura de las reglas

Reglas 27 y 28: CE-01 a CE-11, CE-89 a CE-91 · 29: CE-08, CE-09, CE-25, CE-36 · 30: CE-10 · 31–36: CE-12 a CE-41 · 37–43: CE-42 a CE-67 · 44–46: CE-68 a CE-85. Las partes de `data/` (tipos de acequia, paletas) se prueban con datos de prueba; un tipo de un mod fuera de rango lo rechaza la validación de datos de su dueño, no esta herramienta.
