---
titulo: Spike — ecología viva a escala del valle (vegetación y suelo que siguen al agua)
sistema: transversal
estado: borrador
fecha: 2026-12-22
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/rendimiento.md, docs/10-sistemas/ecologia/vegetacion/especificacion.md, docs/10-sistemas/mundo/suelo/especificacion.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/mundo/clima/especificacion.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/40-decisiones/adr-0006-entidades.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0013-humedad-y-acuifero.md, docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md, docs/40-decisiones/adr-0023-microclima.md, docs/30-investigacion/spike-bucle-entidades.md, docs/30-investigacion/spike-humedad-acuifero.md, docs/30-investigacion/spike-humedad-acuifero-b.md]
origen: nuevo (meta del MVP dada por el usuario el 2026-12-22; sesión en paralelo r663-spike-ecologia, sin usuario delante)
resultado: pendiente
---

# Spike: ecología viva a escala del valle

> **Estado: preparado, sin medir.** Esta ficha fija la pregunta, las opciones, la lista cerrada de medidas y los criterios **antes** de construir nada. No existe `prototypes/spike-ecologia-viva/` ni se ha ejecutado código. Lo marcado `[PREGUNTA: aplicada la recomendada …]` se ha escrito con la opción recomendada porque la sesión no tenía al usuario delante; el usuario puede cambiarlo antes de medir (después ya no, salvo anotando el cambio).

## Pregunta
¿Puede la vegetación de la especificación aprobada (plantas individuales más herbácea por celda) y el suelo, calculados una vez al día en la CPU sobre la humedad que ya publica el agua, reverdecer y morir según el agua en todo el valle de 4 km (y en el de 8 km como referencia) dentro de los 50 ms del cierre del día, con el mismo resultado en dos ejecuciones?

Tiene tres partes, cada una con sus medidas:
1. **Coste a escala.** ¿Cabe el paso diario real (no el sintético de SP-2) de suelo, plantas, herbácea y publicación de cobertura en el cierre del día, a 4 km con 10⁵ y 10⁶ plantas y a 8 km con 10⁶ y 10⁷?
2. **El fenómeno del MVP.** Con las fórmulas aprobadas y los valores propuestos, ¿salen solos los tres momentos de la meta del MVP: verdor en la orilla de una zanja, vegetación nueva alrededor de una presa por la infiltración, y plantas que necesitan agua todo el año y mueren en la estación seca si no hay presa?
3. **Hueco para el futuro.** ¿Cuánto cuesta añadir lo que pedirían la permacultura y la agricultura sintrópica (estratos, sucesión, poda y cobertura del suelo, asociaciones entre plantas vecinas) sobre la opción que gane, sin cambiar de modelo?

No es una pregunta de diseño: no se juzga si el resultado es divertido ni bonito (eso sería `/prototype`). La parte 2 solo comprueba que el fenómeno **aparece** con números; si se ve bien es cosa de la captura y del usuario.

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-veg-003 | Coste a escala: cientos de miles de plantas; si el paso diario cabe en el cierre del día o hay que repartirlo | Vegetación, «Pendiente de arquitectura». Marcado `resuelto` por ADR-0002 con la carga **sintética** de SP-2 (~85 ns por planta); ADR-0006, criterio 8, pide repetirlo con la planta real |
| TR-veg-001 | Representación de las plantas e índice espacial para raíz, sombra, copa, distancia mínima y dispersión | ADR-0006 (tabla), ADR-0015 D1 (índice): sin medir con las consultas reales de F1, F3 y F12 |
| TR-veg-002 | Rasterizado de las copas sobre la rejilla (también la copa menor que una celda) | `parcial`: el algoritmo es de vegetación y no está medido |
| TR-suelo-007 | Coste de la actualización diaria de suelo en todo el mapa | `parcial`: sin medir (ADR-0013, pregunta 13; `rendimiento.md`, «Pendiente») |
| TR-suelo-002 | Integración de las tasas lentas de F3 y F5 de suelo | `parcial`: sin fijar ni medir |
| TR-agua-017 | Lectura de la foto de H por suelo y vegetación en el cierre; subida de cobertura y consumo al núcleo de humedad por trozos sucios | ADR-0013 D8 y D9: la subida diaria con la herbácea cambiando en todo el mapa no se midió |
| TR-clima-003 | Foto del microclima con vegetación real (6 ms del cierre) | ADR-0023, criterios 3, 5 y 6 (solo se mide lo que vegetación le entrega: sumas de cobertura por celda de 8 m) |
| Meta del MVP (usuario, 2026-12-22) | Zanja con verdor, presa con infiltración y vegetación nueva, plantas que mueren en la estación seca sin agua | Memoria del proyecto; no hay TR. `[PREGUNTA] falta el TR` para `/create-architecture` |
| Permacultura y agricultura sintrópica (medio y largo plazo) | Estratos, sucesión, poda y cobertura, asociaciones | Meta del MVP; estudio en curso en otra sesión (`r664-permacultura`). `[PREGUNTA] falta el TR` |

