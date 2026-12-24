# Épica: Vegetación del MVP
> **Capa**: Núcleo (con su dibujo en Presentación) · **Estado**: Lista · **Historias**: 41 (21 listas y 20 bloqueadas)
> **Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (aprobada) · **Pruebas**: `pruebas.md` del mismo subsistema (**en borrador**: los criterios pueden cambiar con ella) · **Módulo**: Vegetación (`TheGrass.Simulation.Vegetation`)
> **Manifiesto de control**: 2026-12-12b · Creada el 2026-12-24 a petición del usuario, sin usuario delante, sin informe de puerta de fase y sin revisión de `qa-tester` ni de `producer`.

## Visión general
Lo que hay que ver al terminar (meta del usuario): cavo una zanja desde el río, llega el agua y la orilla reverdece; hago una presa, el agua se filtra alrededor, sale más vegetación y siguen vivas en verano plantas que sin la presa morirían. Sin colonos y con obra al instante. Una franja verde de 2 a 4 m vale.

El valle arranca con muy poca agua. Si el jugador no hace nada, debe conservar unas pocas plantas resistentes año tras año.

Lo que se construye: las plantas de la semilla dentro de la partida, su vida según el agua, la hierba de cada celda, las plantas nuevas que nacen solas, su efecto sobre el agua y su dibujo.

## Qué falta antes de poder programar
Nada de esto se decide aquí.

| Qué falta | Qué bloquea | Quién lo cierra |
|---|---|---|
| **Spike de ecología** (`docs/30-investigacion/spike-ecologia-viva.md`): preparado, sin el OK del usuario a sus criterios y sin medir | 025, 027, 028, 033, 038 y lo que cuelga de ellas | Usuario (OK) y una sesión de spike |
| **Posible ADR «paso diario de la ecología»**: solo si el spike dice que no basta con recorrer todo el mapa cada día | 028 | Usuario, tras el spike |
| **Tabla de capas de ADR-0008 (D9)**: la hierba no está contada en el tope de 128 MB. Es un documento aprobado | 027, 033 | Usuario (pregunta 5), con `/propagate-design-change` |
| **Origen de la evaporación por estación (ET0)**: ningún archivo de `data/` la tiene y no hay sistema de clima. También le falta a hidrología 032a y 033a | 034, 035 | Usuario (pregunta 2) |
| **Humedad del suelo**: hidrología 032a → 032b → 033a → 033b, y 034a → 034b. Todas `Lista`, ninguna hecha | 021, 024 y las siguientes | Épica de hidrología |
| **Humedad en la tarjeta gráfica**: hidrología 039a a 039c. El juego calcula ahí el agua y hasta entonces no tiene humedad; antes solo la tienen las pruebas y SimCli | Verlo en el juego: 032 y 039 | Épica de hidrología |
| **Carpeta del catálogo de aspectos y origen de las mallas** | 017 a 020 | Usuario (preguntas 6 y 7) |

