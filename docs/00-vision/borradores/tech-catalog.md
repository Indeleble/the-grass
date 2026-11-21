IMPORTANTE: Este documento es especialmente provisional, habria que pensar el diseño tecnologico a fondo

> **Nota de actualización (2026-11-21).** Borrador de entrada. Donde choca con `docs/00-vision/descripcion-del-juego.md`, manda la descripción. El destino de cada sección está en `docs/10-sistemas/trazabilidad-borradores.md`. En este archivo:
> - El techo es la electricidad temprana más química básica, sin motores ni industria química pesada (D6, D27). Faltan dominios de energía, química básica y electricidad.
> - El Dominio 10 (Exploración) se aplaza (D22).
> - Metal: los colonos reconocen el metal y reutilizan chatarra en frío; fundir exige investigarlo (D21).
> - Los IDs pasarán a IDs de texto estables (D17).
> - `materials.md` no existe: los materiales se definirán en las especificaciones de `produccion/` y `construccion/`.

## Notas de Uso

Este catálogo define el contenido del árbol tecnológico. Cada entrada tiene:
- **Qué hace / qué mejora** respecto a la tecnología anterior
- **Herramientas o infraestructura** necesaria para ejecutarla
- **Tipo de desbloqueo**: `Práctica` (se descubre sola con suficiente experiencia acumulada) o `Investigador` (requiere investigador + posiblemente un libro de ruinas)

Las tecnologías marcadas `Investigador [libro]` solo aparecen como opción de investigación si se encuentra el libro correspondiente en una expedición.

---

## Dominio 1: Madera

| #     | Tecnología                           | Qué mejora                                                                                     | Herramientas / infraestructura                                                 | Desbloqueo           |
| ----- | ------------------------------------ | ---------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------ | -------------------- |
| M1-00 | **Recolección de madera caída**      | Base: madera sin herramientas                                                                  | Ninguna                                                                        | Base                 |
| M1-01 | **Tala con hacha de piedra**         | Derribar árboles vivos en pie; elegir especie                                                  | Hacha de mano de sílex o hacha enmangada de piedra pulida                      | Práctica             |
| M1-02 | **Descortezado con azuela**          | Madera almacenable sin pudrirse ni ser atacada por insectos                                    | Azuela de piedra o raspador de sílex                                           | Práctica             |
| M1-03 | **Hendido con cuñas y mazo**         | Producir tablones siguiendo la veta (10x más rápido que aserrar a mano; más resistentes)       | Cuñas de madera dura o hueso, mazo (mall)                                      | Práctica             |
| M1-04 | **Desbastado con broadaxe y azuela** | Convertir troncos redondos en vigas rectangulares sin sierra                                   | Hacha de desbaste (broadaxe, filo biselado un solo lado), azuela recta o curva | Práctica             |
| M1-05 | **Sierra de arco**                   | Cortes precisos, tablones de anchura regulable, no sigue la veta                               | Sierra de arco (marco de madera, hoja de hierro/bronce, cuerda tensora)        | Investigador [libro] |
| M1-06 | **Foso de aserrado (pit saw)**       | Tablones anchos uniformes en cantidad; base de construcción y carpintería avanzada             | Sierra de foso de dos mangos (1.5–2 m), caballetes, foso excavado              | Investigador [libro] |
| M1-07 | **Ensamble de mortaja y espiga**     | Estructuras de madera sin clavos metálicos; base de arquitectura en madera                     | Escoplo, mazo de madera, barrena, escuadra                                     | Práctica             |
| M1-08 | **Ensamble de cola de milano**       | Unión autobloqueante en tensión; permite muebles, cajones, cofres de calidad                   | Sierra fina, escoplo, gramil                                                   | Investigador         |
| M1-09 | **Cepillo de madera**                | Superficies lisas para puertas, suelos, muebles; ajuste de precisión para ensambles herméticos | Cepillo (requiere cuchilla de hierro), herrero para fabricarla                 | Investigador         |

---

## Dominio 2: Piedra