## Decisiones que alimenta
- **No hay ADR propio de vegetación ni de suelo.** Hoy se reparten entre ADR-0006 (tabla de plantas), ADR-0015 (índice espacial), ADR-0013 (lectura de H), ADR-0008 (capas densas) y ADR-0002 (cierre del día). El spike dirá si hace falta un «ADR — paso diario de la ecología» (reparto de los 50 ms, dónde vive la herbácea, cómo se sube la cobertura al agua) o si basta con cerrar los criterios pendientes de los que ya existen.
- Las épicas de `ecologia/vegetacion` y `mundo/suelo`, que no existen todavía (`production/epics/` no las tiene): su primera historia de cableado y su reparto de presupuesto.
- La calibración de los valores propuestos de vegetación que la parte 2 toque (`tau_humedad_dias`, `dano_estres_dia`, `alcance_humedad_lateral_m`): el spike solo informa; cambiarlos es una propagación a especificaciones aprobadas.

## Restricciones
- **Premisas de `CLAUDE.md`:** `Simulation` en C# puro sin Godot; determinista con semilla inyectada; valores en `data/`; mods con especies nuevas por datos.
- **Vegetación (aprobada):** dos representaciones (regla 1): leñosas individuales con identificador, y herbácea por celda. Viabilidad continua, mínimo de factores (F3). Paso diario interno en la fase 3, tras hidrología y suelo (regla 24). Soluciones exactas de las tasas lentas (F1, F6, F8, F10). Tiradas por clave (regla 26, ADR-0005).
- **Suelo (aprobada):** `mo_pct` y `ph` por celda, salud derivada (F2), materia orgánica diaria (F3); lee el aporte y la cobertura de vegetación del día anterior.
- **ADR-0002:** cierre del día ≤ 50 ms de simulación con 10⁵ plantas, sin trocear; orden hidrología → suelo → vegetación → cultivos; mismo hash con 1 y con N hilos (particiones fijas).
- **ADR-0004:** `float` prohibido en `Simulation`; reales en `double` con `DetMath`; lo que se conserva (materia orgánica, madera) en enteros de unidad mínima con resto.
- **ADR-0006:** plantas en tabla SoA propia, filas en orden de identificador, sin índice id → fila; 33,6 B por planta en el banco sintético (la real tendrá más campos).
- **ADR-0008:** celda de 2 m (4 M de celdas a 4 km, 16 M a 8 km), trozos de 16×16; rejilla densa en la CPU ≤ 128 MB a 4 km y ≤ 512 MB a 8 km, **hoy ~104 / ~416 MB**: quedan unos 24 / 96 MB y cada capa densa nueva actualiza su tabla. `mo_pct` y `ph` ya están contados; las capas de la herbácea (h, biomasa seca, H_ef) **no**.
- **ADR-0013:** la humedad vive en la GPU junto al agua; suelo y vegetación leen una **foto de H** (`uint16`, 8 MB a 4 km) una vez al día; vegetación entrega cobertura y coeficiente de consumo por celda **por trozos sucios**. Hidrología es densa (100 % de trozos activos tras una tormenta).
- **ADR-0023:** el microclima tiene 6 ms de los 50 y lee la cobertura en celdas de 8 m.
- **Hidrología (aprobada):** la humedad lateral tiene como objetivo de calibración `alcance_humedad_lateral_m` = **2 m** (una celda) junto a un agua permanente (F7, CA-11).
- **Determinismo exigido:** misma semilla, mismos datos y mismos comandos → mismo hash en la misma máquina, con 1 y con N hilos. No se exige igualdad entre PCs.
- **Hardware objetivo:** `[PREGUNTA]` (abierto en R-04). **Máquina de medición:** la de los spikes anteriores (portátil i7-13700HX, 16 núcleos y 24 hilos, 32 GB, RTX 4070 Laptop 8 GB, Windows 11); se confirma con `dotnet --info` al medir.
- **Arranque:** normal. Las cuatro especificaciones (vegetación, suelo, hidrología, clima) están aprobadas. El spike se **prepara** en paralelo por decisión del usuario del 2026-12-22 (orden del MVP, punto 4) y se mide cuando el usuario lo diga.

### Lo que este spike no mide
- **El agua superficial moviéndose** (zanja que se llena, presa que embalsa): es el punto 3 del orden del MVP y ya tiene sus spikes. Aquí la lámina es una **entrada prescrita** por escenario y estación (dónde hay agua y cuánta), no un resultado. Si la zanja o la presa reales dieran otra lámina, cambia la entrada, no el modelo.
- **El render de la vegetación** (SP-8, ADR-0017 y 0018): solo se saca una imagen de comprobación de la parte 2, sin presupuesto de fotograma.
- **El coste de la humedad en la GPU** (SP-7 y SP-7b). Se usa su gemela de CPU para producir H; su coste no cuenta en las medidas del cierre.

## Opciones
### A. La especificación tal cual: plantas individuales + herbácea por celda, densa y diaria, en la CPU
- **Qué es:** tabla de plantas (ADR-0006) recorrida en orden de identificador con particiones fijas; herbácea y suelo como capas densas recorridas enteras cada día; cobertura y consumo recalculados y subidos enteros cada día.
- **Origen:** vegetación reglas 1 y 24; ADR-0002, 0006 y 0013.
- **Ganaría si:** cabe en el cierre a 4 km con 10⁵ plantas (el objetivo aprobado) y con 10⁶ con hilos.
- **Se descarta si:** suelo + vegetación superan su parte de los 50 ms a 4 km con 10⁵ plantas y 8 hilos.
- **Dependencias:** ninguna.
- Es **la opción más simple que podría bastar** y la única que no toca ningún documento aprobado.

