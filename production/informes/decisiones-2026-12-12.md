---
titulo: Decisiones del usuario del 2026-12-12
sistema: transversal
estado: borrador
fecha: 2026-12-12
relacionados:
  - production/informes/revisiones/historias-hidrologia-caminos-2026-12-12.md
---

# Decisiones del usuario del 2026-12-12

Tomadas una a una tras la revisión de historias. **Ninguna está aplicada todavía.**

| # | Decisión | Qué hay que cambiar |
|---|---|---|
| D1 | Al rellenar bajo agua, el agua **sale poco a poco** por las caras en los pasos siguientes (sustituye a H-D6 del 2026-11-23) | Regla 15, «Casos límite» y CA-19c de `agua/hidrologia` (documento aprobado: `/propagate-design-change` y modo admin); contrato con terraformación; historia hidrología 007 (deja de ser `[PREGUNTA]`) |
| D2 | **ADR corto** con una sola raíz de composición, compartida por SimCli y el juego, con alternativas para elegir; después, historias de cableado | ADR nuevo (Fable u Opus) e historias de hidrología y caminos |
| D3 | **Terraformación antes** de confirmar y construir caminos (caminos 010); no se rechazan de forma provisional los trazados que ajustan el terreno | Dependencias y orden de caminos 010 y siguientes; historia caminos 010 |
| D4 | El acuífero usa la **solución exacta**: 995 m³ | CA-14a de `pruebas.md` y ejemplo de F5 en la especificación de hidrología (aprobada: con D1); historia hidrología 023 |
| D5 | Canal profundo (CA-27): las **orillas se abren en talud hacia fuera**; no se relaja CA-12f ni CA-07b | Regla de sección del canal en `mundo/generacion-del-mapa` si lo exige, e historia de corrección de generación 019; verificar en las 100 semillas |
| D6 | Un muro levantado en celdas con agua se trata **como el relleno (D1)**: el agua sale poco a poco por las caras | Regla 15 y «Casos límite» de `agua/hidrologia` (aprobado, modo admin), pruebas e historias afectadas |
| D7 | Los datos con reloj «por día de juego, sin `factor_calendario`» tienen una **marca propia** | Nota en ADR-0007 (modo admin), marca en el esquema y el cargador, `mud_drying_days_world` y `use_decay_per_day`; antes de caminos 015 |
| D8 | El resto por cara del agua **se conserva**; en llano la lámina queda horizontal a ±2 mm, no quieta | CA-01b de `pruebas.md` de hidrología (tolerancia fijada midiendo a largo plazo; ε_h de 1e-6 m es inalcanzable); historia hidrología 004 |
| D9 | El resto **se guarda y entra en el hash** (el usuario descarta medir primero la puesta a cero) | `agua-nucleo.md` §2, historias hidrología 015, 016 y 029 (memoria de GPU: unos 32 MB a 4 km) |
| D10 | CA-08b: con dos labios iguales, desborde **por los dos en espejo exacto** | CA-08b de `pruebas.md`; test de la 004 (espejo y trasposición) |
| D11 | Guardado pedido mientras se calcula un paso: **espera al fin del paso** y guarda entonces | Montaje 005: `AtBoundary` solo para el hilo de la simulación y los demás entran por `RunBetweenSteps` (ADR-0029 D9); cambia el texto de CA-MON005-5 |
| D12 | Inestabilidad del agua en llano: opción B, `factor_cfl_2d` 0,8 → 0,7 | Historia hidrología 031; nota en ADR-0001, `agua-nucleo` §4, manifiesto, `data/water/core/core.jsonc` |
| D13 | Ramblas de 10,12 m: **estrecharlas** en el generador; la tolerancia no cambia | Historia de generación |
| D14 | Agua quieta (CA-01b): la tolerancia **±3 mm** queda aceptada | Quitar el `[PREGUNTA]` de CA-01b en `pruebas.md` de hidrología (próxima sesión admin) |
| D15 | El montaje **recibe el terreno ya hecho** (generado al crear, leído al cargar) | Montaje 010a y 011; nota en ADR-0029 D2 (la petición lleva terreno y paso de arranque de los mods) |
| D16 | **Sin generación provisional**: 010b y 013 esperan al orquestador de creación de partida (no la recomendada) | 010b y 013 pasan a depender del orquestador; hay que escribir sus historias (ADR-0024) si no existen |
| D17 | La tierra de los acopios se comprueba con el **balance de tierra de terraformación** | Montaje 020 |
| D18 | La línea base del soak se renueva **con el visto bueno del usuario** | Montaje 017 y skill `/soak-test` |
| D19 | Películas de agua: **no se calcula el movimiento** donde toda el agua está por debajo de `lamina_minima`; el agua se conserva y la infiltración y la evaporación actúan también ahí | Historia de hidrología antes de la 029; `agua-nucleo` §3 |
| D20 | El agua en GPU guarda el resto por cara **en el mismo entero de coma fija** que la gemela | Criterios de 029b y 029c; `agua-nucleo` §2 |
| D21 | Autorizados el autoload `SessionHost` y la carpeta `tests/Simulation.Tests/soak/` | Montaje 013 y 017 |
| D22 | Autorizadas `data/game/setup/`, `data/world/terraforming/` y `src/Simulation/World/Terraforming/` | Estado de la partida 002, terraformación 001, montaje 022 |
| D23 | Sustituto de salud: **se admite la excepción** a ADR-0029 D7 (recibe un valor de `lifecycle.jsonc`) | Nota en ADR-0029 D7; renombrar `UnmountedHealth` a `AbsentEffectiveHealth`, ajustar CA-MON009-2 y cerrar montaje 010a |
| D24 | Riesgo extra de muerte, suministro de necesidades y casilla de casa: **se declaran en la lista de sistemas ausentes** | Nota en ADR-0029 D7; puertos con su neutro en la raíz |
| D25 | En escarpes muy oblicuos la **rambla queda menos honda** (hasta 0,38 m en vez de 1 m); se revisa el aspecto cuando haya vista | Generación 028; quitar el `[PREGUNTA]` |
| D26 | Las versiones por trozo del terreno **se guardan** (sección del terreno, fuera del hash) | Rejilla del terreno 012; nota en ADR-0008 D10 (modo admin, al implementarla) |
| D27 | Hidrología 034 **se queda entera**: excepción al límite de 6 archivos (toca 7); no se crea la 042 (no la recomendada) | Historia de hidrología 034 |
| D28 | `Run_WholeBattery_FitsTheTimeBudget` **se aparta**: se ejecuta aparte y se anota en la suite de regresión | Test y `tests/suite-de-regresion.md` |
| D29 | **Visto bueno** para crear ya la línea base del soak; se renueva con permiso cada vez que se conecte un sistema (D18) | Montaje 017 |
| D30 | Salida del río: las celdas de salida **se vacían en cada subpaso**, como el prototipo; no se diseña una condición de gradiente normal | Hidrología 013 y 029b |
| D31 | **Aprobado** que `Game` use `GameSession`, `SessionCreation` y `ThreadedSimulationRunner` (guardia de arquitectura ampliada, ADR-0029); la vista recibe solo `Session.View`. Pendiente nota en ADR-0010 | Montaje 013 |
| D32 | **Aprobadas** las carpetas `src/Simulation/Roads/` y `tests/Simulation.Tests/Roads/` | Caminos 003 |
| D33 | Asentamiento (2026-12-13): las depresiones que no tocan el cauce ni la charca **empiezan secas** | Hidrología 009 |
| D34 | El talud junto al borde del mapa **se recorta** y la obra se permite | Terraformación 005 |
| D35 | Talud que no aterriza: **se marca la celda** del borde y su talud queda fuera de la huella | Terraformación 005 |
| D36 | Un muro sin piedra **no frena los cortes** que la producen (excepción de la regla 3 del orden) | Terraformación 012 |
| D37 | **La rejilla nunca se ve**: el juego es de diseño y construcción libre. Los bordes siguen la forma dibujada; el avance y las marcas de obra se muestran sobre esa forma, no sobre cuadros ni casillas; se comprueba con capturas. Los tramos y la rejilla se quedan como están por debajo | Especificaciones de terraformación y herramientas de trazado; historias de render |
| D38 | (2026-12-13) Agua inicial del río con una sola altura de régimen; pico de crecida en un día al azar; si coinciden corte y relleno, manda el corte; trabajo y material redondeados hacia abajo; el primer día del asentamiento no cuenta como estable; una obra que no cambia nada nace terminada | Hidrología 009, 010, 012; terraformación 002, 005, 006 |
| D39 | GPU: **superficie pública mínima** en `Simulation` para el adaptador, en una historia previa | Hidrología 029 |
| D40 | Resto por cara con **acarreo entero en los dos solvers**; cambia el hash de la gemela; renovar la línea base del soak sigue pidiendo permiso (D18) | Hidrología 029 y gemela |
| D41 | Enteros de 64 bits **emulados en el sombreador**; no se exige `shaderInt64` | Hidrología 029b |
| D42 | Aprobadas las demás recomendadas de `revisiones/gpu-equivalencia-2026-12-13.md`: historia propia para las entradas del paso; los trozos con celdas de salida se calculan siempre; umbral de IoU por caso (ADR-0001); valor inválido → solver inválido hasta `Load`; **autorizada** la carpeta nueva del arnés con ventana que proponga la historia | Hidrología 029-029c, 040 |
| D43 | (rejilla) Con una obra a medias, el terreno a la vista **avanza siguiendo la forma dibujada**, sin cuadros de tramo | Terraformación, render |
| D44 | (rejilla) El talud que no aterriza se marca como **trozo del borde**, sin casilla (precisa D35) | Terraformación 005, herramientas |
| D45 | (rejilla) Zonas, sitios no válidos, acequias, campos de cultivo y canteras **siguen la forma dibujada**, con los colores fundidos | Especificaciones y render |
| D46 | (rejilla) Las **capas de información también van fundidas**: nunca casillas | Capas de información |
| D47 | Una sesión sin ventana puede hacer seguidas hasta **2 historias** del mismo módulo (3 si son muy pequeñas) | `CLAUDE.md`, `sesiones.md` |
| D48 | Permiso para crear `src/Presentation/Camera/` y `tests/Presentation.Tests/Camera/` | render 007 |
| D49 | Lámina mínima de agua del cálculo: `min_flow_depth_m` = **0,0001 m** | montaje 029 |
| D50 | El **talud arranca en el borde** de la zona dibujada, no en el centro de la última celda | terraformación 005 y 009 |
| D51 | Terraformación 010 se **parte**: 010a (ocupación en la rejilla) y 010b (acopios) | terraformación 010 |
| D52 | La 010b se **parte**: 010b-1 (acopios que coloca el jugador) y 010b-2 (sobrante de las obras y acopio automático) | terraformación 010b |
| D53 | Las horas de amontonar el sobrante se **prevén al confirmar o empezar** el encargo; el jugador ve el total desde el principio | terraformación 010b-2 |
| D54 | La 010b-2 se **parte**: 010b-2a (sobrante y acopio automático) y 010b-2b (previsión de horas, D53) | terraformación 010b-2 |
| D55 | `min_flow_depth_m` tiene un **máximo de 0,01 m** (1 cm) | montaje 029 |
| D56 | Permiso para crear el proyecto **`src/WaterGpu`** (`TheGrass.WaterGpu`, depende de GodotSharp) y añadirlo a la solución | hidrología 029 |
| D57 | Terraformación 011 se **parte** (011a reservas desde acopios, 011b tierra y piedra comprometidas) y la obra reserva **todo el tramo de una vez** con un comando propio de terraformación, no montón a montón | terraformación 011 |
| D58 | Terraformación 011b puede tocar **7 archivos** (entra `ReserveEarth.cs`) | terraformación 011b |
| D59 | Que un relleno está **parado**, y desde cuándo, lo dicen las **obras** en el comando que libera la tierra | terraformación 011b |
| D60 | Los **estados de las celdas se evalúan al empezar la partida**, con el agua asentada, para que el cauce no se lea seco el primer día | hidrología 025, montaje 018 |
| D61 | Terraformación 012 (muros) se **parte en tres**: 012-1 el muro entra en el encargo; 012-2 muro terminado y talud sobre él; 012-3 material y piedra comprometida | terraformación 012 |
| D62 | Un muro cuenta como terreno en sus casillas **hasta su coronación**, por segmento, y nunca baja la cota | terraformación 012-2 |
| D64 | Se autoriza arreglar la **comprobación de pendiente con muros** (`SlopeCheck.cs`) como cambio aparte | terraformación 012-2 |
| D65 | Junto al **lado alto** de un muro se puede excavar **mientras no se baje de la coronación** (cambia la especificación aprobada, CA-48 e) | terraformación, especificación y pruebas |
| D66 | Montaje 018 (agua en la raíz) está implementada pero **no se integra**: un día del valle pasa de 30 min de CPU con un hilo. La rama `sesion/r113-montaje` queda **aparcada hasta el cálculo en GPU** (hidrología 029), que se construye encima de ella | montaje 018, hidrología 029 |
| D67 | Terraformación 014a se **parte en tres**: puerto, lector y grupo del camino (CA-17e, CA-50a, CA-50b); plataforma de la unión (CA-96); nodos compartidos (CA-78). CA-50c, CA-50e y CA-50f pasan a la 014b | terraformación 014a, caminos 010 |
| D68 | Terraformación 014b se **parte en dos**: 014b-1 «respetar caminos» (CA-17c, 32, 50c, 50e, 50f; tras la 014a-1) y 014b-2 borrado de lo pisado, pasarela y restos | terraformación 014b |
| D69 | La conexión del solver de GPU con el juego (CA-HID029b-12) es una **historia propia** posterior a la 029c | hidrología 029b, 029c |
| D70 | El hash que depende de cuándo llega la lámina pedida se arregla en una **historia pequeña aparte** antes de la 029c: la simulación la espera en el paso fijado, y al guardar se guarda también la pendiente | hidrología 029c, 029f |
| D71 | Sin tarjeta gráfica capaz de calcular el agua, el juego **arranca y avisa** (en principio). `[PREGUNTA]` pendiente: cuál es el requisito mínimo de tarjeta gráfica | hidrología 029e |
| D72 | Caminos 010 se **parte**: 010a (el plano publica cotas y costes, sin pasarelas) y, en paralelo, cancelar y leer el encargo de un camino desde terraformación; 010b (`roads.build`); 010c (obra en modo de validación y cancelar); pasarelas tras 017, 024 y 018; montaje en la partida aparte | caminos 010 |
| D73 | Terraformación 012b se **parte en dos** (012b-1 pedir la demolición; 012b-2 ejecutarla) y 019 también (019-1 confirmar el lote; 019-2 balance y cancelación conjunta) | terraformación 012b, 019 |
| D74 | Al demoler un muro **no se toca el terreno**: la zanja se queda, como dice CA-94a | terraformación 012b-2 |
| D75 | Al demoler parte de un muro, **los segmentos que quedan siguen sujetando** (hoy deja de sujetar el muro entero) | terraformación 012b, 012-2 |
| D76 | Un segundo muro sobre uno terminado **se permite para elevarlo**. `[PREGUNTA]` pendiente definir cómo: qué se cobra, qué pasa al demoler | terraformación, especificación |
| D77 | Caminos 010b se **parte en tres**: 010b-1 (rampa y rechazos), 010b-2 (la red como lectora y estado), 010b-3 (`roads.build`) | caminos 010b |
| D78 | Un plano que corta en T o en X un tramo con la obra sin terminar **se rechaza** con su motivo, hasta la 011 | caminos 010b-3 |
| D79 | Antes de integrar la rama del agua: **calcular la gemela con todos los núcleos y medir** un día del valle; si no basta, río apagable en consola y pruebas | montaje 018, SimCli |
| D80 | Tras el aviso por gráfica incapaz, el agua se calcula **con el procesador** | hidrología 029e |
| D81 | Una demolición parcial que deje sin apoyo a las secciones que quedan **se rechaza** (se cumple la especificación; el remate de extremos queda para más adelante) | terraformación 012b-3 |
| D82 | Elevar un muro deja **un solo muro**. Habrá una **herramienta de edición de muros** (subir, bajar, recortar, ampliar). Además se puede **apilar** un muro sobre otro: el de arriba impide eliminar o editar el de abajo, salvo hacia los lados si hay sitio. Siempre con la física básica | terraformación, especificación (sustituye a D76) |
| D83 | El límite de altura por material vale **para la pila entera** | terraformación, especificación |
| D84 | Se puede poner **madera sobre piedra**, no piedra sobre madera. La pila no pasa del máximo de la piedra y la parte de madera no pasa del de la madera | terraformación, especificación |
| D85 | Al subir un muro terminado se paga **solo lo añadido** (material y trabajo) | terraformación, especificación |
| D86 | Al bajar o recortar un muro se recupera material **con la misma regla que al demoler** | terraformación, especificación |
| D87 | Se puede levantar o subir un **muro libre**, sin desnivel que sujetar todavía | terraformación, especificación |
| D88 | El muro sujeta **por el lado donde luego se rellene**; la pila entera sujeta hacia el mismo lado | terraformación, especificación |
| D90 | Antes de integrar la rama del agua: **perfilar y optimizar** la gemela en el valle real (un día de SimCli cuesta unos 10 min con 24 hilos) | hidrología, montaje 018 |
| D91 | El solver de GPU entra en `Game` por una **entrada solo para el agua** (opción C de arquitectura): 5 archivos, la prueba permite solo ese tipo, nota en ADR-0029 D1. El riesgo de bloqueo entre hilos queda como deuda hasta que `Game` haga avanzar o guarde la partida | hidrología 029e, ADR-0029 |
| D92 | Al cancelar una obra, **los muros ya levantados se quedan**, aunque no tengan tierra a los lados; sobrantes se demuelen (sustituye a la decisión del 2026-11-23 de retirarlos; cambia lo programado en terraformación 015) | terraformación |
| D93 | Un muro libre en ladera: **se elige al construir** entre seguir el terreno o quedar plano por arriba | terraformación, herramientas de trazado |
| D94 | A un muro solo le quita el apoyo **excavar bajo su base**; quitar tierra de un lado no (sustituye a D65 en este punto; cambia lo programado) | terraformación |
| D95 | Un muro **sujeta los dos lados**: se puede rellenar cualquiera o ambos hasta su altura; no hay lado alto fijo ni elegido (sustituye a D88) | terraformación |
| D96 | Al subir o bajar un muro, **todos los segmentos cambian lo mismo**; si alguno llega a cero o pasa del máximo, no se puede | terraformación 030 |
| D97 | Un muro libre al pie de un talud natural más alto que él **se admite tal cual** | terraformación 027 |
| D98 | Dos muros de encargos distintos **pueden compartir la casilla de una esquina si forman ángulo** | terraformación 027 |
| D99 | La herramienta de muros tiene una **pipeta de cota objetivo**: se toma una cota del mapa y la coronación queda a ese nivel en todo el muro; después se rellena una cara y sale una terraza. Los muros sirven, entre otras cosas, para facilitar la terraformación | terraformación, herramientas de trazado |
| D100 | Con pipeta, donde haría falta un muro más alto que el máximo del material **no es construible y se marca** la zona en la vista previa | terraformación, herramientas |
| D101 | Con pipeta, donde el suelo ya está a la cota o por encima **no se pone muro** | terraformación, herramientas |
| D102 | La herramienta de **rellenar tiene la misma pipeta**, para que la terraza quede a ras de la coronación | terraformación, herramientas |
| D103 | Se hará la mejora de **activar solo el vecino hacia el que el agua puede ir** (25–40 %, mismo resultado); enmienda `agua-nucleo.md` y toca también el solver de GPU. Después de integrar la rama | hidrología, ADR |
| D104 | **Integrar ya la rama del agua**, con el río apagable en consola y pruebas largas | hidrología, montaje 018, SimCli |
| D105 | La pipeta rellena **el mismo campo** que la altura y deja el muro plano por arriba | terraformación, herramientas |
| D106 | Dos muros de encargos distintos comparten casilla en **L y en T** | terraformación 037 |
| D107 | Al ampliar un muro, **puede torcer** en el extremo | terraformación 032/033, herramientas |
| D108 | Al subir o bajar se escribe **cuánto** sube o baja | terraformación 030, herramientas |
| D109 | La pasarela es **un tipo de camino** (misma orden y misma red) | caminos 017 |
| D110 | Caminos 024 se **parte en tres**: 024a tablero y pilares, 024b pasar sobre y bajo, 024c paso de colonos (tras 016) | caminos 024 |
| D111 | Con D94, demoler parte de un muro en llano **se admite**; solo se rechaza si el talud descalza lo que queda. Corregir la redacción de la regla 9 y CA-108 | terraformación |
| D112 | La prueba `Run_HashEachStep_PrintsOneHashPerStep` se **acorta a un día** (hoy 37 min) | SimCli |
| D118 | Aprobada la carpeta `src/Game/Input/` | render 018 |
| D119 | (2026-12-15) Aprobadas las carpetas `data/game/terrain_view`, `data/game/camera` y `data/game/controls` | render 015b, 015a y 006a |
| D129 | (2026-12-17) Primer hito visible: **agua y tiempo** (valle con río, pausa y velocidades, caminos trazables). **El MVP va sin colonos**: caminos, terraformación y lo demás que entre se construyen al instante y automáticamente (el modo de validación que ya existe). Se retrasan la ficha de consulta y lo fino de hidrología. No cambia la visión ni las especificaciones aprobadas | cola de `estado.md`; herramientas 026 y 027; render 019a, 019b y 026; generación 021 |
| D130 | (2026-12-17) Generación 021 partida en 021a, 021b y 021c: **el primer hito sale sin la 021c** (ADR-0009 D13 permite solo el método no explícito; CA-19c pendiente). **OK a una sola renovación de la línea base de 30 días** que agrupa agua, montaje 019a-1/019a-2 y la 021b, con un día medido con río antes | generación 021a/b/c; soak |
| D128 | (2026-12-17) «Ok a todo y doy permisos»: concedido el permiso P-S (`src/Game/Valley/`, ya aprobada en D127); un solo OK de renovación de línea base por cadena (montaje 020b/019a/019c y hidrología 024a/024), a pedir con el soak de la cadena; se crea `baseline-s1-d10.json` con la primera renovación de la de 30 días; confirmadas las decisiones propias de 022b (afloramientos todos o nada), 019p (CA-3 pina las tres tablas) y las de r234 (`plant_removal_h` en `terraforming.jsonc`, `smoothing_length_m` en `movement.jsonc`); autorizado borrar `_tmp_docs` y los restos `r96`; se lanzan 040 y 032 como primera pareja tras soak y batería | render 019a, montaje, hidrología 024 |
| D127 | (2026-12-16) Aprobadas las carpetas `src/Game/Valley/` (escena del valle, render 019a) y `src/Game/Water/` (agua dibujada, render 026; confirma D123) | render 019a y 026 |
| D126 | (2026-12-16) La base de un afloramiento sobre roca cuenta como base de pared: la cara del afloramiento se detecta como pared de roca en los mapas generados (se cumple CA-86a); pendiente de una historia pequeña de terraformación 013 (`RockFaces.cs`, `WallSupport.cs`) | terraformación 013c |
| D125 | (2026-12-16) Mapa de 2.000 celdas y regiones de Terrain3D (potencia de dos): el adaptador monta la rejilla del render sobre 2.048 celdas y el mapa ocupa 2.000; el margen de 48 celdas lo cubre el faldón (render 020) con la altura del borde; simulación, generación y hash no cambian | render 016 (defecto de la revisión), 019 y 020 |
| D124 | (2026-12-16) Cierre que pisa un acopio cuyo contenido no cabe en los demás: el borde queda como escalón abierto (`Treads`) hasta que haya sitio; sin acopio automático. Matiza la letra de la regla 12 de terraformación («un acopio no es causa»): pendiente de propagar a la especificación aprobada en admin | terraformación 016c-2 |
| D123 | (2026-12-15) Agua visible del MVP: plano con color, transparencia por profundidad y orilla suave, sin olas, reflejos ni flujo (pasada de arte posterior); sin GPU capaz el agua no se dibuja; si el solver supera los 4 ms (TD-485) se anota sin bloquear la 026, con tope propio de 1,2 ms para el refresco y la superficie; aprobadas `data/game/water_view/`, `src/Game/Water/` y tocar `src/WaterGpu/` y `src/Game/SessionHost.cs` | render 024, 025 y 026 |
| D122 | (2026-12-15) En los cierres de un encargo cancelado, las celdas compartidas entre bordes se reparten después de descartar los bordes rechazados (cambia los volúmenes del plan) | terraformación 016b-3 / 016c |
| D121 | (2026-12-15) Cierre de un encargo cancelado: la reserva de tierra cuenta la de los cortes del mismo cierre aunque no estén terminados (se cumple CA-74; no se cambia la regla) | terraformación 016b |
| D120 | (2026-12-15) El lote de terraformación recalcula taludes y apoyo de los muros contando los de las demás partes (segunda pasada); puerto `IExtractionDelivery` hacia minería aprobado | terraformación 019-3 y 020 |
| D89 | Al cancelar a medias la obra de subir o bajar un muro, **lo ya hecho se queda** y el material no usado vuelve al acopio | terraformación, especificación |
| D63 | Terraformación 012-2 puede tocar **7 archivos** (entra `ValidationModeExecutor.cs`) | terraformación 012-2 |
| D113 | (2026-12-14) Se **aprueban las carpetas** `src/Presentation/Tools/` y `tests/Presentation.Tests/Tools/` (permiso P-T de la épica de herramientas). No incluye carpetas nuevas en `src/Game/` | herramientas-de-trazado |
| D114 | (2026-12-14) **Prioridad: las bases de la interfaz**, para probar caminos y muros en el juego: herramienta activa, plano que confirmar (vista previa), envío de órdenes desde `Game` y avance de la partida (resolver ahí la TD-484) y ficha de consulta. Historias 007 a 020 de herramientas-de-trazado | herramientas-de-trazado, TD-484 |
| D115 | (2026-12-14) Se **aprueba la carpeta** `src/Game/Tools/`: las historias de herramientas-de-trazado ya no esperan ese permiso | herramientas-de-trazado 017, 018 y 020 |
| D116 | (2026-12-14) Escribir la historia (o historias, máximo 6 archivos cada una) para **dibujar en el valle los caminos construidos y en obra** (ADR-0017) en la épica de render, y marcarla en el camino ★ de la épica de herramientas | render 022 y 023 |
| D117 | (2026-12-14) La ficha pide lo que hay que pedir a la simulación con **la opción recomendada de herramientas 021** (funciones de consulta puras de cada dueño sobre la captura de ADR-0016 D7), como nota en el ADR; desbloquea la 021 | ADR-0016, herramientas 021 |