| # | Tecnología | Qué mejora | Herramientas / infraestructura | Desbloqueo |
|---|---|---|---|---|
| P-00 | **Piedra sin trabajar** | Base: lajas y bloques naturales | Ninguna | Base |
| P-01 | **Talla percutiva de sílex** | Herramientas cortantes sin metal (hoces, raspadores, puntas); base de todas las herramientas primitivas | Percutor de cuarcita, percutor suave de asta de ciervo | Práctica |
| P-02 | **Mampostería en seco** | Muros, corrales y caminos permanentes sin materiales adicionales | Pico para ajustar formas, maza | Práctica |
| P-03 | **Extracción de cantería: cuñas de madera húmeda** | Bloques de tamaño controlado; base de arquitectura monumental | Cincel de bronce/hierro, maza, cuñas de madera, agua | Práctica |
| P-04 | **Extracción de cantería: plumas y cuñas metálicas** | Cortes más limpios, bloques más grandes, menor desperdicio | Barra perforadora, mazo de forja, plumas y cuños de hierro | Investigador [libro] |
| P-05 | **Cantería fina: puntero, gradín, cincel** | Piezas arquitectónicas precisas: capiteles, dovelas de arco, basas | Puntero, gradín, cincel de corte, maza, compás de cantería | Investigador |
| P-06 | **Producción de cal viva** | Mortero de cal: adhesión entre bloques, impermeabilización, revoque de muros | Horno de cal (kilim de piedra o montículo), carbón vegetal | Investigador |
| P-07 | **Mampostería con mortero de cal** | Estructuras más altas y estables; permite construir arcos | Paleta, llana, nivel de agua, plomada, cuerda de trazado | Investigador |

---

## Dominio 3: Arcilla y Cerámica

| # | Tecnología | Qué mejora | Herramientas / infraestructura | Desbloqueo |
|---|---|---|---|---|
| AC-00 | **Arcilla cruda (adobe sin cocer)** | Base: sellante y construcción sin cocer | Ninguna | Base |
| AC-01 | **Alfarería a mano (colombín)** | Vasijas para almacenar agua, cocinar, fermentar | Raspador de piedra o concha, paleta de madera | Práctica |
| AC-02 | **Cocción en hoguera abierta** | Cerámica permanente e impermeable (500–800°C) | Leña, piedras para proteger piezas | Práctica |
| AC-03 | **Horno de fosa (pit kiln)** | Mayor control térmico (700–900°C); posibilidad de efectos decorativos por reducción | Azada o palo para excavar, leña | Práctica |
| AC-04 | **Torno lento (tournette)** | Mayor simetría y velocidad de trabajo | Disco de piedra o madera pesada, pivote | Práctica |
| AC-05 | **Torno rápido (kick wheel)** | Velocidad de producción 5–10x superior; paredes más finas y uniformes | Disco de volante pesado (40–80 kg), eje de madera, cojinete lubricado | Investigador [libro] |
| AC-06 | **Horno de cámara (updraft kiln)** | Temperatura superior (900–1100°C), mayor dureza, producción en serie | Horno de arcilla y ladrillo refractario, toberas, combustible | Investigador |
| AC-07 | **Producción de ladrillos** | Material de construcción estandarizado, más resistente al agua que el adobe | Molde de madera, horno de cámara | Práctica |
| AC-08 | **Cerámica vidriada (glasura)** | Impermeabilidad total, higiene, superficie decorativa | Minerales específicos (galena o litargirio), horno de alta temperatura, brocha | Investigador [libro] |
| AC-09 | **Producción de vidrio (frita y soplado)** | Ventanas, recipientes herméticos, óptica rudimentaria | Horno de vidriería (>1100°C), caña de soplado de hierro, moldes de madera húmeda | Investigador [libro] |

---

## Dominio 4: Metal

