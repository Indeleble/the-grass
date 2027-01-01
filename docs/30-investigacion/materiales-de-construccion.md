---
titulo: Materiales de construcción — paredes de acequia y materiales vegetales
sistema: transversal
estado: borrador
fecha: 2027-01-01
relacionados:
  - docs/10-sistemas/agua/obras-hidraulicas/especificacion.md
  - docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md
  - docs/10-sistemas/produccion/procesos-y-subproductos/especificacion.md
  - docs/10-sistemas/produccion/mineria/especificacion.md
  - docs/10-sistemas/construccion/edificios/especificacion.md
  - docs/30-investigacion/canales-y-acequias-usos-2026-12-31.md
  - docs/30-investigacion/ideas-materiales-de-origen-vegetal.md
---
# Materiales de construcción

Propuesta para después del MVP. **No decide ni cambia nada.** Números entre corchetes: fuentes del final. **[C]**: cálculo propio. **[S]**: suposición mía, sin fuente, para ajustar jugando.

## En corto
1. **La pared son dos cosas: lo que aguanta y lo que sella.** La piedra aguanta pero deja pasar el agua; la arcilla sella pero no se sostiene en alto. Casi todo sale de combinar las dos.
2. **La tierra sola solo levanta unos 20 cm**, y no porque se caiga: más alta, ocupa demasiado ancho. Piedra, ladrillo y madera llegan a 1 m.
3. **La arcilla apisonada sella tanto como el hormigón** [1]. Es la mejora barata: ni horno, ni leña, ni cantera.
4. **El cáñamo y la paja son para edificios, no para el agua.** Mojados se pudren [9][10].
5. **Sin minería se puede casi todo, menos la cal.** Piedra y arcilla ya salen al excavar. La cal pide caliza, que hoy no está en el mapa.

## Lo que ya está decidido (no se vuelve a preguntar)
- Pared opcional, hasta 1 m, de piedra y tierra, genérica en el MVP; más alta, sobre un muro (obras hidráulicas, regla 3).
- Acequia de tierra o de piedra: la de piedra pierde menos; la de tierra cría verde en su orilla (regla 1). Infiltrar es un fin, no un defecto.
- Sin mantenimiento en el MVP (regla 11). El muro de piedra seca se deja preparado para filtrar.
- Ladrillo, adobe, cal y piedra labrada: catálogo futuro, hasta que algo los consuma (procesos, regla 14). Caliza: cuando la química la pida (minería, pregunta 19).
- Los muros de los edificios ya son de tierra y madera sobre cimiento de piedra (edificios, tipos de tramo).
- Techo tecnológico: química básica, con cal; sin industria química pesada (descripción, §7, D27).

## Tabla 1. Paredes y revestimientos de acequia
**Altura** = lo que sube la pared sobre el suelo. **Pérdida** = litros por m² mojado y día, pasados desde la tabla 2 de [1].

| Material | Altura propuesta | Pérdida (l/m²/día) | Mantenimiento | De qué se obtiene | Trabajo | Fuente |
|---|---|---|---|---|---|---|
| Tierra suelta | 0,2 m [C] | Franca 183-304; arena 163-792 | Alto: hierba, madrigueras, orillas caídas | Lo excavado en la propia acequia | El menor | [1][2][3] |
| Arcilla apisonada (sello) | 0,3 m sola [S]; más, sobre piedra o madera | Tierra compactada 3-24; suelo de arcilla 15-122 | Medio: se agrieta si se seca; no frena la hierba | Tierra con sustrato arcilla | Alto: por capas, húmeda y a pisón | [1][2] |
| Piedra seca | 1 m, con base de unos 0,5 m | Sin fuente; deja pasar el agua. Necesita sello | Bajo: recolocar piedras [S] | Roca picada, piedra suelta, ruinas | Alto | [4] |
| Piedra con mortero de cal | 1 m, con unos 0,5 m de grueso [C] | Sin dato propio; como el ladrillo [S] | Bajo: repasar juntas y grietas | Piedra, cal y arena | Alto: 1-1,25 jornadas de albañil por m³ (fuente floja) | [2][5] |
| Ladrillo cocido con mortero | 0,45 m con 23 cm de grueso; 1 m con unos 0,5 m [C] | 91 (462 la de tierra del mismo estudio) | Bajo: repasar el enlucido del lado del agua | Arcilla, leña y cal | Alto, más la cocción | [1][2][6] |
| Adobe (ladrillo crudo) | No, en contacto con agua | — | — | Arcilla y paja | — | [7] |
| Canalón de madera | 1 m, o más sobre caballetes | Sin cifra; gotea por las juntas, más si se seca | Alto: cada primavera, limpiar, reparar y taponar | Madera | Medio; ligero y rápido [S] | [8][12] |
| Hormigón de cal y teja molida | 1 m, con menos grueso [S] | Sin cifra; se usaba para sellar acueductos | Bajo [S] | Cal, restos de ladrillo o cerámica, grava | Alto, con encofrado de madera | [11] |
| Hormigón de cemento | 1 m | 2-163, según grietas | Bajo, pero cuando se agrieta pierde mucho | Cemento: fuera del techo tecnológico [C] | Alto | [1][2] |