### B. Como A, pero la capa por celda solo trabaja donde algo cambia
- **Qué es:** las plantas, igual que en A. La herbácea y el suelo se actualizan por **trozo** solo si el trozo está «despierto»: su H cambió más que una tolerancia desde la última vez, tiene copas, recibió un comando o no ha llegado a su objetivo. Un trozo dormido acumula días y, al despertar, aplica de golpe el Δ acumulado (las fórmulas son soluciones exactas con entradas constantes: F8, F10, suelo F3). La cobertura solo se sube al agua en los trozos que cambiaron.
- **Origen:** análisis propio; la forma «dispersa» que TR-suelo-007 ya nombraba. ADR-0013 midió que la **humedad** no se puede hacer dispersa (100 % de trozos activos tras una tormenta); aquí la hipótesis es que la herbácea sí, porque en el erial seco de verano y en el invierno la mayor parte del mapa está en su objetivo.
- **Ganaría si:** A no cabe (sobre todo a 8 km) y la fracción de trozos despiertos es baja la mayor parte del año.
- **Se descarta si:** en primavera y tras cada tormenta despierta casi todo (el peor día cuesta lo mismo que A y el cierre no se puede trocear), o si la tolerancia cambia el resultado frente a A más de lo que fija el criterio E2.
- **Dependencias:** ninguna. **Toca documentos aprobados:** la regla 24 de vegetación dice «actualiza la herbácea de cada celda» cada día; habría que precisar que el resultado es el mismo dentro de una tolerancia.

### C. Como A, pero la capa por celda repartida en varios días por bandas fijas
- **Qué es:** cada día se actualiza 1 de cada k trozos (por su índice, calendario fijo) con Δ = k días; las plantas, a diario. Coste del cierre plano y previsible, k veces menor en la parte por celda.
- **Origen:** análisis propio; es la misma idea con la que ADR-0013 repartió la humedad en el día.
- **Ganaría si:** A no cabe y B tiene días malos. Es determinista por construcción (el calendario sale del número de día).
- **Se descarta si:** el retraso de hasta k días en que la hierba reaccione se nota (criterio E2) o crea bandas visibles.
- **Dependencias:** ninguna. **Toca documentos aprobados:** como B, la regla 24.

### D. Todo por celda, sin individuos (referencia de coste; contradice lo aprobado)
- **Qué es:** cada celda guarda, por especie leñosa presente, una densidad y un tamaño medio; no hay plantas con identificador.
- **Origen:** es lo que hacen muchos juegos de terreno vivo; propuesta nueva aquí.
- **Ganaría si:** A, B y C no llegan a 8 km con 10⁷ plantas: su coste no depende del número de plantas.
- **Se descarta si:** A, B o C caben. **Contradice** la regla 1 de vegetación (individuos que se talan, rebrotan y recuerdan su cepa), el árbol del difunto (D36) y ADR-0006. Se mide **solo su coste**, como suelo de referencia, para saber cuánto se paga por tener individuos; no se propone.
- **Dependencias:** ninguna.

### No medidas (descartadas por análisis)
- **Herbácea y suelo en la GPU junto a la humedad.** Evitaría leer H para la capa por celda, pero las plantas la necesitan igual en la CPU, exige otra gemela entera y otro núcleo, y la herbácea solo cambia una vez al día. Solo tendría sentido si A, B y C fallan a 4 km: iría a un spike propio.
- **Mixta por tamaño** (individuos para árboles, «rodales» por celda para matas y plántulas). Es el camino natural si el número de plantas pequeñas se dispara con la dispersión; se anota como salida para 8 km y para el futuro, y se decide con el dato de cuántas plántulas genera un valle restaurado (medida F5).

## Hipótesis del análisis propio (se comprueban al medir)
Cuentas hechas con las fórmulas y los valores propuestos de las especificaciones; ninguna está medida.