| # | Tecnología | Qué mejora | Herramientas / infraestructura | Desbloqueo |
|---|---|---|---|---|
| ME-00 | **Metal nativo en frío** | Primeros ornamentos y herramientas sin fuego (cobre y oro nativos) | Percutor de piedra, yunque de piedra | Base |
| ME-01 | **Recocido (annealing)** | Restaura maleabilidad del metal endurecido; permite producir láminas y alambres | Hoguera de carbón vegetal, tenazas primitivas de madera verde | Práctica |
| ME-02 | **Fundición en crisol** | Obtener metal a partir de minerales, no solo metal nativo | Crisol de arcilla refractaria, fuelle de piel, tobera de arcilla, carbón vegetal | Investigador |
| ME-03 | **Fundición en molde (colada)** | Formas complejas; producción en serie con molde bivalvo | Molde de piedra o arcilla, crisol con vertedor | Investigador |
| ME-04 | **Aleación de bronce (Cu + Sn)** | Herramientas más duras y resistentes que el cobre puro | Fuentes de estaño (casiterita), báscula de contrapeso, horno de crisol | Investigador [libro] |
| ME-05 | **Horno de cuba con fuelle doble** | Temperaturas de 1200–1400°C; prerequisito para trabajar el hierro | Horno de arcilla con toberas, fuelles dobles de piel, carbón vegetal | Investigador |
| ME-06 | **Bloomery (reducción de hierro)** | Hierro: metal más abundante y resistente que el bronce | Bloomery (horno de arcilla 60–120 cm), fuelles continuos, mazo de fragua, tenazas | Investigador [libro] |
| ME-07 | **Forja en caliente y temple** | Herramientas de acero que mantienen filo (hachas, cuchillos, rejas de arado) | Yunque de hierro, martillo de bola, tenazas, baño de temple, carbón vegetal | Investigador |
| ME-08 | **Martinete (trip hammer)** | Producción industrial de barras de hierro; forja de piezas grandes | Rueda de agua, árbol de levas, martinete de madera y hierro | Investigador [libro] |

---

## Dominio 5: Fibra y Textil

| # | Tecnología | Qué mejora | Herramientas / infraestructura | Desbloqueo |
|---|---|---|---|---|
| FT-00 | **Fibras no procesadas** | Atado básico con tallos directos | Ninguna | Base |
| FT-01 | **Cestería** | Recipientes, telas de filtración, moldes para alfarería | Punzón de hueso, cuchillo, agua | Práctica |
| FT-02 | **Fabricación de cuerdas** | Cuerdas de longitud indefinida; resistencia proporcional al número de hebras | Manos, superficie de frotado, ganchos de madera para tensión | Práctica |
| FT-03 | **Enriado (retting)** | Libera las fibras largas del tallo; prerequisito para lino y cáñamo | Recipiente de agua o acceso a río, piedras para sumergir | Práctica |
| FT-04 | **Agramado y rastrillado** | Fibra limpia, larga y paralela lista para hilar | Gramil de madera (flax brake), espadilla, rastrillo de clavos | Práctica |
| FT-05 | **Hilado con huso (drop spindle)** | Hilo de longitud indefinida a partir de fibras cortas; base de toda la textilería | Huso de madera o hueso, volante de cerámica o piedra, rueca | Práctica |
| FT-06 | **Esquila y cardado de lana** | Fibra animal extensible y elástica; tejidos que se encogen al lavarse (mayor abrigo) | Tijeras de esquila (spring shears), cardas con clavos de hierro, olla para lavado | Práctica |
| FT-07 | **Telar de pesas de urdimbre** | Tela plana de mayor anchura; patrones más complejos (twill) | Dos postes, travesaño, pesas de arcilla, lanzadera de madera | Práctica |
| FT-08 | **Telar horizontal con pedales** | ~2x más rápido que el telar de pesas; producción en serie | Telar de madera con 4 patas, lizas de cuerda, pedales, peine batidor | Investigador [libro] |

---

## Dominio 6: Agricultura

