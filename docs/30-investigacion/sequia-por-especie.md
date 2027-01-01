---
titulo: Tolerancia a la sequía y necesidad de agua por especie
sistema: ecologia/vegetacion
estado: borrador
fecha: 2026-12-22
relacionados:
  - docs/10-sistemas/ecologia/vegetacion/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
origen: investigación bibliográfica sin medidas propias (sesión r669-sequia), petición del usuario del 2026-12-22 («busco realismo»)
---

# Tolerancia a la sequía y necesidad de agua por especie

## Propósito
Contrastar con la literatura los parámetros de agua del catálogo del MVP (especificación de vegetación, «Catálogo del MVP» y F1, F2, F5; hoy τ, H, margen, raíz y daño solo están en la especificación, no en `data/ecology/vegetation/species.jsonc`) y proponer valores realistas. **No cambia la especificación ni `data/`**: todo valor de aquí es propuesta; si se adopta, va por `/propagate-design-change` (la especificación está aprobada). Contexto fijado por el usuario: el río baja en verano pero no se seca; la franja verde de 2–4 m junto a una zanja vale; la presa tiene que tener sentido (especies que piden mucha agua, y agua guardada para regar y beber).

Convención: **[D]** = dato de la fuente; **[I]** = inferencia de esta sesión. Fecha de consulta de todas las fuentes: 2026-12-22. Varias fuentes se han leído solo por su resumen o por extractos de búsqueda; la columna de confianza lo refleja.

## Cómo se comprime el tiempo
- El juego **no comprime la fisiología**: las tasas de vegetación son por día natural y cada paso diario aplica Δ = `factor_calendario` ≈ 6,09 días naturales (tiempo, regla 4). Un verano de 15 días de juego son ≈ 91 días naturales, que es lo que dura un verano real. [D: especificaciones de tiempo y vegetación]
- Por tanto, un plazo real se traduce dividiendo por 6,09: 3 semanas reales ≈ 3,5 días de juego; 1 año real = 60 días de juego.
- Consecuencia [I]: los valores de la literatura en días o años se pueden usar tal cual en `tau_humedad_dias`, `dano_estres_dia` y `recuperacion_vigor_dia`. Lo que sí se simplifica es el espacio: `alcance_raiz_m` es un radio **horizontal** sobre la rejilla (F1) y no hay capa freática bajo cada celda (el acuífero es un depósito por tramo; hidrología). La profundidad real de la raíz no tiene equivalente directo; se traduce en cuánta sequía de la celda tolera la especie (f_H con H_ef = 0) y en su memoria τ.

## Qué dice hoy el modelo (comprobación con los valores de la especificación)
- **Chopo separado del agua** (H_raiz = 10, τ = 60): H_ef baja de 100 a 20 (f_H = 0) en ≈ 132 días naturales (≈ 22 días de juego, más de un verano) sin ninguna señal; después, con `dano_estres_dia` 0,01 y v = 0, muere en ≈ 100 días naturales. Total ≈ 230 días naturales (≈ 38 días de juego). [I: cálculo con F1 y F5]
- **Realidad** (abajo): la copa se seca en **semanas** tras perder el agua, y el árbol entero muere en **1–3 años**, con muerte de ramas por medio. El modelo de hoy llega tarde a la señal y pronto a la muerte.
- `dano_estres_dia` es **global** (igual para chopo y nopal); la diferencia entre especies solo sale de f_H y τ.

## Hallazgos por especie
**Chopo (`chopo` / `poplar`).** Freatófito: en llanuras mediterráneas *Populus nigra* enraíza hondo en las gravas freáticas y sufre más que el fresno en años de nivel freático bajo [D: F2]. En un bosque de ribera catalán, chopo y aliso toman agua freática en primavera pero en verano su fuente principal es el agua del suelo, con freático a 0,6–2,2 m [D: F3]. Un descenso sostenido de ≈ 1 m del freático en arenas dio desecación de hojas y muerte de ramas **en tres semanas**; descensos graduales de ≈ 0,5 m no tuvieron efecto medible [D: F1]. En ribera de zona seca, el estrés crece por encima de ≈ 0,5 m de descenso por año y es máximo pasados ≈ 3 m [D: F4, solo resumen]. **Señal previa**: senescencia precoz (hojas amarillas en pleno verano) y «sacrificio de ramas» por cavitación, que reduce la transpiración y salva el resto; la muerte de la copa llega mucho antes que la del árbol [D: F5]. Rebrota de cepa y raíz [I: conocido del género; F5 lo sugiere para la copa].