| # | Hipótesis | De dónde sale |
|---|---|---|
| H1 | **La raíz manda en el coste por planta.** F1 pide la mayor H en un radio de `alcance_raiz_m` × `S_raiz`: un chopo adulto (15 m) lee unas 177 celdas al día; SP-2 midió 85 ns por planta con una carga que no hacía eso. Con 10⁵ plantas, la planta real costará entre 3 y 10 veces más que la sintética | F1; SP-2 M2 |
| H2 | **La capa por celda cuesta más que las plantas a 4 km.** 4 M de celdas con herbácea (F8) y suelo (F3) son del orden de 40–80 ms en un hilo y 8–15 ms con hilos; a 8 km, cuatro veces más: A no cabe a 8 km | F8, suelo F3; SP-2 (clima y suelo sintéticos bajan 4–5x con hilos) |
| H3 | **No hace falta una exponencial por celda.** Con Δ y tasa iguales para todas las celdas, e^(−r·Δ) se calcula una vez al día; por planta sí hace falta una (F6 depende de v y σ) | F8, F10, F6; ADR-0004 (`DetMath.Exp`) |
| H4 | **La herbácea ensucia todos los trozos casi todos los días**, así que la subida de cobertura al agua «por trozos sucios» (ADR-0013 D9) es en la práctica una subida completa diaria (8–16 MB a 4 km) salvo con B o C | F8; ADR-0013 D9 |
| H5 | **La franja verde de una zanja mide una o dos celdas (2–4 m) por lado.** La herbácea solo lee la H de su propia celda y la humedad lateral se calibra para llegar a 2 m. Las leñosas llegan más lejos por la raíz (chopo, hasta 15 m) | Hidrología F7 y CA-11; vegetación F1 y F8 |
| H6 | **Un solo verano sin agua no mata a un chopo con los valores propuestos.** Con `tau_humedad_dias` 60, tras los ~91 días naturales del verano H_ef baja de 100 a unos 22: la viabilidad solo cae bajo `v_estres` al final y el vigor apenas baja; al volver el agua se recupera en pocos días de juego. Harían falta dos veranos secos seguidos o un `tau` menor | F1, F2, F5 (ejemplos de la propia especificación) |
| H7 | **Lo nuevo que aparece junto a la presa tarda años y depende de que haya adultas cerca.** La dispersión es anual y con radio de decenas de metros (taray: 30 m, 15 propágulos, probabilidad 0,03): si la presa está a más de eso del soto, no nace nada leñoso; la herbácea sí, en días | F12 |
| H8 | **Las capas de la herbácea no caben sin más en el tope de memoria de la rejilla.** h, biomasa seca y H_ef en `uint16` son 24 MB a 4 km, justo lo que queda hasta los 128 MB | ADR-0008 (tabla de capas) |
| H9 | **El hueco para el futuro cuesta poco en datos y algo en consultas.** Estratos y sucesión ya salen de la altura y la sombra (F3); la poda es un comando como talar con otro tamaño de destino; la cobertura del suelo (acolchado) es una capa por celda más; las asociaciones son una lectura de vecinas por planta, del mismo tipo que la sombra | Vegetación reglas 3, 14 y 21; F3 |

## Métricas y criterios (fijados el 2026-12-22, antes de medir)
`[PREGUNTA: aplicada la recomendada — tabla escrita sin el OK del usuario; debe darlo antes de medir]`

Lista cerrada. Como mucho 3 pasadas por medida (1 en las de varios años de juego); se informa mediana y máximo. Build `Release`, calentamiento, misma semilla y misma carga para todas las opciones. Lo que no está en la lista no se mide: va a «Pendiente».

**Cargas de coste** (iguales para A, B, C y D): valle de la base a 2 m; plantas repartidas con la condición de colocación de la especificación más un «valle restaurado» sintético (bandas de ribera densas, laderas con matorral); catálogo del MVP (8 especies) con los valores propuestos. Tres días tipo: **verano seco** (casi nada cambia), **día después de una tormenta de primavera** (todo cambia) y **día de dispersión**.

### Parte 1 — coste
| # | Métrica | Unidad | Cómo se mide | Escala | Criterio | Origen del criterio |
|---|---|---|---|---|---|---|
| P1 | Paso diario de las plantas (H_ef con raíz, viabilidad con sombra, vigor, tamaño, muerte, descomposición) | ms; ns por planta | `Banco.dll plantas --hilos 1,8,24` | 10⁵, 10⁶ (4 km); 10⁶, 10⁷ (8 km) | Dato, desglosado por fórmula. Se compara con los 85 ns de SP-2 (H1) | ADR-0006, criterio 8 |
| P2 | Capa por celda: suelo (F2, F3, F5) + herbácea (F8, F10) | ms | `Banco.dll celdas --opcion a,b,c --hilos 1,8,24` | 4 km, 8 km; los tres días tipo | Dato por opción; en B, además, % de trozos despiertos por día a lo largo de un año | TR-suelo-007 |
| P3 | Cobertura, consumo y aporte: rasterizado de copas (F7), F9, F10 y sumas por celda de 8 m para el microclima | ms | `Banco.dll publicar` | ídem P1 | Dato | TR-veg-002, ADR-0023 |
| P4 | **Suma P1 + P2 + P3 en el peor de los tres días** | ms | suma de las anteriores, 8 hilos | 4 km, 10⁵ plantas | **≤ 30 ms** `[PREGUNTA: aplicada la recomendada — no hay reparto aprobado de los 50 ms; 30 deja 6 al microclima, 3 a la foto de H y 11 a colonos, cultivos y lo demás]`. Con 1 hilo: dato | ADR-0002 P9 (50 ms con 10⁵ plantas); el reparto está abierto (ADR-0013, pregunta 13) |
| P5 | Ídem P4 | ms | ídem | 4 km con 10⁶; 8 km con 10⁶ y 10⁷ | Dato (no hay presupuesto aprobado de 8 km ni de 10⁶ plantas). Se informa qué opción queda bajo 30 ms y bajo 50 ms | `rendimiento.md` (8 km es referencia) |
| P6 | Día de dispersión: propágulos, distancia mínima con el índice espacial, altas | ms | `Banco.dll dispersion` | 10⁵ y 10⁶ adultas | Dato; se informa si ese día (cuatro al año como mucho) cabe en los 50 ms | F12; ADR-0015 D1 |
| P7 | Datos que salen hacia el agua cada día: trozos sucios de cobertura y consumo | % de trozos; MB | contador en `publicar` | 4 km, un año | Dato por opción (H4) | ADR-0013 D9 |
| P8 | Memoria: bytes por planta real; capas densas nuevas (herbácea, índice de copas) | B; MB | `Banco.dll memoria` | 4 km, 8 km | Capas densas nuevas **≤ 24 MB a 4 km y ≤ 96 MB a 8 km** (lo que queda del tope); bytes por planta: dato | ADR-0008 D9; ADR-0006, criterio 8 |
| P9 | Coste de la opción D (todo por celda) | ms | `Banco.dll celdas --opcion d` | 4 km, 8 km | Dato de referencia | — |