| # | Tecnología | Qué mejora | Herramientas / infraestructura | Desbloqueo |
|---|---|---|---|---|
| AG-00 | **Recolección de silvestres** | Base: forrajeo sin cultivo | Cesta, palo cavador | Base |
| AG-01 | **Roza y quema (slash-and-burn)** | Suelo cultivable sin labrado previo; cenizas fertilizan | Hacha, palo plantador | Práctica |
| AG-02 | **Palo plantador** | Siembra directa en suelo suelto; mínima perturbación | Palo endurecido al fuego o con punta de piedra | Práctica |
| AG-03 | **Azada** | Suelo más trabajado, control de malezas, posible doble cosecha | Azada de piedra, hueso o metal | Práctica |
| AG-04 | **Arado de madera (ard)** | Superficie cultivable 10–20x mayor que con azada; agricultura de campo abierto | Ard de madera, yugo, correa de cuero, animal de tiro | Investigador |
| AG-05 | **Hoz de sílex/metal** | Cosecha de cereales eficiente; base de la siega | Hoz de sílex o metal | Práctica |
| AG-06 | **Guadaña** | 5–10x más rápida que la hoz; permite cosechar superficies grandes | Guadaña de hierro, afilador (whetstone) | Investigador |
| AG-07 | **Trilla: mayal y era** | Separar grano de la paja; la era con animal procesa 10x más que el mayal manual | Mayal, era de barro apisonado, trillo opcional | Práctica |
| AG-08 | **Aventado** | Grano limpio listo para almacenar o moler | Pala de aventar, cesta plana, cedazo | Práctica |
| AG-09 | **Molino de mano rotatorio** | 3–5 kg/hora de harina (vs. 1 kg con metate); dos personas | Piedras de molino (millstones) de basalto o traquita | Práctica |
| AG-10 | **Acequia e irrigación básica** | Agricultura en zonas áridas; doble cosecha anual | Azada, palas, tablones para compuertas, nivel de agua | Práctica |
| AG-11 | **Arado pesado con reja de hierro** | Cultivo de suelos arcillosos; surco profundo y vertedera que voltea la tierra | Arado con reja de hierro, vertedera, 4–8 bueyes | Investigador [libro] |
| AG-12 | **Molino de agua** | 50–150 kg/hora de harina; producción industrial | Rueda hidráulica, árbol de transmisión, engranajes de madera, canal de agua | Investigador [libro] |
| AG-13 | **Noria y shaduf** | Elevación de agua para riego sin dependencia de lluvia | Rueda de madera con cangilones, palanca con contrapeso | Investigador [libro] |

---

## Dominio 7: Ganadería

| # | Tecnología | Qué mejora | Herramientas / infraestructura | Desbloqueo |
|---|---|---|---|---|
| GA-00 | **Caza y carroñeo** | Base: proteína sin domesticación | Lanza, trampas | Base |
| GA-01 | **Domesticación básica** | Fuente garantizada de proteína, pieles y tracción | Cercado de ramas o estacas, comedero | Práctica |
| GA-02 | **Ordeño y producción láctea** | Fuente de calorías y grasa no estacional | Recipiente de cerámica o madera | Práctica |
| GA-03 | **Producción de queso** | Preservación de nutrientes de la leche durante meses | Cuajo de estómago de cabrito, tela de lino, molde, peso para prensar | Práctica |
| GA-04 | **Curtido cerebral (brain tanning)** | Cuero suave, flexible, impermeable | Marco de madera, raspador de sílex o hueso | Práctica |
| GA-05 | **Curtido vegetal (bark tanning)** | Cuero más duro y duradero; cuero de suela, arneses, escudos | Tinas de madera, molino para corteza, solución de taninos de roble | Investigador [libro] |
| GA-06 | **Fabricación de pergamino** | Superficie de escritura durable y regrabable; conserva conocimiento | Marco de madera con cordeles, cuchilla de media luna (lunellum), piedra pómez | Investigador |
| GA-07 | **Cría selectiva** | Mejora genética del rebaño en pocas generaciones; razas especializadas | Cuchillo para castración, registros orales o marcas | Investigador |

---

## Dominio 8: Medicina

| # | Tecnología | Qué mejora | Herramientas / infraestructura | Desbloqueo |
|---|---|---|---|---|
| MD-00 | **Conocimiento botánico empírico** | Plantas con propiedades documentadas: milenrama (hemostático), llantén (cicatrizante), sauce (analgésico), ajo (antibacteriano), miel (apósito) | Mortero de piedra, recipiente de cerámica, tela de lino | Práctica |
| MD-01 | **Vendaje de heridas con lino** | Previene infección de heridas traumáticas abiertas | Lino hilado, agua limpia, miel, decocción de hierbas | Práctica |
| MD-02 | **Cauterización** | Permite sobrevivir a amputaciones y hemorragias masivas no controlables | Metal calentable (bronce o hierro), fuego | Práctica |
| MD-03 | **Ferulación de fracturas** | Fracturas que sanan con función recuperada (vs. consolidación en ángulo) | Tablillas de madera recta, vendaje de lino, acolchado suave | Práctica |
| MD-04 | **Cuarentena** | Reduce mortalidad epidémica; efectivo para enfermedades de transmisión directa | Estructura separada, protocolo de aislamiento | Práctica |
| MD-05 | **Destilación de alcohol** | Antiséptico más potente que el vino; base de alcohol medicinal | Cucurbit de cerámica, tubo conductor, recipiente colector | Investigador [libro] |
| MD-06 | **Trepanación** | Cirugía de último recurso para traumas craneales severos | Raspador de sílex o bronce, arco de perforación, agente analgésico | Investigador [libro] |
| MD-07 | **Herbario escrito** | Transmisión fiable de conocimiento de plantas; más plantas conocidas = más tratamientos | Pergamino o tablillas de arcilla, conocimiento botánico acumulado | Investigador [libro] |