**Sauce (`sauce` / `willow`).** Las plántulas de sauce son algo más vulnerables que las de chopo a un descenso brusco del agua [D: F6]; las de *Salix alba* tienen una mortalidad significativamente mayor que las de *P. nigra* con el mismo descenso [D: F7, Guilloy et al. 2011, *Wetlands*, verificado en la web]. Necesita más agua y más cerca que el chopo [I].

**Taray (`taray` / `tamarisk`).** Freatófito **facultativo**: tolera la sequía cuando no llega al freático y redistribuye agua entre capas con la raíz [D: F8]. En el Taklamakán su crecimiento no varió con el freático entre 5 y 24 m, y su potencial hídrico se afectó menos que el de *Populus euphratica* [D: F9]. Con el freático más hondo, menos intercambio gaseoso y más muerte de ramas, pero muy tolerante a la sequía [D: F8]. Rebrota con fuerza [I].

**Retama (`retama` / `broom`, *Retama sphaerocarpa*).** Raíz hasta **20 m** en el sureste semiárido español (frente a 3 m de *Anthyllis cytisoides*); saca agua de capas hondas y crece sobre todo cuando las de arriba están secas [D: F10, una sola parcela]. No muere de sequía estival en su hábitat [I].

**Romero (`romero` / `rosemary`).** En verano mediterráneo el potencial de madrugada baja a −3 MPa y el contenido relativo de agua al 42 %, con la fotosíntesis un 80 % menor; plantas muy estresadas, por debajo del 35 % durante tres meses, se recuperaron del todo con las lluvias de otoño [D: F11, por extracto]. Sin riego 40 días, el potencial de madrugada pasó de −0,4 a −1,3 MPa [D: F12, por extracto]. Es **germinadora, no rebrotadora**: la sequía reduce su reclutamiento, cobertura y tamaño tras un fuego, mientras las rebrotadoras apenas lo notan [D: F13].

**Tomillo (`tomillo` / `thyme`).** Sin dato cuantitativo de mortalidad por sequía encontrado. Matorral de raíz somera de zonas de verano seco; se comporta como el romero [I, confianza baja].

**Nopal (`nopal` / `prickly_pear`, *Opuntia ficus-indica*).** CAM con tejido de reserva: un mes después de empezar la sequía mantiene el 20 % de la absorción máxima de CO₂; a los dos meses pierde un poco de CO₂ al día; en tres meses de sequía el parénquima de reserva pierde el 50 % de su grosor y el clorénquima el 13 %; las raíces están a ≈ 15 cm y hace raíces nuevas en 24 h al mojarse el suelo [D: F14]. Los artejos jóvenes son más vulnerables [D: F15]. Sobrevive a un verano entero sin agua, sin morir [I].

**Junco (`junco` / `rush`).** Sin umbrales de freático encontrados para *Juncus acutus* ni *Scirpoides holoschoenus*; los *Juncus* toleran la sequía y la sal con osmolitos [D: F16]. Planta de orilla con rizoma: la parte aérea se agosta en la sequía y rebrota del rizoma [I, confianza baja].

**Plántulas de ribera.** Modelo de reclutamiento: el agua no debe bajar más de **2,5 cm por día** tras la germinación para que sobrevivan; con ≥ 6 cm por día murieron todas en otro estudio [D: F17, extracto]. Afecta a la germinación junto al agua (regla 16), no al MVP [I].

## Tabla de propuestas
`dano_estres_dia` por especie es un **campo nuevo** (hoy es global, 0,01): [PREGUNTA: aplicada la recomendada — pasarlo a la especie; si no se acepta, basta con τ y queda el defecto de «señal tarde, muerte pronto» en el chopo]. Días de muerte a v = 0 = 1 / `dano_estres_dia` (días naturales) y entre paréntesis en días de juego.

