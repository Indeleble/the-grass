---
titulo: Revisión previa de sesion/r652-auditoria-b (auditoría de diseño, sesión B)
sistema: investigacion
estado: borrador
fecha: 2026-12-22
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/base-cientifica-de-la-ecologia.md
  - docs/30-investigacion/auditoria-de-diseno/juegos-de-referencia.md
---

# Previa de `main...sesion/r652-auditoria-b`

Diff: dos documentos nuevos (608 líneas), solo en `docs/30-investigacion/auditoria-de-diseno/`. Cumple las reglas de la carpeta (borrador, etiquetas, fuentes con URL y fecha, límites declarados). Revisor de solo lectura (r653), sin dotnet (no hay código).

## Muestra comprobada en la web (2026-12-22)
Confirmadas: Rietkerk et al. 2004 (*Science* 305); Kéfi et al. 2007 (*Nature* 449:213-217; España, Grecia, Marruecos; ley de potencia que se pierde con el pastoreo); Berdugo et al. 2020 (*Science* 367:787-790; 20 atributos, tres fases a aridez 0,54/0,7/0,8; Maestre último autor); Bonet y Pausas 2004/2007 (cronosecuencia de 60 años; el capítulo de 2007 dice que la sucesión en esas condiciones semiáridas no incluye arbolado); Gómez-Aparicio et al. 2004 (nodrizas); Ricketts et al. 2008 (0,6 y 1,5 km, 23 estudios, 16 cultivos); Isbell et al. 2015 (46 experimentos, ~50 % frente a ~25 %, sin efecto en resiliencia); FAO, nopal naturalizado en 26 países y 180 t de agua/ha; tasa de 2 árboles/ha/año en campo abandonado (EJFR 2025); PC Gamer: RimWorld 74, Against the Storm 91. Sin fuentes inventadas en la muestra. No confirmado (no es defecto): Anno 1800 84 en PC Gamer.

## Hallazgos

1. **Medio. Base científica §5.3 «Introducción de especies» (línea 168), observación 1 (171) y Preguntas abiertas 1 (242).** El documento deja como [UNKNOWN] que *O. maxima* sea *O. ficus-indica* y lo atribuye a «una fuente balear». La ficha del MITECO de *Opuntia maxima* (catálogo nacional, RD 630/2013: https://www.miteco.gob.es/content/dam/miteco/es/biodiversidad/temas/conservacion-de-especies/opuntia_maxima_2013_tcm30-69846_v2_tcm30-69846.pdf) da *O. ficus-indica* como sinónimo y la describe como ampliamente naturalizada en las provincias mediterráneas. Escenario: la sesión C lee «DOC con matiz» y no ve que la especie clave de D23 es, con ese nombre, una exótica invasora del catálogo español. Arreglo: citar la ficha del MITECO, cerrar la pregunta 1 y reflejarlo en la fila D23 de §5.5.
2. **Medio. Base científica §5.1 «Umbrales» (113), §5.4 fila «Visible» (182) y §5.5.** Que el dibujo de las manchas indique el estado del suelo se presenta como hecho y como «lo más importante para el juego». Kéfi 2007 lo propone como posible señal de aviso («podría avisar»). Según el comentario que encontré, trabajos posteriores (Maestre y Escudero 2009) ven en la cobertura total un mejor predictor del funcionamiento que el patrón espacial. Escenario: la síntesis C adopta el patrón de manchas como lenguaje visual principal basándose en un consenso que no existe. Arreglo: marcarlo como HIP o «debatido» y citar la objeción.
3. **Medio. Juegos de referencia, Aprendizajes 3 (260).** «Ningún referente visto ata ecología local y supervivencia» choca con la propia ficha de Timberborn (199: las sequías obligan a guardar agua con presas, y la marea mala mata plantas y enferma a los castores) y con la de Manor Lords (161: la fertilidad del sitio limita la comida). La matriz (243) lo dice bien: «ninguno encadena agua, suelo, vegetación y fauna». Escenario: el resumen ejecutivo vende un hueco de mercado mayor que el real. Arreglo: alinear el punto 3 con la matriz y nombrar a Timberborn como precedente parcial.
4. **Menor. Base científica §5.1 «Sucesión» (90) y tabla de escalas (197).** «2 robles por hectárea y año»: en el estudio de la Nava del Conejo (Valdepeñas) la especie es la encina (*Quercus ilex*), tras 46 años de abandono. El mismo estudio da 22,7/ha/año con setos plantados y hasta 224/ha/año con posaderos vallados. Ese dato apoya directamente la estrategia de regeneración asistida y falta en §5.2. Arreglo: corregir la especie y añadir las dos cifras.
5. **Menor. Juegos de referencia, Terra Nil (192).** «Se termina en unas ocho horas» se atribuye a [J39], pero la reseña de Destructoid no lo dice. La cifra de 6-8 h es de TechRaptor, y la línea 193 da 2-5 h según Steam. Arreglo: citar la fuente de la cifra o dar el rango con las dos fuentes.
6. **Menor. Base científica §5.5, fila «Bosques funerarios» (223).** Atribuye a D36 una regla sobre el «efecto de los árboles que viven». D36 solo dice que el árbol se elige entre especies viables, que puede morir y que entonces se replanta (`descripcion-del-juego.md`, línea 27). El efecto ecológico viene de D28 («algo de ecología»). Arreglo: citar D28 + D36 y marcar la inferencia.
7. **Menor. Base científica, fuente C8 (259).** Pone «autores n. v.». Son Gómez-Aparicio, Zamora, Gómez, Hódar, Castro y Baraza, *Ecol. Appl.* 14(4): 1128-1138, DOI 10.1890/03-5084. Arreglo: completar la cita.

Lo que se afirma de la visión (D4, D5, D10, D12, D14, D23, D24, D26, D31, D32, D35, D37, D40, D41) coincide con `descripcion-del-juego.md`, salvo el hallazgo 6.

## Repaso (r656, 2026-12-22)
El commit `777d51b2` de `sesion/r652-auditoria-b` cierra los 7 hallazgos: 1 (ficha MITECO citada, pregunta cerrada, fila D23), 2 (manchas como [HIP] DEBATIDO con la objeción), 3 (punto 3 alineado con la matriz, Timberborn y Manor Lords como precedentes parciales), 4 (encina y cifras 22,7/224), 5 (fuente de las 6-8 h, TechRaptor), 6 (D28 + D36, inferencia marcada), 7 (cita C8 completa). Solo toca los dos documentos de la investigación.

Veredicto: APROBADA
Hallazgos abiertos: 0