### Parte 2 — el fenómeno (escenario de prueba, abajo)
Se mide solo con la opción A (es la de la especificación); las demás se comparan con ella en E2.

| # | Métrica | Unidad | Cómo se mide | Criterio | Origen del criterio |
|---|---|---|---|---|---|
| F1 | **Zanja: contraste.** Cobertura verde de la herbácea (h) al final del verano en las celdas a ≤ 2 m de la zanja frente al erial a ≥ 20 m | h, 0–1 | `Banco.dll escenario zanja --anios 3` | Orilla **≥ 0,5** y erial **≤ 0,1** al final del verano del año 1 `[PREGUNTA: aplicada la recomendada]` | Vegetación, fantasía («hierba que no se agosta») y F8 |
| F2 | **Zanja: anchura** de la franja con h ≥ 0,5 al final del verano, por sustrato (limo, arena, grava) | m por lado | ídem | **Dato** (H5). `[PREGUNTA]` qué anchura espera ver el usuario (pregunta 3) | Hidrología CA-11 (2 m) |
| F3 | **Presa: infiltración.** Radio en que H supera el umbral de seco al final del verano alrededor del embalse, y h en él | m; h | `Banco.dll escenario presa --anios 10` | Dato; h ≥ 0,5 en la corona de 2 m `[PREGUNTA: aplicada la recomendada]` | Ídem |
| F4 | **Presa: vegetación nueva.** Leñosas nacidas solas (sin plantar) a ≤ 30 m del embalse | nº y año de la primera | ídem | **≥ 1 antes del final del año 3** con un soto adulto a ≤ 30 m `[PREGUNTA: aplicada la recomendada]`; sin soto cerca: dato (H7) | Vegetación, momento de referencia («al tercer año») |
| F5 | Plantas totales del valle tras 10 años con zanja y presa | nº por especie y etapa | ídem | Dato (alimenta la escala de la parte 1 y la opción mixta) | TR-veg-003 |
| F6 | **Estación seca, con presa.** Chopos y sauces jóvenes cuya raíz solo alcanza el agua del embalse: vivos tras 3 años con un año seco en medio | % vivos | `Banco.dll escenario seca --presa si` | **≥ 90 %** `[PREGUNTA: aplicada la recomendada]` | Meta del MVP |
| F7 | **Estación seca, sin presa.** Las mismas plantas, con el cauce sin agua durante el verano | % muertos y cuándo | `… --presa no` | **≥ 50 % muertos antes de la primavera siguiente al primer verano sin agua** `[PREGUNTA: aplicada la recomendada]`. Si no se cumple, se informa cuántos veranos hacen falta (H6) | Meta del MVP («mueren en la estación seca») |
| F8 | Sensibilidad de F6 y F7 a dos valores, dentro de su rango seguro: `tau_humedad_dias` (60, 30, 15) y `dano_estres_dia` (0,01, 0,02, 0,04) | % | 9 ejecuciones de `seca` | Dato: qué combinación cumple F6 y F7 a la vez. **No se prueban más valores** | Vegetación, Parámetros |
| F9 | Bucle con el agua: cuánto cambia la infiltración y la evaporación de la orilla cuando la orilla reverdece (cobertura → hidrología F2 a F4) | % frente a cobertura fija | `escenario zanja` con y sin realimentación | Dato; **el balance de agua es exactamente 0** | Pilar 1; ADR-0013 D3 |

### Parte 3 — hueco para el futuro
Solo coste, sobre la opción que gane la parte 1 (o A si empatan). Nada de esto es diseño: son cargas sintéticas con la forma de lo que pedirían.

| # | Métrica | Cómo se mide | Criterio |
|---|---|---|---|
| X1 | **Asociaciones:** una lectura por planta de las vecinas en 5 y 10 m (especie y tamaño) que modifica su viabilidad | `Banco.dll futuro --vecinas 5,10`, 10⁵ y 10⁶ plantas | Dato: ms añadidos a P1 |
| X2 | **Cobertura del suelo (acolchado):** una capa por celda más que frena la evaporación y se pudre hacia el suelo | `Banco.dll futuro --acolchado` | Dato: ms añadidos a P2 y MB añadidos a P8 |
| X3 | **Poda:** 10 % de las plantas podadas en un día (tamaño menor, biomasa al suelo de su celda) | `Banco.dll futuro --poda` | Dato; el balance de masa es exactamente 0 |
| X4 | **Catálogo grande:** 8, 50 y 200 especies con el mismo número de plantas | `Banco.dll plantas --especies 8,50,200` | Dato: P1 no debe depender del número de especies (± 10 %) `[PREGUNTA: aplicada la recomendada]` |
| X5 | **Densidad sintrópica:** una parcela de 1 ha con 4 estratos a 1 planta por m² (10⁴ plantas en 2.500 celdas) | `Banco.dll futuro --denso` | Dato: coste por planta frente a P1 (la sombra y la distancia mínima crecen con la densidad) |