No falta ningún ADR para las 21 historias listas. Las `Lista` piden solo el permiso **P-V**: carpetas nuevas `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (pregunta 1). La 001, la 003, la 008, la 010, la 010b y la 016 no crean nada en ellas, aunque la 003 y la 010 esperan a la 002, que sí.

## Fases
| Fase | Historias | Qué se nota al acabarla | Espera a |
|---|---|---|---|
| Fase 1: Datos, fórmulas y puerto | 001 a 008 | Nada en pantalla: cada especie sabe cuánta agua necesita, y está probado | Nada |
| Fase 2: Las plantas de la semilla, en la partida | 009 a 015 | Existen, envejecen y se guardan | 015: terraformación 024 |
| Fase 3: El soto se ve | 016 a 020 | Se ven los árboles y matas del valle | Aspectos y mallas |
| Fase 4: Viven y mueren según el agua | 021 a 025 | Con agua crecen; sin ella pierden hoja y mueren | Humedad; 025, el spike |
| Fase 5: La orilla reverdece | 026 a 032 | Hierba junto a la zanja y la presa | Spike y humedad |
| Fase 6: El agua lo nota y nacen plantas | 033 a 037 | La sombra conserva el agua y salen plantas nuevas cerca de las adultas | Spike y ET0 |
| Fase 7: Comprobación | 038 y 039 | La escena entera del MVP, medida y vista por el usuario | Todo lo anterior |

**Orden dentro de lo listo:** 001 y 002 → 003, 004 y 005 → 006, 007, 010 y 010b → 009 → 011 y 013 → 012 → 014 y 016b. La 013 va antes que la 012: sin guardado de la tabla no se monta ninguna partida. La 016 no espera a nada. La 022, la 023, la 026 y la 036 caben en cuanto estén sus dependencias. La 008 va cuando quiera, y cuanto antes: es el puerto que necesita hidrología.

**Reparto recomendado:** las historias listas no dependen del resultado del spike. Si el spike cambia algo, será el reparto del trabajo diario (028, 033) y los valores de sequía (025), no las fórmulas. `[PREGUNTA 8]` Si se empieza con ellas ya o se espera al spike.

**Camino más corto a la orilla verde:** 002, 004, 007 y 026 → spike y tabla de ADR-0008 → 021 → 027 a 032. No necesita dibujar árboles, pero la 029 se monta sobre la 012 (y esta sobre la 013).

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0002 | Cierre del día en la fase 3, tras hidrología, ≤ 50 ms con 10⁵ plantas | aprobado |
| ADR-0004, ADR-0005 | Números exactos; azar por clave | aprobado |
| ADR-0006 | Tabla propia de plantas; vegetación da los ids | aprobado |
| ADR-0007, ADR-0012, ADR-0029 | Datos, guardado y montaje en la raíz | aprobado |
| ADR-0008 | Capas por celda y tope de memoria | aprobado (su tabla, por actualizar) |
| ADR-0010 | Plantas y hierba publicadas por trozo sucio | aprobado |
| ADR-0013 | Foto diaria de la humedad; cobertura y consumo de vuelta al agua | aprobado |
| ADR-0015 | Índice por trozos para raíz, sombra y distancia mínima | aprobado |
| ADR-0017 (D3, R21) | La hierba es un tinte del terreno con cuota propia | aprobado |
| ADR-0018 | Plantas en lotes por bloques de 128 m | aprobado |

## Requisitos
| TR-ID | Requisito | Historias |
|---|---|---|
| TR-veg-001 | Tabla e índice de las plantas | 009, 011, 022 |
| TR-veg-002 (`parcial`) | Repartir las copas por celdas: el algoritmo es de vegetación | 006, 023, 033 |
| TR-veg-003 | Coste a escala | 024, 028, 038, 039 |
| TR-veg-004 | Azar de la vegetación | 036, 037 |
| TR-veg-005, 006 | Orden en el cierre; guardado | 012, 013, 024, 029 |
| TR-veg-007 (`parcial`) | Dibujo; falta la revisión visual de SP-8 (I7) | 016 a 020, 030 a 032 |
| TR-veg-008 | Comandos: solo retirar | 014 |
| TR-agua-017 | Lectura de la humedad; cobertura y consumo | 008, 021, 034, 035 |
| Meta del MVP | `[PREGUNTA]` No tiene TR | 038, 039 |

## Historias
Todas llevan ≤ 5 archivos de producción contados sobre el código del 2026-12-24 (recontadas tras la revisión previa r763, que partió la 010 y la 016 e invirtió el orden de la 012 y la 013).

| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | [Condiciones y crecimiento de cada especie en datos](../stories/vegetacion/historia-001-datos-de-las-especies.md) | Datos | Lista | 0007 |
| 002 | [Parámetros globales, hierba y fertilidad por sustrato](../stories/vegetacion/historia-002-parametros-globales-y-fertilidad.md) | Datos | Lista | 0007 |
| 003 | [El catálogo de plantas se rechaza si no puede vivir](../stories/vegetacion/historia-003-validacion-del-catalogo.md) | Lógica | Lista | 0007 |
| 004 | [Cuánto le sirve un sitio a una planta](../stories/vegetacion/historia-004-humedad-efectiva-y-viabilidad.md) | Lógica | Lista | 0004 |
| 005 | [Vigor, tamaño y edad](../stories/vegetacion/historia-005-vigor-tamano-y-edad.md) | Lógica | Lista | 0004 |
| 006 | [Cuánta celda cubre una copa y cuánta agua pide](../stories/vegetacion/historia-006-copa-cobertura-y-consumo.md) | Lógica | Lista | 0004 |
| 007 | [La hierba crece y se agosta en una celda](../stories/vegetacion/historia-007-formula-de-la-hierba.md) | Lógica | Lista | 0004 |
| 008 | [Puerto entre la vegetación y el agua](../stories/vegetacion/historia-008-puerto-de-cobertura-y-consumo.md) | Integración | Lista | 0013, 0029 |
| 009 | [La tabla de plantas](../stories/vegetacion/historia-009-tabla-de-plantas.md) | Lógica | Lista | 0006, 0002 |
| 010 | [El valle solo coloca plantas donde el suelo las admite](../stories/vegetacion/historia-010-colocar-con-fertilidad.md) | Lógica | Lista | 0005 |
| 010b | [El valle no coloca plantas pegadas](../stories/vegetacion/historia-010b-plantas-con-distancia-minima.md) | Lógica | Lista | 0005 |
| 011 | [Las plantas de la semilla llegan a la partida](../stories/vegetacion/historia-011-plantas-iniciales-en-la-partida.md) | Integración | Lista | 0029, 0005, 0006 |
| 013 | [La tabla de plantas se guarda y se lee](../stories/vegetacion/historia-013-la-tabla-de-plantas-se-guarda.md) | Lógica | Lista | 0012, 0006 |
| 012 | [La vegetación corre en la partida](../stories/vegetacion/historia-012-cableado-minimo.md) | Integración | Lista | 0029, 0002, 0006 |
| 014 | [Retirar una planta y lo que da](../stories/vegetacion/historia-014-retirar-una-planta.md) | Integración | Lista | 0003, 0006 |
| 015 | [Un camino despeja las plantas de su huella](../stories/vegetacion/historia-015-los-caminos-despejan-plantas.md) | Integración | Bloqueada (terraformación 024) | 0029 |
| 016 | [Un trozo publicado admite un número variable de elementos](../stories/vegetacion/historia-016-trozos-de-longitud-variable.md) | Lógica | Lista | 0010 |
| 016b | [Las plantas se publican a la vista](../stories/vegetacion/historia-016b-publicar-las-plantas.md) | Integración | Lista | 0010 |
| 017 | [Qué malla dibuja cada especie](../stories/vegetacion/historia-017-catalogo-de-aspectos.md) | Datos | Bloqueada (decisión) | 0018, 0007 |
| 018 | [Listas de plantas por bloque](../stories/vegetacion/historia-018-listas-de-plantas-por-bloque.md) | Lógica | Bloqueada (017) | 0018 |
| 019 | [El soto se ve en el valle](../stories/vegetacion/historia-019-el-soto-se-ve.md) | Visual | Bloqueada (018) | 0018 |
| 020 | [Se distingue una planta sana, una con sed y una muerta](../stories/vegetacion/historia-020-estados-de-planta-legibles.md) | Visual | Bloqueada (019) | 0018 |
| 021 | [La partida lee la humedad publicada](../stories/vegetacion/historia-021-la-partida-lee-la-humedad.md) | Integración | Bloqueada (hidrología 034b) | 0013, 0029 |
| 022 | [La raíz encuentra el agua cercana](../stories/vegetacion/historia-022-la-raiz-busca-agua.md) | Lógica | Lista | 0015, 0004 |
| 023 | [Unas plantas dan sombra a otras](../stories/vegetacion/historia-023-sombra-entre-plantas.md) | Lógica | Lista | 0015, 0004 |
| 024 | [Cada día las plantas viven, crecen o mueren según el agua](../stories/vegetacion/historia-024-vivir-crecer-y-morir.md) | Integración | Bloqueada (021) | 0002, 0006, 0013 |
| 025 | [Valores de sequía por especie](../stories/vegetacion/historia-025-valores-de-sequia-calibrados.md) | Datos | Bloqueada (spike) | 0007 |
| 026 | [Dónde puede crecer algo](../stories/vegetacion/historia-026-celda-libre.md) | Lógica | Lista | 0008 |
| 027 | [La hierba de cada celda](../stories/vegetacion/historia-027-capas-de-la-hierba.md) | Lógica | Bloqueada (spike, ADR-0008, pregunta 5) | 0008, 0002 |
| 028 | [La hierba sigue al agua cada día](../stories/vegetacion/historia-028-paso-diario-de-la-hierba.md) | Lógica | Bloqueada (spike, 027) | 0002, 0013 |
| 029 | [La hierba en la partida: montaje y guardado](../stories/vegetacion/historia-029-hierba-en-la-partida.md) | Integración | Bloqueada (028) | 0029, 0012 |
| 030 | [El verdor de cada celda se publica](../stories/vegetacion/historia-030-publicar-el-verdor.md) | Integración | Bloqueada (029) | 0010 |
| 031 | [El verde llega al terreno por partes](../stories/vegetacion/historia-031-cola-del-tinte-verde.md) | Lógica | Bloqueada (030) | 0017 |
| 032 | [La orilla reverdece en pantalla](../stories/vegetacion/historia-032-la-orilla-reverdece.md) | Visual | Bloqueada (031) | 0017 |
| 033 | [La cobertura de cada celda, una vez al día](../stories/vegetacion/historia-033-cobertura-diaria.md) | Integración | Bloqueada (spike, 029) | 0008, 0013 |
| 034 | [Cuánta agua se lleva el aire en cada estación](../stories/vegetacion/historia-034-evaporacion-por-estacion.md) | Datos | Bloqueada (decisión) | 0007, 0013 |
| 035 | [El agua nota las plantas](../stories/vegetacion/historia-035-el-agua-nota-las-plantas.md) | Integración | Bloqueada (033, 034, hidrología 033a) | 0013, 0029 |
| 036 | [Dónde caen las semillas](../stories/vegetacion/historia-036-semillas-que-lanza-una-planta.md) | Lógica | Lista | 0005, 0004 |
| 037 | [Nacen plantas solas donde hay agua](../stories/vegetacion/historia-037-nacen-plantas-solas.md) | Integración | Bloqueada (024) | 0002, 0005, 0015 |
| 038 | [Zanja, presa y verano seco, comprobados](../stories/vegetacion/historia-038-zanja-presa-y-verano-seco.md) | Integración | Bloqueada (spike) | 0002, 0013 |
| 039 | [Coste con el valle verde y revisión final](../stories/vegetacion/historia-039-coste-y-revision-final.md) | Integración | Bloqueada (038, hidrología 039c) | 0002, 0006, 0017, 0018 |

## Riesgos y avisos
- **Un verano no mata un chopo** con los valores aprobados (cuenta del spike, sin medir). La meta «sin la presa morirían» depende de la 025.
- **Las leñosas nuevas junto a la presa tardan años** y necesitan adultas a menos de 30 a 50 m. Lo que se verá pronto es la hierba.
- **Árboles sobre una zanja:** desde la 012 hay plantas en la partida, pero al excavar no se quitan hasta terraformación 024, que esperaba el producto por planta de la 014. Conviene hacer las dos antes de dibujar el soto (019).
- **Hueco entre épicas:** hidrología 034b publica la humedad, pero nadie cambia el lector vacío de la partida. Lo recoge la 021.

## Archivos disputados
| Archivo | Historias | Con quién choca (reclamos del 2026-12-24) |
|---|---|---|
| `Session/GameSession.cs`, `SessionPorts.cs`, `AbsentPorts.cs` | 008, 012, 015, 016b, 021 | r323 |
| `Content/BaseGameContent.cs` | 002, 003 | r748 |
| `Session/SessionWater.cs` | 021, 034, 035 | hidrología 033a, 034a y 046b |
| `Game/Valley/ValleyView.cs`, `terrain_surface.gdshader` | 019, 032 | r747, render 023b-2 y 023c |
| `Session/SessionVegetation.cs` | 012, 014, 016b, 024, 029, 030, 033 | Entre ellas: en serie |

## Deudas que recoge
TD-079, solo la parte de plantas (009; sigue abierta para los montones); TD-421 y TD-423 (010b); TD-517, solo las plantas (011). TD-080 y TD-102 no se pagan aquí: la tabla de plantas no usa lo que describen, y la 009 propone su disparador nuevo. TD-499 (la rejilla de rutas relee la vegetación): se comprueba en la 012, al fijar el orden del cierre.

## Criterios de `pruebas.md`
| Criterios | Dónde |
|---|---|
| CA-01, 35 | 009, 012, 013, 024, 029 |
| CA-02, 04 a 07, 53 | 004 (CA-05 también en 026 y 037; CA-07, en 023) |
| CA-03, 58 (sin tala) | 022 |
| CA-08, 10 a 13, 54, 55 | 005 (CA-08 también en 024; CA-13, en 011) |
| CA-14, 34 | 011, 012, 016b, 024 |
| CA-15, 16, 32, 49 | 006 (también 016b, 020 y 033) |
| CA-17, 18 (pregunta 11), 47, 59 | 007, 026, 028 |
| CA-21 (retirar) | 014, 015 |
| CA-25 a 27, 46, 48 | 026, 036, 037 |
| CA-29, 30 | 010, 003 |
| CA-31, 50, 51 | 008, 021, 033, 035 |
| CA-33 (la materia orgánica, a un puerto neutro) | 028 |
| CA-36, 38 a 40 | 038 (CA-39 también en 025) |
| CA-41 (sin dibujar tocón, rebrote ni paja) | 016b a 020, 030 a 032, 039 |
| CA-09, 19, 20, 22 a 24, 28, 37, 42 a 45, 52, 56, 57, 60 a 69 | Después del MVP |

## Después del MVP
- Talar, tocones, rebrote y agotamiento de la cepa; la etiqueta del árbol del difunto.
- Descomposición, el dibujo de la paja, hojarasca y todo el sistema de suelo (especificación aprobada, sin épica).
- Heladas y calor (microclima), año seco y clima completo.
- Plantar: el comando y la herramienta mínima. La regla 29 de la especificación los pone en el MVP; la meta del usuario del 2026-12-22 (zanja, presa, caminos y pasarela) no los nombra. `[PREGUNTA]` 12.
- Cultivos y fruta del nopal.
- Formas propias de cada nopal, hierba con volumen, viento y sonido.
- Capa de información y ficha de planta; especies de mods probadas de punta a punta.
- Mapa de 8 km, estratos y asociaciones (permacultura).

## Preguntas abiertas
1. `[PREGUNTA]` Permiso P-V: ¿se crean `src/Simulation/Vegetation/` y su carpeta de tests? Recomendado: sí.
2. `[PREGUNTA]` ¿De dónde sale la evaporación de cada estación? Recomendado: cuatro valores en `data/water/hydrology/` hasta que haya clima, hechos por hidrología antes de su 032a.
3. `[PREGUNTA: aplicada la recomendada]` Fertilidad fija por sustrato en datos (grava 2,5; arena 7,5; limo 20; arcilla 25) hasta que haya sistema de suelo.
4. `[PREGUNTA: aplicada la recomendada]` Una planta muerta se queda en pie, sin pudrirse, hasta que haya descomposición. Así no desaparece materia. Contra: los muertos se acumulan y ocupan sitio.
5. `[PREGUNTA]` ¿Dónde cabe la hierba seca? La especificación aprobada pide guardarla (regla 15, F8) y así están escritas la 007, la 027 y la 028: no desaparece. Son 8 MB; con ellos la hierba gasta los 24 MB que quedan del tope de 128, y la capa del coeficiente de consumo (033) se pasa. Bloquea la 027, y con ella la 028. Recomendado: guardarla y que el spike pruebe a usar un byte por dato en vez de dos; si no basta, subir un poco el tope. No guardarla exigiría cambiar la especificación con `/propagate-design-change`. En el MVP se guarda pero no se dibuja como paja.
6. `[PREGUNTA]` ¿En qué carpeta de `data/` va el catálogo de aspectos? (RI10 de `render-de-instancias.md`.) Recomendado: `data/game/aspects/`, junto a los demás datos de presentación.
7. `[PREGUNTA]` ¿Mallas de árbol provisionales (Kenney o formas simples) para el MVP? Recomendado: provisionales, porque el soto hace falta para leer la escena.
8. `[PREGUNTA]` ¿Se empiezan ya las 21 historias listas o se espera al spike? Recomendado: empezar por la fase 1 y dar a la vez el OK a los criterios del spike.
9. `[PREGUNTA]` ¿Cuántas plantas resistentes, como mínimo, deben seguir vivas a los 10 años sin tocar nada? El spike lo mide; el umbral es del usuario (038).
10. `[PREGUNTA]` ¿Las historias 017 a 019 se quedan aquí o pasan a `render-de-instancias`? Recomendado: aquí, porque son la primera vez que se dibujan instancias y cubren RI1 a RI3.
11. `[PREGUNTA: aplicada la recomendada]` CA-18 pide que en el erial la hierba sea 0 tras el primer verano. Con el agostamiento aprobado (0,03 por día) solo es exacto donde nunca hubo hierba; donde la había queda el 6,5 % (de una celda llena, 0,065). Recomendado: dejar los valores y aclarar CA-18 en `pruebas.md` (borrador): 0 donde no había hierba y un resto de hasta el 6,5 % donde la había. La alternativa es subir el agostamiento a 0,05 (quedaría un 1 %), que cambia la especificación.
12. `[PREGUNTA]` ¿Plantar a mano entra en el MVP? La regla 29 dice que sí; la meta del 2026-12-22 no lo menciona. Recomendado: dejarlo para después y corregir la regla 29 con `/propagate-design-change`. Si entra, faltan una o dos historias.

## Definición de hecho de la épica
- Todas las historias cerradas con `/story-done` y ningún hallazgo serio o medio abierto.
- Los criterios de la tabla de arriba, verificados con test o captura.
- Soak de 10 días en PASS y línea base renovada con OK del usuario.
- El usuario ha visto en el juego la escena de la «Visión general».