| Especie | Parámetro | Hoy en la spec | Propuesto | Por qué | Fuente | Confianza |
|---|---|---|---|---|---|---|
| chopo | `tau_humedad_dias` | 60 | **20** | Copa seca en ≈ 3 semanas tras perder el agua: H_ef llega a 20 en ≈ 44 días naturales (≈ 7 de juego, medio verano) | F1, F5 | media |
| chopo | `dano_estres_dia` | 0,01 (global) | **0,003** | Muerte del árbol en 1–3 años: ≈ 333 días naturales (≈ 55 de juego) a v = 0; ≈ 3 años a v = 0,10 | F1, F4, F5 | media-baja |
| chopo | H (%) y margen | 40–100, 20 | sin cambio | Coherente con freatófito que pierde la copa sin agua | F2, F3 | media |
| chopo | `alcance_raiz_m` | 15 | sin cambio | Sin dato de alcance lateral; la profundidad no se modela | — | baja |
| sauce | `tau_humedad_dias` | 45 | **15** | Más sensible que el chopo | F6, F7 | media-baja |
| sauce | `dano_estres_dia` | 0,01 | **0,004** | Muere antes que el chopo (≈ 250 días naturales, ≈ 41 de juego) | F6, F7 | baja |
| sauce | H (%) y margen | 50–100, 20 | **55–100, 15** | f_H = 0 con H_ef ≤ 40: solo vive con lámina o suelo muy húmedo al alcance; da sentido a la presa | F6, F7 [I] | baja |
| taray | τ / daño | 90 / 0,01 | 90 / **0,002** | Tolera la sequía sin freático; casi no muere de sed. **Sin efecto sobre la supervivencia:** con 5–100 y margen 10, f_H(0) = 0,5 > `v_estres` 0,15, así que hoy ya nunca recibe daño por sed; solo documenta la realidad | F8, F9 | media |
| retama | τ / daño | 90 / 0,01 | **150** / 0,01 | Raíz de 20 m: amortigua el verano entero; f_H(0) = 0,25 > `v_estres` 0,15 ya la deja vivir. **Sin efecto sobre la supervivencia:** τ 150 solo cambia el crecimiento (S_pot) | F10 | media |
| romero | H, τ, daño | 15–35, 20; 60; 0,01 | sin cambio | Vive en seco total (f_H(0) = 0,25 > `v_estres`) y se recupera en otoño, como en F11 | F11, F12 | media |
| romero | `rebrota` | no | sin cambio | Germinadora | F13 | alta |
| tomillo | todo | — | sin cambio | Sin dato | — | baja |
| nopal | `tau_humedad_dias` | 120 | sin cambio | Reserva de agua de meses | F14 | media |
| nopal | `alcance_raiz_m` | 3 | sin cambio | Raíz somera (15 cm) pero extendida; el radio horizontal de 3 m es plausible | F14 [I] | baja |
| junco | τ / daño | 20 / 0,01 | **10** / **0,005** | Se agosta pronto, el rizoma aguanta más | F16 [I] | baja |
| plántulas de ribera | — | — | nota para reforestación | 2,5 cm/día de bajada máxima | F17 | media |

`kc` (F9): sin cambio. La revisión de coeficientes de humedales y ribera de F18 es la fuente para citarlos; solo se leyó su portada.

## Qué cambia para el jugador [I]
- **Señales visibles**: con τ corto, un chopo o un sauce al que se le quita el agua amarillea y aclara la copa en el mismo verano (σ baja, «verde apagado, copa rala»), y tarda uno o dos años en morir. Da tiempo a reaccionar con una zanja o un riego: la señal llega antes que la muerte. Los secanos casi no cambian de aspecto.
- **La presa tiene sentido**: sauce, junco y chopo solo viven con agua al alcance de la raíz todo el verano; el río que baja pero no se seca mantiene su orilla, y la franja de 2–4 m de una zanja da sauces y juncos (alcance 8 m y 1 m). Sin agua guardada, esa franja se seca cuando la zanja se queda sin caudal.
- **Rebrote**: hoy solo hay rebrote tras la tala. En la realidad, un chopo, un sauce, un taray o una retama que pierden la copa por sed rebrotan de la cepa si vuelve el agua [I]. [PREGUNTA: ¿un árbol muerto de sed con especie `rebrota` pasa a «cepa viva» y rebrota al volver el agua, en vez de Muerta en pie? Sin aplicar: es un estado nuevo, decisión del usuario.]