### Determinismo y exactitud (todas las opciones)
| # | Métrica | Cómo se mide | Criterio | Origen |
|---|---|---|---|---|
| E1 | Hash del estado (plantas, herbácea, suelo) tras 1 año de juego | dos ejecuciones con la misma semilla; 1, 8 y 24 hilos | **Idéntico** en todas | ADR-0002 D11; ADR-0006, criterio 4 |
| E2 | Diferencia de B y C frente a A tras 3 años en el escenario de la zanja | máx. \|h_B − h_A\| por celda; plantas vivas | **h ≤ 0,02** en toda celda y **mismas plantas vivas y muertas** `[PREGUNTA: aplicada la recomendada — 0,02 es el piso de CA-28 de hidrología]` | Hidrología CA-28 (por analogía) |
| E3 | Conservación: materia que pierden las plantas muertas y la herbácea seca = materia que recibe el suelo | suma en unidad mínima | **Exactamente 0** de diferencia | Vegetación F10 (pilar 3); ADR-0004 |
| E4 | Invariante de calendario: mismo valle tras 2 años naturales con 10, 15 y 90 días por estación | h media y plantas vivas | Dispersión de h media **≤ 0,02**; plantas vivas ± 2 % `[PREGUNTA: aplicada la recomendada]` | `partida/tiempo`, regla 4 |

Cambios posteriores a los criterios: ninguno.

## Escenario de prueba (parte 2)
Un tramo de valle de **1 km × 1 km a 2 m** (250.000 celdas), el generador de la base (`base/cargas/valle/`), con sustratos por franjas: cauce de grava, llanura de limo y arena, ladera de grava. Clima: el año tipo de la especificación de clima (lluvia en tormentas de primavera y otoño, ET0 por estación), 15 días por estación; el año 2 es seco.

- **Lámina prescrita** (no hay agua superficial simulada): el cauce lleva agua todo el año **salvo en verano**, cuando queda seco `[PREGUNTA: aplicada la recomendada — el río de la especificación no se seca del todo en un año normal; aquí se fuerza para probar la muerte por estación seca]`.
- **Zanja:** una línea de celdas de 300 m con lámina permanente (se supone tomada aguas arriba) que cruza la llanura de limo y un tramo de arena y otro de grava.
- **Presa:** un embalse de unos 50 × 80 m en el cauce, con lámina todo el año; variante sin presa.
- **Vegetación inicial:** la de la condición de colocación (soto de chopo, sauce y taray en la orilla; matas en el erial), más dos grupos plantados a propósito: 50 chopos y sauces jóvenes junto al futuro embalse (a 4–12 m) y 50 iguales en una orilla sin embalse.
- **Humedad:** la gemela de CPU del núcleo de humedad (ADR-0013), con la cobertura y el consumo que publique la vegetación del día anterior.
- Duración: 3 años (zanja, estación seca) y 10 años (presa).
- **Variante MVP (sin lluvia, años normales):** cada escenario (zanja, presa y estación seca) se ejecuta además con el clima de la partida del MVP: sin lluvia (`AbsentRain`), todos los años normales (`AbsentYearType`, sin año 2 seco) y la estación seca sin lluvia que recomienda el plan del MVP (r662, pregunta 3). F1, F3, F6 y F7 se miden en las dos variantes y se informan por separado: con lluvia es el año tipo de la especificación; sin lluvia es lo que verá el jugador en el MVP, y cuenta para el veredicto. En la variante sin lluvia, F7 se mide sin año seco aparte (el verano ya es seco). `[PREGUNTA: aplicada la recomendada — el revisor (previa-r663) señaló que el escenario no se parecía al MVP; el usuario puede quitar la variante antes de medir]`

## Plan
`[PREGUNTA: aplicada la recomendada — plan sin el OK del usuario]`

- **Se construye** (consola .NET 8, sin Godot, en `prototypes/spike-ecologia-viva/`, que **no existe todavía**; se crea con `prototypes/base/scripts/nuevo-spike.ps1 -Slug spike-ecologia-viva -Partes banco,valle` cuando el usuario lo apruebe):
  1. Tabla de plantas SoA con los campos reales de la especificación y un índice espacial por trozos (la forma de ADR-0015 D1).
  2. Paso diario de plantas con F1 a F7 y F9 a F12, tal como están escritas, con `double` y una exp determinista copiada (la de SP-4, como hizo SP-7b).
  3. Capas por celda: suelo (F2, F3, F5) y herbácea (F8), en las variantes A, B y C; la variante D solo como bucle de coste.
  4. Gemela de humedad: **copiada** de `prototypes/spike-humedad-acuifero-b/sim/` (pieza fuera de la base; sus defectos conocidos se anotan en la ficha: recarga un 8–9 % baja en grava, sin caras cerradas ni tope del acuífero).
  5. Los tres escenarios de la parte 2 y las cinco cargas de la parte 3.
  6. `scripts/medir-ecologia.ps1`: lanza toda la tanda una vez y escribe en `resultados/`. Una imagen PNG por escenario (h por celda y plantas por estado) como comprobación, sin Godot.