---

## Dominio 9: Construcción

| # | Tecnología | Qué mejora | Herramientas / infraestructura | Desbloqueo |
|---|---|---|---|---|
| CO-00 | **Refugio natural / cueva** | Base: protección sin construcción | Ninguna | Base |
| CO-01 | **Wattle and Daub** | Muros aislantes semipermeables; económicos en materiales | Postes de madera, varas flexibles, mezcla de arcilla+paja+estiércol | Práctica |
| CO-02 | **Adobe (ladrillo crudo)** | Material modular y uniforme; no requiere madera para las paredes | Molde de madera, mezcla arcilla+arena+paja | Práctica |
| CO-03 | **Tapial (rammed earth)** | Muros monolíticos más resistentes al agua que el adobe; más rápidos de construir | Encofrado de tablas, pisón de madera | Práctica |
| CO-04 | **Entramado de madera (timber frame)** | Estructuras de 2–3 plantas; separación entre estructura y envolvente | Todas las herramientas de carpintería avanzada, cuerda para izado | Investigador |
| CO-05 | **Arco de medio punto** | Vanos de mayor luz sin vigas; puertas anchas, puentes, acueductos | Cimbra de madera, cantería para dovelas, mortero de cal | Investigador [libro] |
| CO-06 | **Bóveda de cañón** | Cubrir espacios largos (naves, bodegas) sin madera en el techo; ignífugo | Cimbra corrida, cantería, andamios | Investigador [libro] |
| CO-07 | **Aislamiento (paja, musgo, arcilla)** | Reducción drástica del combustible para calefacción | Bielda, espátula, cuchillo para turba | Práctica |
| CO-08 | **Ingeniería hidráulica básica** | Suministro de agua garantizado; prevención de inundaciones; irrigación controlada | Azada, palas, tablones para compuertas, nivel de agua, arcilla para impermeabilizar | Investigador |

---

## Dominio 10: Exploración

| # | Tecnología | Qué mejora | Herramientas / infraestructura | Desbloqueo |
|---|---|---|---|---|
| EX-00 | **Orientación solar básica** | Dirección cardinal básica durante el día | Ninguna | Base |
| EX-01 | **Gnomon y vara de sombra** | Orientación precisa Este-Oeste sin conocimiento astronómico previo | Palo de madera, piedras para marcar, cuerda | Práctica |
| EX-02 | **Navegación estelar** | Orientación nocturna; navegación de larga distancia | Ninguna en básico; cuadrante de madera para medición de ángulos | Práctica |
| EX-03 | **Lectura del terreno y vegetación** | Orientación en días nublados y noches sin estrellas | Solo conocimiento | Práctica |
| EX-04 | **Fabricación de cuerdas de expedición** | Cuerdas resistentes y ligeras para escalar, atar, construir refugios temporales | Fibras procesadas (cáñamo, esparto, corteza de tilo) | Práctica |
| EX-05 | **Conservación de alimentos para expedición** | Raciones que duran semanas/meses; expediciones largas sin dependencia de caza | Estructura de ahumado, sal, recipientes de arcilla sellados | Práctica |
| EX-06 | **Balsa de troncos** | Cruzar ríos y lagos; transporte de cargas imposibles por tierra | Troncos de madera liviana, cuerdas de fibra, remo de madera | Práctica |
| EX-07 | **Canoa de tronco monóxilo (dugout)** | Embarcación más manejable y rápida que la balsa; permite expediciones fluviales largas | Árbol recto de diámetro suficiente, azuela, fuego para quemar interior | Investigador |
| EX-08 | **Cartografía en arcilla o corteza** | Registro del territorio conocido; transmisión de conocimiento geográfico entre generaciones | Arcilla húmeda o corteza de abedul, herramienta de marca | Práctica |
| EX-09 | **Cuadrante de madera (astrolabio primitivo)** | Medición de ángulos estelares; determinación de latitud con precisión | Tablilla de madera, plomada, cuerda calibrada | Investigador [libro] |