**De dónde salen las alturas [C]:**
- **Tierra.** La FAO pide talud exterior de 2 a 1 y capas apisonadas de 5 cm; su ejemplo de 50 cm de alto ocupa unos 5 m de ancho [3]. En una celda de 2 m, con acequia de 50 cm y cresta de 30 (supuesta), caben unos 13-22 cm. **Ojo:** el borde debe quedar 20 cm sobre el agua, y el agua 10 cm sobre el campo para regar [3]: harían falta 30 cm. La tierra sola evita derrames, pero no hace un canal elevado; para eso está un terraplén ancho con la acequia encima.
- **Piedra y ladrillo.** El muro aguanta el empuje por su peso. Para no volcar, con margen de 1,5, el grueso debe ser la mitad de la altura del agua. Coincide con la regla de la piedra seca: base de 45 cm para 90 de alto [4], aunque esa regla es para sostener tierra. Dos paredes de 50 cm y 50 de acequia caben en la celda.
- **Madera.** No trabaja por peso, sino con armazón. Es la única que puede ir sobre patas sin muro debajo.

**Cuánto importa la pérdida [C].** Una acequia de 50 × 50 cm llena moja 1,5 m² por metro. En 1 km pierde al día 275-455 m³ en tierra franca, 137 en ladrillo y 5-37 en tierra bien compactada. El río en verano (6 l/s, según el estudio de usos) trae 518 m³ al día: **una acequia larga de tierra puede beberse más de medio río**. El 0,2 supuesto para la piedra frente a la tierra coincide con el ladrillo medido (91 / 462) y con la FAO, que da un ahorro del 60-80 % [2].

**Aviso de realismo:** revestir no garantiza nada. En canales medidos en Texas, los revestidos perdían de 48 a 360 l/m²/día y varios de tierra, de 6 a 68 [1]. Mandan el suelo y las grietas.

## Tabla 2. Materiales vegetales y de tierra para edificios
| Material | Para qué vale | Límite | Mantenimiento | De qué se obtiene | Trabajo y espera | Fuente |
|---|---|---|---|---|---|---|
| Cal con cáñamo | Relleno de muro y aislante; unos 330 kg/m³ | No carga peso: pide armazón de madera. Separado del suelo | Revoque de cal al exterior | Cañamiza (la parte leñosa del tallo) y cal, 1 a 2 en peso | Encofrar a mano; 2-4 semanas para coger fuerza | [9] |
| Paja con arcilla | Relleno de muro | No carga; una planta | Revoque | Paja y arcilla. **Sin cal ni horno** | Secado lento: mejor a principio de verano | [13] |
| Balas de paja | Muro grueso muy aislante | Siempre por debajo del 20 % de humedad | Revisar revoque y goteras | Paja seca | Rápido; pide buen alero y zócalo [S] | [10] |
| Adobe | Muro que carga, en seco | Pierde 4 veces su resistencia al pasar del 2 al 12 % de agua | Rehacer el revoque de barro a menudo; el de cal dura más | Arcilla, arena y paja | Secar al sol, sin leña | [7] |
| Mortero y revoque de cal | Unir piedra, proteger muros de tierra | La cal sola no fragua bajo el agua; con teja molida, sí | Bajo | Caliza y leña | Horno a unos 900 °C | [6][11] |
| Fibra de cáñamo o lino | Cuerda, armar el barro, taponar juntas de madera [S] | — | — | La otra parte del tallo | Enriado en agua | — |
| Tubo de tronco vaciado | Conducir agua enterrada | Gotea por las uniones; dura si está siempre lleno | Medio | Troncos rectos | Alto: barrenar | [14] |