## Fuentes
| Id | Referencia | URL | Leído |
|---|---|---|---|
| F1 | Scott, M. L.; Shafroth, P. B.; Auble, G. T. (1999). Responses of riparian cottonwoods to alluvial water table declines. *Environmental Management* | https://pubs.usgs.gov/publication/70021776 | extracto (403 al abrir) |
| F2 | Singer, M. B. et al. (2012). Isótopos en anillos de *Populus nigra* y *Fraxinus excelsior* en llanura mediterránea | https://www.st-andrews.ac.uk/~rjsw/all%20pdfs/Singeretal2012.pdf | extracto |
| F3 | Universitat de Barcelona, depósito (fecha no vista). Fuentes de agua de árboles de ribera mediterráneos | https://diposit.ub.edu/items/99bab96d-0b05-4a63-921b-9032aa56c846 | extracto |
| F4 | *Global Change Biology* Williams et al. (2022), DOI 10.1111/gcb.16376 (confirmado) | https://orca.cardiff.ac.uk/152309/1/gcb.16376.pdf | extracto |
| F5 | Rood, S. B.; Patiño, S.; Coombs, K.; Tyree, M. T. (2000). Branch sacrifice: cavitation-associated drought adaptation of riparian cottonwoods. *Trees* 14: 248–257 | https://doi.org/10.1007/s004680050010 | resumen |
| F6 | Amlin, N. M.; Rood, S. B. (2002). Comparative tolerances of riparian willows and cottonwoods to water-table decline. *Wetlands* 22: 338–346 | https://bioone.org/journals/wetlands/volume-22/issue-2/0277-5212(2002)022[0338:CTORWA]2.0.CO;2/COMPARATIVE-TOLERANCES-OF-RIPARIAN-WILLOWS-AND-COTTONWOODS-TO-WATER-TABLE/10.1672/0277-5212(2002)022[0338:CTORWA]2.0.CO;2.full | extracto |
| F7 | Guilloy et al. (2011), *Wetlands* 31: 1249–1261 (bajada brusca del freático: *S. alba* con más mortalidad que *P. nigra*; verificado en la web). El DOI 10.1007/s00468-009-0388-y (*Trees*) es otro ensayo, con plántulas de *Populus alba*; solo sirve como dato de bajada máxima junto a F17 | https://link.springer.com/doi/10.1007/s00468-009-0388-y | extracto |
| F8 | Facultative phreatophyte saltcedar, *Journal of Arid Land*, DOI 10.1007/s40333-013-0173-z; Nippert et al. (2010), *Oecologia* | https://link.springer.com/doi/10.1007/s40333-013-0173-z ; https://www.k-state.edu/ecophyslab/pdf's/Nippert%20et%20al.%202010%20Oecologia.pdf | extracto |
| F9 | Gries, D. et al. (2003). *Tamarix ramosissima* y *Populus euphratica* en el Taklamakán (citado en búsqueda) | https://core.ac.uk/download/151423088.pdf | extracto |
| F10 | *Hydrology and Earth System Sciences* 6: 913 (2002), balance hídrico de matorral en el sureste de España (autores no verificados) | https://hess.copernicus.org/articles/6/913/2002/hess-6-913-2002.pdf | extracto |
| F11 | Estudio de campo de romero en verano mediterráneo, *Planta* (DOI 10.1007/s004250050699; autores no verificados) | https://link.springer.com/doi/10.1007/s004250050699 | extracto |
| F12 | Ensayo de 40 días sin riego en romero y lavanda (Barcelona), *New Phytologist* (1999) | https://static.cambridge.org/content/id/urn:cambridge.org:id:article:S0028646X99004906/resource/name/S0028646X9900490Xa.pdf | extracto |
| F13 | Parra, A.; Moreno, J. M. (2018). Drought differentially affects the post-fire dynamics of seeders and resprouters in a Mediterranean shrubland | https://agris.fao.org/search/en/records/65de45d94c5aef494fdb6014 | resumen |
| F14 | Nobel, P. S. Ecophysiology of *Opuntia ficus-indica*, en FAO, *Cactus (Opuntia spp.) as forage* (2001) | https://www.fao.org/4/Y2808E/y2808e06.htm | leído |
| F15 | *Gayana Botánica* (2012), artejos jóvenes de *Opuntia* y sequía | https://revistas.udec.cl/index.php/gayana_botanica/article/download/4068/4006/8397 | extracto |
| F16 | Respuestas a sal y sequía de tres *Juncus* (Universitat Politècnica de València) | https://core.ac.uk/works/11762982 | extracto |
| F17 | Mahoney, J. M.; Rood, S. B. (1998). Streamflow requirements for cottonwood seedling recruitment — an integrative model. *Wetlands* 18 | https://www.waterboards.ca.gov/waterrights/water_issues/programs/bay_delta/docs/cmnt091412/sldmwa/mahoney_and_rood_1998.pdf | extracto |
| F18 | Pereira, L. S.; Paredes, P.; Espírito-Santo, D. (2024). Coeficientes de cultivo de humedales y vegetación de ribera. *Irrigation Science* | https://link.springer.com/content/pdf/10.1007/s00271-024-00923-9.pdf | portada |

## Preguntas abiertas
- **Decidido por el usuario, 2027-01-01:** cada especie aguanta la sequía a su manera (`dano_estres_dia` por especie, campo nuevo del esquema, y los valores de la tabla de propuestas), ajustable y a afinar jugando.
- **Decidido por el usuario, 2027-01-01:** un árbol muerto de sed de una especie que rebrota queda como cepa viva y rebrota si vuelve el agua (estado nuevo).
- [PREGUNTA: verificar en texto completo F1 y F18 antes de citar sus cifras en la especificación.]
- Los valores propuestos se calibran con el soak (CA-36) como el resto del catálogo (pregunta 14 de la especificación).