---

## Dominio 11: Ecología
> Referencia completa: ver `ecology.md`

| # | Tecnología | Qué mejora | Herramientas / infraestructura | Desbloqueo |
|---|---|---|---|---|
| EC-00 | **Recolección de semillas silvestres** | Base: semillas de las plantas del oasis; inicio del banco de semillas | Cesta, recipiente de almacenamiento seco | Base |
| EC-01 | **Siembra directa** | Plantación de herbáceas y plantas de cubierta sin vivero | Palo plantador, semillas | Práctica |
| EC-02 | **Compostaje básico** | Convierte subproductos orgánicos en abono; mejora la salud del suelo | Subzona de compostaje (montón delimitado) | Práctica |
| EC-03 | **Vivero de plántulas** | Germinación controlada; ahorra tiempo de sucesión natural; permite plantar árboles directamente | Bancales de germinación, sustrato preparado, agua controlada | Práctica |
| EC-04 | **Identificación de biomas potenciales** | El mapa muestra el bioma potencial de cada zona y qué especies son óptimas | Conocimiento botánico acumulado por colonos exploradores | Práctica |
| EC-05 | **Rotación de cultivos con leguminosas** | Restaura salud del suelo sin barbecho; fijación de nitrógeno pasiva | Semillas de leguminosas (trébol, alfalfa), bancales | Práctica |
| EC-06 | **Plantación por estratos** | Combinar estrato bajo + alto acelera la sucesión; el estrato bajo protege y nutre al alto | Vivero, colonos especializados | Investigador |
| EC-07 | **Vermicultura** | Compost en 1–2 estaciones (vs. 3–6); mayor calidad | Lombricera (activo funcional), lombrices, subproductos orgánicos | Investigador |
| EC-08 | **Herbario y banco de semillas formalizado** | Catálogo interno de especies conocidas; semillas no se mezclan con otros materiales | Biblioteca, pergamino, activo funcional herbario | Investigador [libro] |
| EC-09 | **Reforestación dirigida por bioma** | Colonos reforestadores priorizan automáticamente las especies óptimas sin instrucción manual | Vivero avanzado, herbario formalizado | Investigador [libro] |
| EC-10 | **Restauración de cuenca hídrica** | Plantar en cabeceras de cuencas aumenta infiltración y regulariza el caudal; reduce evaporación | Conocimiento hidrológico, vivero, terrazas | Investigador [libro] |

---

## Resumen de Criterio de Desbloqueo

| Tipo | Descripción |
|---|---|
| **Base** | Disponible desde el inicio. Sin requisito de práctica ni investigador. |
| **Práctica** | Se desbloquea automáticamente al superar el umbral de experiencia acumulada en el dominio. |
| **Investigador** | Requiere práctica previa + investigador asignado al dominio. |
| **Investigador [libro]** | Requiere práctica previa + investigador + libro específico encontrado en ruinas. Sin el libro, la tecnología no aparece como opción. |

---

## Nota sobre Herramientas Cruzadas

Varias tecnologías de un dominio desbloquean herramientas que mejoran la eficiencia en otros:
- **Metal → Madera**: sierra de arco, cepillo (requieren hojas metálicas)
- **Metal → Agricultura**: reja de arado, hoz de hierro, guadaña
- **Metal → Construcción**: cinceles de hierro para cantería
- **Metal → Medicina**: instrumental quirúrgico
- **Arcilla → Metal**: crisol refractario para fundición
- **Fibra → Exploración**: cuerdas de alta resistencia
- **Ganadería → Construcción**: tracción animal para mover materiales pesados

Estas dependencias cruzadas se gestionan desde los sistemas de herramientas (`tools.md`) y materiales (`materials.md`).