- **Se corta:** agua superficial, GPU, render, guardado y carga, comandos de talar y plantar del jugador (las plantas del escenario se colocan al empezar), cultivos, fruta del nopal, microclima (solo se cuentan las sumas que se le entregan; helada y calor se desactivan), acuífero, mods, robustez y validación de datos.
- **Orden** (primero lo que puede descartar opciones): P2 y P1 a 4 km (si A cabe con margen, B y C solo se miden a 8 km) → P3, P4, P8 → E1, E3 → escenarios F1–F9 → E2, E4 → P5, P6, P7, P9 → X1–X5.
- **Tiempo máximo:** **dos sesiones** (una de construcción y coste, otra de escenarios y futuro) `[PREGUNTA: aplicada la recomendada]`. Si se agota, se cierra con lo medido como PARCIAL.
- **Código:** `prototypes/spike-ecologia-viva/` · **Salidas:** `prototypes/spike-ecologia-viva/resultados/`.

### Coste estimado de hacerlo
Estimación propia, por comparación con el alcance de los spikes de tamaño parecido (SP-2, SP-7, SP-7b). No se ha consultado `production/informes/metricas/uso-de-sesiones.csv`: la principal puede afinar el coste en tokens con sus filas.

| Qué | Estimación |
|---|---|
| Sesiones | 2 sin ventana, en Opus (los spikes van en Opus), más una revisión corta de `technical-director` y `world-builder` al cerrar |
| Código desechable | Unas 2.500–3.500 líneas de C# (la mitad, fórmulas ya escritas en la especificación) |
| Tiempo de máquina | Coste: minutos. Escenarios: 3 y 10 años de juego (180 y 600 días) a 1 km con la gemela de humedad: del orden de 1–2 s por día de juego, unos 30–40 min toda la tanda con la sensibilidad F8. **Sin otra sesión compilando** mientras mide |
| Riesgo de alargarse | Medio. Lo que más puede crecer: el rasterizado de copas (F7) y hacer que la gemela copiada acepte cobertura por celda |
| Qué no gasta | No toca `src/`, `data/` ni documentos aprobados |

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|
| — | — | — | — | Sin ejecuciones: spike preparado, no medido |

## Resultados
NO MEDIDO — el spike está preparado y espera el OK del usuario a los criterios y al plan.

## Conclusión
Resultado: pendiente.

## ADR propuesto
Pendiente de los resultados. Candidato: «ADR — paso diario de la ecología (suelo y vegetación)», transversal, con TR-veg-003, TR-veg-002, TR-suelo-007 y TR-suelo-002; alternativas A, B, C (y D como referencia). No lo escribe este spike.

## Preguntas nuevas
Ver «Preguntas abiertas».

## Revisión
Autorrevisión de la preparación (sin subagentes, por la regla de ahorro):
- **¿La medición será justa?** A, B y C comparten plantas, cargas y semilla; solo cambia cómo se recorre la capa por celda. D recibe menos esfuerzo (solo un bucle de coste) y se dice. El peor día (tras una tormenta) entra en el criterio, no solo la media.
- **Lo más débil:** (1) la lámina prescrita: la parte 2 demuestra que la vegetación responde al agua, no que la zanja y la presa reales den esa agua; (2) los valores propuestos de las especies son análisis propio sin calibrar, así que un «no cumple» en F4, F6 o F7 puede ser de calibración y no del modelo (por eso F8 existe y está acotada); (3) una sola máquina de gama alta.
- **No leído:** `agricultura/cultivos`, `agua/riego` y `agua/obras-hidraulicas` (NOT ASSESSED para ellas); de clima, solo los encabezados y las reglas del año.

## Preguntas abiertas
En lenguaje llano, para el usuario. Las siete primeras son las que conviene contestar antes de medir.