**El cáñamo encaja muy bien con el juego:** de un tallo salen fibra (25 %) y cañamiza (42 %) [15]. **Cuentas de una hectárea [C]**, con 4 t de cosecha: 1,7 t de cañamiza, unos 15 m³ de muro. El edificio de ejemplo de la especificación lleva 9,6 m³ de tierra en los muros: una hectárea da para uno y medio. Pide además unos 2 m³ de caliza y 2,2 m³ de leña.

## Qué encaja sin minería
| Necesidad | Sin cantera | ¿Basta? |
|---|---|---|
| Piedra | La que sale al excavar y aterrazar, y las ruinas | Sí, para acequias y cimientos; escasa para muros grandes [S] |
| Arcilla | Al excavar en el sustrato de arcilla del meandro | Sí |
| Sellar acequias | Arcilla apisonada | Sí, es de lo mejor |
| Muros de edificio | Tierra, madera, paja con arcilla, adobe | Sí, sin cal |
| Ladrillo | Arcilla y leña: 0,6-1,6 m³ de leña por m³ de ladrillo [C, con 6] | Sí, pero se paga en bosque |
| Cal | Conchas: real e histórico donde faltaba caliza [16]. Cáscaras de huevo: cerca de un millón por hectárea de cáñamo [C] | **No** en un valle interior. Hace falta caliza |
| Hierro | Chatarra de las ruinas, en frío | Ya previsto |

**Lectura propia:** «sin minería» puede querer decir **sin pozos, galerías ni industria**, no «sin tocar piedra». Lo mineral saldría de obras que el jugador ya hace; lo vegetal sería lo que crece con la partida. La ceniza no sustituye a la caliza: no he encontrado fuente que la dé por cal de obra.

## Propuesta por fases
1. **MVP, sin cambios.** Pared genérica de piedra y tierra; acequias de tierra y de piedra.
2. **Pared por material, con lo que ya hay** (tierra, arcilla, piedra, madera; ningún recurso ni proceso nuevo): tierra hasta 0,2 m; arcilla como sello que se añade a tierra o piedra; piedra hasta 1 m; canalón de madera, que puede ir en alto. Cada uno, una fila en `data/` con altura máxima, grueso, pérdida, material y horas. Hay que ver si el cálculo del agua admite un canal con paso por debajo: pide ADR.
3. **Vegetales sin cal.** Paja con arcilla y adobe para edificios. Requiere cultivo que dé paja y que los materiales cambien el calor de la casa (edificios, decisión 12, ya lo prevé «cuando haya materiales diferentes de verdad»).
4. **Cal y horno.** Mortero, revoque, cal con cáñamo y ladrillo. El precio es la leña: cada horno compite con el bosque que se intenta recuperar.
5. **Hormigón de cal y teja molida.** Aprovecha ladrillos y cerámica rotos. Abre depósitos, sifones y paredes más finas.

**Desgaste, cuando exista el mantenimiento:** que cada material envejezca a la vista y a su manera: la tierra se llena de hierba, la arcilla se agrieta si se queda seca, la madera gotea al volver el agua, la piedra pierde juntas. Se ve, no se avisa de lo que podría pasar.

## Preguntas abiertas
1. **[PREGUNTA] ¿Qué significa «sin minería»?** (Abierta desde el 30-12.)
   - **A (recomendada):** sin minas ni industria. Piedra y arcilla salen de excavar y de las ruinas; una cantera pequeña a cielo abierto es posible, pero nunca el centro. Habría que revisar cuánto peso se da a la especificación de minería, ya aprobada.
   - B: la minería se queda como está aprobada.
   - C: ninguna extracción: sin cal, sin ladrillo y con la piedra justa.
2. **[PREGUNTA] ¿De dónde sale la cal?**
   - **A (recomendada):** de afloramientos de caliza que el mapa coloca en algunos sitios; encontrar uno abre un oficio nuevo.
   - B: solo de las ruinas, en cantidad limitada.
   - C: no hay cal: los vegetales van siempre con arcilla.
