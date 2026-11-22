---
titulo: Generación del mapa
sistema: mundo/generacion-del-mapa
estado: borrador
fecha: 2026-11-21
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/agua/hidrologia/
---

# Generación del mapa

## Resumen

Crea con una semilla el valle de 4 km que cruza un antiguo río casi seco: relieve, sustrato, afloramientos de roca, vegetación inicial y un punto de inicio viable y centrado. Nunca falla: primero fija el cauce y la zona de juego, genera el relieve alrededor y corrige al final lo que rompa una garantía. Después entrega el terreno a hidrología, que asienta el arroyo y la charca antes de la primera imagen, y desde ahí el terreno es de terraformación.

> **Referencia rápida** — Capa: `Base` · Prioridad: `MVP (bloque fundacional)` · Depende de: `agua/hidrologia (ciclo 1), ecologia/vegetacion (contrato provisional), partida/inicio-y-fin (débil)` · Pilares: `Pilar 1. El ecosistema es la infraestructura; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción

- §1: el valle es casi un erial; solo las orillas del antiguo río tienen humedad y algo de vida (D10, D37).
- §4 Terreno y agua: mapa procedural con semilla; los cuerpos de agua emergen de la simulación.
- §5: mapa local único (D1), inicio garantizado (D39), estado inicial (D10, D37) e inicio configurable (D19).
- D38: los biomas no son entidades del mapa.
- Lore 5.1 a 5.3: el Valle de las Aguas Dormidas.

## Visión general

La generación del mapa crea el valle donde empieza la partida a partir de una semilla. Es un mapa local rectangular, a escala 1:1, de 4 km de lado en el MVP; en la versión completa, el jugador elige entre 4 y 8 km (D1, D19). El mapa cruza un antiguo valle fluvial cuyo río hoy solo lleva un caudal mínimo: entra por un borde, pasa cerca del centro y sale por otro (D37).

El generador deja:
- el relieve: laderas y mesetas en los márgenes, terrazas fluviales, el lecho seco con el cauce actual dentro, meandros abandonados y la llanura aluvial;
- el sustrato de cada punto, en capa y fondo: roca, grava, arena, limo o arcilla;
- los afloramientos de roca en colinas y laderas, de donde se pica la piedra;
- la vegetación inicial: la de arranque junto al inicio y arbustos dispersos en el resto;
- el punto de inicio.

Después entrega el terreno a hidrología, que lo simula hasta que el arroyo y la charca se asientan, antes de que el jugador vea la primera imagen.

Es a la vez capa interna y paisaje visible. Es el estado inicial del que parten agua, suelo, vegetación y construcción, y es lo primero que el jugador lee. El jugador solo interviene al elegir la semilla, y el tamaño cuando exista; lo que cambie después lo cambia la terraformación, no el generador. La misma semilla da siempre el mismo valle. Sin este subsistema no hay partida. Sin los rasgos del antiguo río, el jugador perdería su mejor pista para trazar canales: el lecho seco ya está en el punto bajo correcto (B: water, "Lechos secos").

## Fantasía del jugador

El jugador no usa la generación: la lee. Al abrir la partida ve un valle seco y ocre. Por el fondo corre un hilo de agua, dentro de un lecho de grava mucho más ancho que él, flanqueado por terrazas escalonadas y por la curva vacía de algún meandro antiguo. Sin que nadie se lo explique, entiende que aquí hubo un río y que el agua podría volver a ocupar esos huecos (pilar 1; transversal: el estado se ve en el mundo). Junto al cauce, cerca del centro, hay un rellano con algo de verde: un sitio donde quedarse (lore 4.3). El valle está hecho para que, años después, el jugador compare y vea lo que cambió (lore 5.3).

Momento de referencia: la primera vez que el jugador traza un canal siguiendo el lecho seco y el agua lo recorre sin rodeos, porque el relieve ya estaba ahí.

## Diseño detallado
### Reglas

**El generador nunca falla** (decisión del usuario, 2026-11-21): toda semilla da un valle jugable. Las garantías se cumplen por construcción: primero se fijan las piezas que tienen que existir (el esqueleto) y después se genera el relieve alrededor de ellas. No hay comprobación posterior, ni reintentos, ni error.

Se aplican en este orden.

1. **Entrada.** Semilla de texto, tamaño del mapa (4 km de lado en el MVP) y los datos activos, incluidos los mods. Con la misma semilla, el mismo tamaño y los mismos datos, el valle es idéntico (CLAUDE.md: simulación determinista).
2. **Esqueleto: el río (D37).** Lo primero que se traza es el cauce: entra por un borde, sale por el borde opuesto y pasa a menos de `distancia_cauce_centro_max_m` del centro. El valle se talla alrededor de él imponiendo el descenso continuo aguas abajo, así que F2 se cumple siempre.
3. **Esqueleto: la zona de juego (D39).** Antes de generar el resto del relieve, el generador fija la zona de inicio:
   - elige como punto de inicio el punto de la primera terraza fluvial más cercano al centro del mapa, por encima de la llanura de inundación: el campamento no se inunda en una crecida normal, aunque los campos de la llanura sí pueden (D12; elección del usuario, 2026-11-21);
   - allana allí un rellano de radio `radio_inicio_llano_m`, con pendiente menor que `pendiente_inicio_max_grados` y a `altura_terraza_inicio_min_m` o más sobre el cauce (F3);
   - talla a menos de `distancia_charca_inicio_max_m` un meandro abandonado conectado al cauce, que forma la charca inicial (D37: el arroyo y la charca existen al empezar);
   - coloca a menos de `distancia_afloramiento_inicio_max_m` un afloramiento de roca, en cualquier orilla.
4. **Relieve alrededor del esqueleto**, del centro hacia fuera (B: world-generation; lore 5.2). El ruido del relieve nunca modifica las piezas de las reglas 2 y 3:
   - el cauce actual, estrecho y con meandros;
   - el lecho seco, ancho, plano, de grava (B: water, "Lechos secos");
   - la llanura aluvial, de limo con arena junto al cauce, con otros meandros abandonados: depresiones curvas sin salida o con la salida alta, que pueden volver a encharcarse;
   - de 1 a 3 niveles de terrazas fluviales;
   - las laderas erosionadas, cortadas por ramblas laterales: afluentes secos que bajan al río y llevan agua cuando llueve (elección del usuario, 2026-11-21). Las ramblas se desvían para no cruzar el rellano de inicio;
   - las mesetas y colinas de los márgenes.
5. **Sustrato** de cada punto: una capa superficial y un fondo debajo de ella, cada uno de uno de los cinco sustratos del proyecto (roca, grava, arena, limo y arcilla; unificados el 2026-11-21). Según la forma del valle:

   | Forma del valle | Capa | Fondo |
   |---|---|---|
   | Lecho seco, cauce y ramblas | grava | grava |
   | Llanura aluvial | limo (arena junto al cauce) | grava |
   | Terrazas fluviales | limo | grava |
   | Meandros abandonados | arcilla | limo |
   | Laderas | grava | roca |
   | Mesetas y colinas | roca | roca |

   El fondo es lo que aflora al excavar más hondo que la capa (`mundo/terraformacion`, regla 5). Este subsistema no define el suelo: `mundo/suelo` lo deriva del sustrato.
6. **Otros afloramientos de roca** en laderas y colinas, de donde se pica la piedra (elección del usuario, 2026-11-21), además del que fija la regla 3.
7. **Distancia del inicio al centro.** Como el cauce pasa cerca del centro (regla 2) y el inicio está en la primera terraza junto a él (regla 3), el punto de inicio queda a menos de `distancia_inicio_centro_max_m` del centro. La validación de datos al arrancar comprueba que los parámetros lo permiten (ver Casos límite).
8. **Vegetación inicial.** Cada planta tiene especie, posición y edad. Solo se usan especies que `ecologia/vegetacion` considere viables en ese sitio (D24, D38). La cantidad de cada tipo viene de `data/`.
   - **De arranque:** junto al cauce y cerca del punto de inicio, solo como ayuda de inicio (B: world-generation, "Punto de inicio garantizado").
   - **Dispersa:** arbustos xerófilos muy escasos en el resto del mapa (lore 5.2; elección del usuario, 2026-11-21). El valle sigue siendo casi un erial (D10).
9. **Remate.** Si algún detalle del relieve rompe una garantía de las reglas 2 y 3 (una contrapendiente en el cauce, un bulto en el rellano, la charca desconectada), el generador corrige el terreno en ese punto: allana, rebaja o talla. Funde la corrección con el terreno de alrededor en una franja de `ancho_fundido_remate_m`, para que parezca natural. El remate es determinista, nunca reintenta y nunca falla.
10. **Asentamiento del agua.** El generador entrega el terreno a `agua/hidrologia`, que lo simula hasta que el arroyo y la charca se estabilizan. El jugador no ve esa fase (D37). Cuánta agua entra por el borde lo define hidrología.
11. **Fuera del MVP:** ruinas (D20), yacimientos metálicos (D21) y tamaños de 4 a 8 km (D19). El generador deja previsto dónde se añadirán: nuevas fases que no cambian el resultado de las anteriores con la misma semilla.

### Estados y transiciones

| Estado | Pasa a | Cuándo |
|---|---|---|
| Sin generar | Esqueleto | El jugador confirma la semilla al crear la partida |
| Esqueleto | Relieve | Están fijados el cauce y la zona de juego (reglas 2 y 3) |
| Relieve | Remate | Terminan las reglas 4 a 8 |
| Remate | Asentando agua | Todas las garantías se cumplen tras las correcciones (regla 9) |
| Asentando agua | Listo | Hidrología da el agua por estable |
| Listo | — | El generador no vuelve a ejecutarse. El terreno pasa a terraformación y a la simulación |

Es determinista y se hace de una vez, antes de la partida: ni por tick ni por día.

### Interacción con otros sistemas

| Sistema | Qué recibe de generación | Qué devuelve | Dueño de la interfaz |
|---|---|---|---|
| agua/hidrologia | Altura, sustrato, trazado del cauce y de las ramblas, puntos de entrada y salida del río | Agua asentada (arroyo y charca) | Generación: terreno y cauce. Hidrología: caudal y asentamiento |
| mundo/suelo | Sustrato de cada punto | — | Suelo |
| ecologia/vegetacion | Plantas iniciales (de arranque y dispersas) | Qué especies son viables en cada sitio | Vegetación |
| mundo/terraformacion | Altura y sustrato como estado editable inicial | — | Terraformación |
| produccion/recoleccion | Afloramientos de roca y sustrato (grava, arcilla) | — | Recolección |
| partida/inicio-y-fin | Punto de inicio | Semilla y tamaño | Inicio-y-fin |

El generador no envía comandos: crea el estado inicial antes de que la partida exista. Todo cambio posterior llega por comandos de otros sistemas.

## Fórmulas

Especificación de intención (decisión del usuario, 2026-11-21): solo se formulan las condiciones que el generador garantiza. Las cifras son propuestas. La resolución de celda la fija el ADR del spike conjunto R-01, R-04 y R-06, así que todo se expresa en metros, sin depender de la celda.

### F1. Pendiente local

La fórmula pendiente_grados se define como:

`pendiente_grados = atan(|h_a − h_b| / d_ab) × 180 / π`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| h_a, h_b | float | 0 a `altura_max_m` | m | calculado | Altura de dos puntos vecinos |
| d_ab | float | > 0 | m | calculado | Distancia horizontal entre ellos (la da la rejilla, → ADR) |
| 180 / π | float | — | °/rad | constante universal | Conversión de radianes a grados |

**Rango de salida:** de 0 a 90°. d_ab nunca es 0, porque los puntos son distintos.
**Ejemplo:** 0,5 m de desnivel en 10 m dan 2,9°.

### F2. Descenso continuo del cauce (regla 2)

La condición descenso_cauce se define como:

`h(i+1) ≤ h(i) − pendiente_cauce_min × d(i, i+1)`, para cada par de puntos consecutivos del cauce, de la entrada a la salida.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| h(i) | float | 0 a `altura_max_m` | m | calculado | Altura del punto i del cauce |
| d(i, i+1) | float | > 0 | m | calculado | Distancia a lo largo del cauce |
| pendiente_cauce_min | float | 0,0002 a 0,005 | m/m | data/ | Desnivel mínimo por metro de cauce |

**Rango de salida:** siempre se cumple: se impone al tallar el cauce (regla 2), y el remate (regla 9) corrige lo que rompa el relieve.
**Ejemplo:** con 0,0005, en 4 km de cauce el río baja al menos 2 m.
**Extremos:**
- 0 permite tramos llanos, donde el agua se estanca. Por eso el mínimo es mayor que 0.
- Un valor muy alto da un torrente en línea recta que no forma meandros.

### F3. Campamento a salvo de crecidas (regla 3)

La condición inicio_seco se define como:

`h_inicio ≥ h_cauce_cercano + altura_terraza_inicio_min_m`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| h_inicio | float | 0 a `altura_max_m` | m | calculado | Altura media del rellano de inicio |
| h_cauce_cercano | float | 0 a `altura_max_m` | m | calculado | Altura del punto del cauce más cercano |
| altura_terraza_inicio_min_m | float | 1 a 10 | m | data/ | Margen sobre el cauce |

**Rango de salida:** siempre se cumple: el rellano se allana a esa altura al fijar la zona de juego (regla 3).
**Ejemplo:** con un margen de 3 m, si el cauce está a 120 m el rellano tiene que estar a 123 m o más.
**Contrato:** el margen tiene que superar la subida del agua en una crecida ordinaria, y esa la define `agua/hidrologia`. Esa comprobación queda en las pruebas de hidrología.

Las distancias de las reglas 2, 3 y 7 son límites directos, sin fórmula: se miden y se comparan. Están en Parámetros.

## Casos límite

- **Si la semilla llega vacía:** no puede pasar. `partida/inicio-y-fin` propone una semilla aleatoria visible, que el jugador puede cambiar, así que el generador siempre recibe un texto. Se usa tal cual, quitando solo los espacios del principio y del final.
- **Si dos puntos de la primera terraza están igual de cerca del centro:** se elige el primero en un orden de recorrido fijo, para que sea determinista.
- **Si una rambla iba a cruzar el rellano de inicio:** se desvía al generarla (regla 4), porque una crecida repentina lo inundaría.
- **Si el ruido del relieve rompe una garantía** (contrapendiente en el cauce, bulto en el rellano, charca desconectada): el remate corrige el terreno en ese punto y lo funde con lo de alrededor (regla 9). Nunca se reintenta ni se devuelve un error.
- **Si los parámetros de `data/` son incompatibles entre sí** (por ejemplo, un rellano más ancho que la llanura, o `distancia_inicio_centro_max_m` menor que la distancia del cauce al centro más la anchura del lecho): el error salta al validar los datos al arrancar el juego, nunca al generar. Protege también frente a un mod mal hecho.
- **Si vegetación no tiene ninguna especie viable en un sitio:** ahí no se coloca planta, nunca se fuerza. Que la vegetación de arranque quede vacía sería un error de los datos y no de la semilla: la validación de datos al arrancar comprueba que haya al menos una especie de arranque viable en las condiciones de la zona de juego.
- **Si un mod cambia los parámetros:** la misma semilla da otro valle. Es lo esperado, y el guardado registra los mods y sus versiones (CLAUDE.md).
- **Si el tamaño pedido no es 4 km en el MVP:** se rechaza al crear la partida.
- **Si el agua no llega a estabilizarse:** es un caso límite de `agua/hidrologia`. Generación solo espera a que hidrología dé el agua por estable.
- **Si el afloramiento más cercano está en la otra orilla:** es válido. Con un caudal mínimo, el río se vadea (elección del usuario, 2026-11-21). Lo que cueste cruzarlo lo decide `logistica/caminos`.

## Dependencias

**Generación depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| agua/hidrologia | Fuerte (ciclo 1 del mapa de sistemas) | Generación entrega terreno, cauce y bordes; hidrología asienta el agua | Se diseña a continuación |
| ecologia/vegetacion | Fuerte para la regla 8 | Viabilidad de cada especie según sustrato, distancia al cauce y humedad | **Contrato provisional:** una lista en `data/` de especies de arranque y dispersas, con condiciones simples de sustrato y distancia al cauce |
| partida/inicio-y-fin | Débil | Semilla y tamaño | Para validar, la semilla se pasa directamente (por ejemplo, desde SimCli) |

**Dependen de generación:** agua/hidrologia, mundo/suelo, ecologia/vegetacion, mundo/terraformacion, logistica/caminos, produccion/zonas, construccion/obras, produccion/recoleccion, partida/inicio-y-fin, interfaz/camara-y-controles (límites del mapa) y, en el futuro, progresion/ruinas. Hidrología, terraformación, caminos y cámara y controles ya tienen especificación y nombran a generación en sus dependencias; los demás tendrán que nombrarla cuando la tengan.

## Parámetros (van a data/)

Valores propuestos para un mapa de 4 km. Se revisan tras el spike conjunto R-01, R-04 y R-06.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `tamano_mapa_m` | 4000 | 4000 (MVP); 4000–8000 después | Más allá de unos 8 km hace falta doble precisión (R-01) | Fuera de D1 | Todo |
| `altura_max_m` (desnivel total) | 150 | 60–400 | Valle encajonado, poco llano útil | Valle plano, sin terrazas legibles | Terrazas, laderas |
| `distancia_cauce_centro_max_m` | 400 | 0–1000 | El río y el inicio acaban cerca del borde | Todos los valles iguales | Inicio |
| `pendiente_cauce_min` | 0,0005 | 0,0002–0,005 | Torrente recto, sin meandros | El agua se estanca | F2, hidrología |
| `ancho_cauce_m` | 3 | 1–10 | Deja de leerse como "caudal mínimo" | No se ve | Hidrología, render |
| `ancho_lecho_seco_m` | 120 | 60–300 | El lecho se come la llanura | Se pierde la lectura de "aquí hubo un río" | Fantasía del jugador |
| `ancho_llanura_aluvial_m` | 600 | 300–1200 | Poco sitio para terrazas y laderas | Poca tierra cultivable | Cultivos, crecidas |
| `niveles_terraza` | 2 | 1–3 | — | Con 0 no hay inicio seguro | Inicio, F3 |
| `altura_escalon_terraza_m` | 4 | 2–8 | Terrazas muy altas, cuesta subir | No protege de crecidas | F3 |
| `meandros_abandonados` (además del de la charca inicial) | 2 | 0–5 | Llanura llena de charcas | Llanura sin depresiones que encharcar | Regla 4 |
| `ramblas_laterales` | 6 | 2–12 | Laderas troceadas, poco llano | Escorrentía concentrada en el río | Hidrología |
| `distancia_charca_inicio_max_m` | 500 | 200–1000 | Agua lejos del campamento | Todos los inicios se parecen | Regla 3 |
| `distancia_afloramiento_inicio_max_m` | 800 | 300–1500 | Piedra muy lejos al empezar | Todos los inicios se parecen | Regla 3, recolección |
| `pendiente_inicio_max_grados` | 3 | 1–6 | Rellano incómodo para construir | El remate allana mucho y se nota | Regla 3, F1, edificios |
| `radio_inicio_llano_m` | 60 | 30–150 | Mucho terreno allanado: el remate se nota | Sin sitio para el campamento | Regla 3, edificios, zonas |
| `distancia_inicio_centro_max_m` | 600 | 200–1500 | Inicio cerca del borde | Incompatible con el cauce: lo rechaza la validación de datos | Regla 7, D39 |
| `altura_terraza_inicio_min_m` | 3 | 1–10 | Inicio lejos del agua | Se inunda en crecidas | F3, hidrología |
| `ancho_fundido_remate_m` | 30 | 10–100 | La corrección deforma demasiado terreno alrededor | La corrección se nota como un corte | Regla 9 |
| `plantas_arranque` | 40 | 10–120 | El inicio deja de parecer un erial (D10) | Inicio sin ayuda | Vegetación |
| `radio_vegetacion_arranque_m` | 150 | 50–400 | Se diluye la ayuda | Mancha artificial | Vegetación |
| `xerofilas_dispersas_por_ha` | 2 | 0–10 | Deja de ser un erial | Paisaje muerto, contra lore 5.3 | Vegetación |

La lista de especies de arranque y dispersas, con sus condiciones, es el contrato provisional con `ecologia/vegetacion` (ver Dependencias). Va a `data/`, pero es de vegetación y aquí solo se enlaza.

## Requisitos visuales y sonoros

- **Qué tiene que leerse con greybox, sin depender solo del color:**
  - el lecho seco: grava clara, plana y ancha;
  - el hilo de agua dentro del lecho. Es el contraste central (lore 5.3).
  - la llanura de limo ocre;
  - los meandros de arcilla, más oscuros y agrietados;
  - la roca gris de mesetas y afloramientos;
  - las laderas pedregosas.

  Las terrazas se leen como escalones con borde marcado, y las ramblas como surcos de grava que bajan al río.
- **Vegetación inicial:** una mancha verde escasa junto al cauce y el inicio, y arbustos sueltos en el resto. Tiene que parecer casi un erial (D10).
- **Lo que necesita la vista:** altura y sustrato de cada punto, el trazado del cauce y de las ramblas, los afloramientos y cada planta (especie, posición y edad). El agua la entrega `agua/hidrologia`.
- **Presupuesto de render del terreno:** pendiente del spike R-06 (→ ADR).
- **Sonido:** la generación no suena. El sonido ambiente del río o del viento depende del agua y del clima, no de este subsistema.

## Requisitos de interfaz

- **Al crear la partida:**
  - campo de semilla editable, con una semilla aleatoria propuesta y un botón para pedir otra;
  - tamaño del mapa visible, fijo en 4 km en el MVP;
  - progreso mientras se genera.

  No hay mensaje de semilla no válida: toda semilla da un valle (regla 9).
- **En partida:** la semilla se puede consultar y copiar, para compartir o reproducir un valle.
- **Al empezar:** la cámara arranca centrada en el punto de inicio.

📌 Interfaz: el ux-designer debe especificar estas pantallas en `docs/10-sistemas/interfaz/` antes de las historias. La pantalla de creación es de `partida/inicio-y-fin`.

## Referencias cruzadas

Ninguna de estas especificaciones existe todavía.

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| agua/hidrologia | Caudal que entra por el borde, criterio de agua estable, subida en una crecida ordinaria | Reglas 2 y 10, F3 |
| ecologia/vegetacion | Viabilidad de especies (contrato provisional) | Regla 8 |
| mundo/suelo | Suelo derivado del sustrato | Regla 5 |
| produccion/recoleccion | Uso de afloramientos y sustrato | Reglas 3, 5 y 6 |
| logistica/caminos | Coste de vadear el río | Casos límite |
| partida/inicio-y-fin | Semilla, tamaño y pantalla de creación | Regla 1, Requisitos de interfaz |

## Pendiente de arquitectura (→ ADR)

- **Del spike conjunto R-01, R-04 y R-06:**
  - resolución de celda y rejilla compartida con el agua;
  - tiempo de generación real en 4 km. Objetivo del usuario (2026-11-21): **hasta 60 s**, incluido el asentamiento del agua;
  - doble precisión por encima de unos 8 km.
- **Técnica del esqueleto (spike R-01):** cómo se talla el cauce con descenso impuesto, cómo se funde el ruido con las piezas fijadas y cómo se hace el remate. Referencia: mapgen4 y los ríos de Red Blob Games (paquete, R-01).
- **Del render del terreno (R-06):** Terrain3D o sistema propio, y cómo se pinta el sustrato.
- **Determinismo:**
  - ruido en C# puro, sin Godot;
  - hash estable de la semilla de texto;
  - subsemillas por fase;
  - el mismo resultado sea cual sea el orden en que se generen las partes del mapa.
- **Generación en segundo plano** con indicador de progreso.
- **Guardado:** semilla más ediciones, o cambios por zona. Lo comparte con `mundo/terraformacion`.
- **Mods:** cómo un mod de datos añade sustratos o rasgos del valle.

## Preguntas abiertas

Ninguna. El tiempo de generación aceptable (hasta 60 s) lo decidió el usuario el 2026-11-21 y queda en "Pendiente de arquitectura" como objetivo del spike.