1. **¿Mides ya o esperas a ver la zanja y la presa con agua de verdad?** El spike puede hacerse ahora «pintando» dónde hay agua, sin esperar al punto 3 del plan del MVP. Recomendado: hacerlo ahora; lo que diga sobre coste no cambia, y lo que diga sobre el verdor se repite barato cuando el agua real exista. `[PREGUNTA]`
2. **¿Cuántas plantas tiene que aguantar el valle?** La arquitectura se diseñó para 100.000 plantas a 4 km y se probó con cargas inventadas hasta 10 millones. Un valle reverdecido, y más con plantación densa de estilo sintrópico (una planta por metro cuadrado en las parcelas), puede pasar de un millón. Recomendado: exigir 100.000 dentro del presupuesto (lo aprobado), y pedir que 1 millón funcione aunque sea con todos los núcleos. `[PREGUNTA: aplicada la recomendada]`
3. **¿Qué anchura de verde esperas ver junto a una zanja?** Con lo aprobado, el agua empapa el suelo unos 2 m a cada lado, así que la hierba verde será una franja de una o dos casillas; los árboles llegan más lejos porque sus raíces alcanzan hasta 15 m. Si esperas una franja de hierba de 10 m, hay que cambiar un valor de hidrología aprobado (`alcance_humedad_lateral_m`), y el spike puede medir cuánto. Recomendado: medir primero con 2 m y enseñarte la imagen. `[PREGUNTA]`
4. **¿Cuánto tarda en morir una planta que se queda sin agua?** Con los valores propuestos, un chopo aguanta un verano seco entero y solo muere si se encadenan dos, o si no vuelve el agua en otoño. Tu frase del MVP («mueren en la estación seca sin la presa») pide que mueran en un verano. Recomendado: fijar como objetivo «la mitad muertos antes de la primavera siguiente» y dejar que el spike diga qué valor hay que tocar. `[PREGUNTA: aplicada la recomendada]`
5. **¿El río se seca en verano?** Para que la presa «salve» plantas, el cauce tiene que quedarse sin agua (o casi) en la estación seca. La hidrología aprobada baja el caudal en verano y en años secos, pero no lo corta. En el escenario de prueba lo corto a mano. Si quieres que pase en el juego, es una decisión de diseño de hidrología y clima, no de este spike. `[PREGUNTA]`
6. **¿Aceptas que la hierba reaccione con unos días de retraso si eso abarata mucho el cálculo?** Dos de las opciones (B y C) no recalculan cada casilla cada día. Recomendado: sí, si la diferencia con calcularlo todo es inapreciable (menos de 2 puntos de verdor sobre 100). `[PREGUNTA: aplicada la recomendada]`
7. **¿Cuánto del «cierre del día» se le da a la ecología?** Hay 50 milésimas de segundo para todo lo que pasa al acabar cada día y nadie ha repartido ese tiempo. Recomendado: 30 para suelo y vegetación. `[PREGUNTA: aplicada la recomendada]`
8. **Tiempo máximo del spike:** dos sesiones. `[PREGUNTA: aplicada la recomendada]`
9. **Lo de permacultura y sintrópica, ¿hasta dónde ahora?** El spike solo mide cuánto costaría (plantas vecinas que se ayudan, acolchado, poda, parcelas muy densas, muchas especies); no diseña nada. El estudio de la otra sesión (`r664-permacultura`) dirá qué mecánicas quieres de verdad; si pide algo que no esté en X1–X5, va a un spike posterior. Recomendado: dejarlo así. `[PREGUNTA: aplicada la recomendada]`
10. **Faltan dos requisitos en el registro técnico** (la meta del MVP y el hueco para permacultura): los añade la principal con `/create-architecture` si el usuario quiere. `[PREGUNTA] falta el TR`
11. **Equipo de referencia** (el PC mínimo en que debe ir bien): sigue sin decidir; todo se medirá en el portátil de gama alta de siempre. `[PREGUNTA]`
12. Umbrales aplicados sin el usuario y que puede cambiar antes de medir: F1 (orilla ≥ 0,5, erial ≤ 0,1), F3 (h ≥ 0,5 en la corona), F4 (≥ 1 leñosa nueva antes del final del año 3), F6 (≥ 90 % vivos), X4 (± 10 %), E2 (0,02), E4 (0,02 y ± 2 %). `[PREGUNTA: aplicada la recomendada]`

## Destino
Spike con veredicto **pendiente**: no hay decisiones adoptadas todavía y la tabla se escribe al cerrar (`.claude/rules/spikes.md`, regla 3: PENDIENTE no la exige).

## Variante a medir (decisión del usuario, 2026-12-22)
Los valores de sequía propuestos en `sequia-por-especie.md` (memoria de humedad más corta en ribera, daño por sed por especie, sauce más exigente) no se aplican a la especificación hasta medirlos aquí: la prueba corre con los valores de la especificación y con los propuestos, y compara supervivencia con y sin presa.

## Criterio de partida (decisión del usuario, 2026-12-22)
Sin ninguna intervención del jugador, el valle mantiene año tras año un mínimo de agua y una pequeñísima población de árboles, de especies resistentes: es lo que justifica que el grupo se asiente. El juego consiste en **ampliar** esa fertilidad gestionando el agua y mejorando el suelo (por ejemplo, aportando materia orgánica).

- La prueba incluye una ejecución **sin intervención** de al menos cinco años de juego, con los dos juegos de valores de sequía: ninguno vale si esa población de árboles desaparece.
- El escenario debe mostrar cuánto se amplía la zona fértil al aportar agua y materia orgánica. Que la materia orgánica suba la retención de agua del suelo hay que medirlo como variante: hoy los contratos de suelo e hidrología no lo recogen.

## Opción a medir: trabajo repartido de forma continua (planteada por el usuario, 2026-12-22)
En vez de hacer todo en el cierre del día (50 ms), la simulación recorre las celdas todo el rato: en cada paso actualiza una porción fija, de modo que todas se actualizan una vez por día de juego. El presupuesto pasa a ser el coste por paso y por fotograma, no el del cierre.

- El reparto se decide por número de paso, nunca por tiempo real: el resultado es idéntico en cualquier equipo y a cualquier velocidad.
- Medir a 1x (un día de juego dura unos 10 min) y a 50x (unos 12 s), que es el caso exigente.
- Comprobar que actualizar unas celdas antes que otras no cambia el comportamiento de forma visible (lectura de vecinas), y qué se guarda si la partida se salva a mitad de día.
- Aplicable a suelo y vegetación (procesos lentos). El agua de superficie ya se calcula de forma continua en la GPU.