3. **[PREGUNTA] ¿Cómo se elige la pared?**
   - **A (recomendada):** el jugador elige el material y cada uno tiene su altura máxima; si el trazo la pasa, ese tramo no se puede construir y se ve en el perfil.
   - B: el jugador elige la altura y el juego pone el material más barato que la aguante.
4. **[PREGUNTA] ¿Hay hormigón?**
   - **A (recomendada):** sí, tardío y de cal con teja molida, como el romano. Sin cemento industrial.
   - B: también cemento, lo que obliga a subir el techo tecnológico.

## Lo que no he podido confirmar
Años que dura un canalón de madera; cuánto pierde la piedra seca o con cal; altura máxima oficial de una pared de ladrillo con agua; horas de trabajo fiables (la cifra de albañilería viene de documentos de terceros). Son valores de diseño por ajustar.

## Fuentes (consultadas el 2027-01-01; «extracto»: visto solo en el buscador)
- [1] Texas A&M, B-6218, tablas 1 y 2 (1 gal/pie²/día = 40,7 l/m²/día): https://gfipps.tamu.edu/files/2019/12/B-6218_Measuring-Seepage-Losses.pdf · [2] FAO, *Canals*, cap. 6, revestimientos: http://www.fao.org/4/ai585e/ai585e04.pdf · [3] FAO, *Canals*, anexo 2, terraplenes (el resguardo de 20 cm, solo extracto): http://www.fao.org/4/ai585e/ai585e07.pdf
- [4] Conservation Handbooks, muros de contención de piedra seca: https://conservationhandbooks.com/dry-stone-walling-introduction/retaining-walls-and-stone-hedges/retaining-walls/ · [5] Rendimientos de albañilería, normas indias recopiladas por terceros (extracto): https://www.scribd.com/document/230553418/Productivity-Rates
- [6] Practical Action, energía por horno (hornera tradicional, 3-8 MJ/kg): https://samplecontents.library.ph/en-practical_action/Construction/Clay%20bricks/KnO-100102_Sustainable%20small%20scale%20brick%20production/page3.html · Cal: 250 kg de leña por tonelada de caliza, que da algo menos de media de cal viva: https://www.lowimpact.org/posts/infoarticle/burning-lime/
- [7] Revisión sobre tierra estabilizada (extracto): https://link.springer.com/article/10.1007/s10706-020-01208-6 · [8] *Bisses* del Valais, limpieza y sellado en primavera (extracto): https://wiki.ubc.ca/Course:FRST370/Projects/The_bisses:_a_community-based_management_of_water_resources_in_Valais,_Switzerland
- [9] Hormigón de cáñamo: https://en.wikipedia.org/wiki/Hempcrete; densidad y mezcla, revisión de Barbhuiya y Das (extracto): https://repository.uel.ac.uk/download/01236c53598814be4c0703f15fce6e1e14ccd495bd43fcfb5dd4e4bb5ec54f2f/2035400/Revised-%20Hemp%20concrete%20-Cleaned%20Version.pdf · [10] BRANZ, balas de paja (extracto): https://www.branz.co.nz/documents/3974/BU530-Straw-bale-construction.pdf
- [11] Mortero romano con cerámica molida (extracto): https://www.cambridge.org/core/product/76A26D872FE7B429E7AAA5BC2A8EB3C0/core-reader y https://www.socminpet.it/files/download/vol-43/rispoli.pdf · [12] USDA, *Flumes and fluming*, juntas que se abren al secarse (extracto): https://www.archive.org/download/flumesfluming87bruc/flumesfluming87bruc.pdf
- [13] Código de California, paja con arcilla (extracto): https://gocodebook.com/library/us/ca/ca-residential-code/appendix-bi-light-straw-clay-construction/section-bi103-nonbearing-light-straw-clay-construction; secado, BRANZ 667 (extracto): https://www.branz.co.nz/documents/4080/Bulletin667_EARTH_BUILDINGS_1.pdf · [14] Tubos de madera (extracto): https://waterhistoryphl.org/?p=3568
- [15] Cáñamo en Yorkshire, 2021 (extracto): https://yorknorthyorks-ca.gov.uk/wp-content/uploads/2024/01/Yorkshire-Hemp-Supply-Chain-Map-Report-30-March-2021.pdf · [16] Cal de conchas, Universidad de Brighton (extracto): https://research.brighton.ac.uk/files/42471787/LWS_report_sb_wrc_FINAL.pdf
