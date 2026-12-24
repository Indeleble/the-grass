# Épica: Vegetación del MVP
> **Capa**: Núcleo (con su dibujo en Presentación) · **Estado**: Lista · **Historias**: 45: 17 en el MVP (5 listas y 12 bloqueadas) y 28 aplazadas
> **Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (aprobada) · **Pruebas**: `pruebas.md` del mismo subsistema (**en borrador**: los criterios pueden cambiar con ella) · **Módulo**: Vegetación (`TheGrass.Simulation.Vegetation`)
> **Manifiesto de control**: 2026-12-12b · Creada el 2026-12-24 a petición del usuario, sin usuario delante, sin informe de puerta de fase y sin revisión de `qa-tester` ni de `producer`.
> **Recortada el 2026-12-24** por decisión del usuario: «Para MVP solo hierba».

## Visión general
Lo que hay que ver al terminar: cavo una zanja desde el río, llega el agua y la hierba de la orilla reverdece; hago una presa y la hierba de alrededor sigue verde en verano, mientras donde no hay agua se agosta y queda pajiza. Sin colonos y con obra al instante. Una franja verde de 2 a 4 m vale.

Lo que se construye: la hierba espontánea de cada celda, que sigue a la humedad del suelo, se agosta sin perder su masa, se guarda y se ve. La «vegetación que necesita agua todo el año» del MVP es esa hierba que la presa mantiene verde.

Fuera del MVP: árboles, arbustos, matas, nopal, semillas, sombra, tala y plantado. Sus 28 fichas se conservan, aplazadas.

## Qué falta antes de poder programar
| Qué falta | Qué bloquea | Quién lo cierra |
|---|---|---|
| **Permiso P-V**: carpetas `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` | 002, 004, 007 y 026 (la otra lista, la 030b, no lo necesita) | Usuario (pregunta 1) |
| **Tabla de capas de ADR-0008 (D9)**: añadir la hierba, 24 MB a 4 km. Con 104 ya contados da 128, justo el tope. Es un documento aprobado | 027 y, detrás, 028 a 032b (menos la 030b) | Usuario; lo escribe la principal (pregunta 5) |
| **Origen de la evaporación por estación (ET0)** | 034 y toda la humedad de hidrología, desde su 032a | Usuario (pregunta 2) |
| **Humedad del suelo**: hidrología 032a → 032b → 033a → 033b, y 034a → 034b. Todas `Lista`, ninguna hecha | 021, 021b, 038 | Épica de hidrología |
| **Humedad en la tarjeta gráfica**: hidrología 035 y 039a a 039c. El juego calcula ahí el agua; hasta entonces solo tienen humedad las pruebas y SimCli | Verlo en el juego: 039 | Épica de hidrología |

**Lo que ha dejado de bloquear con solo hierba:**
- **El spike de ecología.** Lo que le quedaba por resolver era el coste de las plantas, el suelo y las copas, y cuánto tarda en morir un árbol. El coste de la hierba lo mide la 028, con un límite; si no lo cumple, se para y se hace una historia de arreglo. El spike sigue haciendo falta para lo aplazado (025, 033).
- **La memoria de la hierba seca.** El usuario pide conservar su masa y cabe: lo que se pasaba del tope era la capa del consumo de las plantas (033), que queda para después. Falta solo escribirlo en ADR-0008.

**La evaporación sí sigue bloqueando**, y es lo primero de la cadena: sin ella el suelo no se seca en verano y la hierba no se agostaría.

## Fases del MVP
| Fase | Historias | Qué se nota al acabarla | Espera a |
|---|---|---|---|
| Fase 1: Las cuentas de la hierba | 002, 004, 007, 026 | Nada en pantalla: el juego sabe cuánto crece o se seca la hierba de un sitio, y está probado | P-V |
| Fase 2: La hierba existe en la partida | 027 a 029 | Nada en pantalla: cada trozo de suelo lleva su hierba, verde y seca, y se guarda | ADR-0008 |
| Fase 3: La hierba se ve | 030 a 032b | El suelo se pinta de verde o de pajizo, con hierba de prueba | Fase 2 (la 030b, a nada) |
| Fase 4: La hierba sigue al agua de verdad | 034, 021, 021b | En las pruebas, la ribera empieza verde y la hierba sigue al río y a las obras | ET0 e hidrología 032a a 034b |
| Fase 5: Comprobación | 038, 039 | La escena entera en el juego: zanja, presa y verano seco, vista por el usuario | Todo, e hidrología 039c |

**Orden:** 002, 004 y 026 a la vez → 007 → 027 → 028 → 029 → 030 → 031 → 032 → 032b. La 030b, en cualquier momento antes de la 031. En paralelo, 034 → hidrología 032a a 034b → 021 → 021b (también tras la 029) → 038. La 039, la última. Las fases 2 y 3 usan una humedad de prueba: no esperan a hidrología.

**Camino crítico:** la humedad de hidrología (seis historias en serie, y cuatro más para la tarjeta gráfica), no la hierba.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0002 | Cierre del día en la fase 3, tras hidrología, ≤ 50 ms | aprobado |
| ADR-0004 | Números exactos | aprobado |
| ADR-0007, ADR-0012, ADR-0029 | Datos, guardado y montaje en la raíz | aprobado |
| ADR-0008 | Capas por celda y tope de memoria | aprobado (su tabla, por actualizar) |
| ADR-0010 | La hierba se publica por trozo sucio | aprobado |
| ADR-0013 | Foto diaria de la humedad | aprobado |
| ADR-0017 (D3, R21) | La hierba es un tinte del terreno con cuota propia | aprobado |
| ADR-0005, ADR-0006, ADR-0015, ADR-0018 | Azar, tabla de plantas, índice por trozos y dibujo en lotes: solo para lo aplazado | aprobado |

## Requisitos
| TR-ID | Requisito | MVP | Después |
|---|---|---|---|
| TR-veg-001 | Tabla e índice de las plantas | — | 009, 011, 022 |
| TR-veg-002 (`parcial`) | Repartir las copas por celdas | — | 006, 023, 033 |
| TR-veg-003 | Coste a escala | 028, 038, 039 (hierba) | 024 |
| TR-veg-004 | Azar de la vegetación | — | 036, 037 |
| TR-veg-005, 006 | Orden en el cierre; guardado | 029 | 012, 013, 024 |
| TR-veg-007 (`parcial`) | Dibujo | 030 a 032b | 016 a 020 |
| TR-veg-008 | Comandos | — | 014 |
| TR-agua-017 | Lectura de la humedad; cobertura y consumo | 021, 021b, 034 | 008, 035 |
| Meta del MVP | `[PREGUNTA]` No tiene TR | 038, 039 | — |

## Historias del MVP
Todas con ≤ 5 archivos de producción contados sobre el código del 2026-12-24.

| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 002 | [La hierba y la fertilidad de cada sustrato en datos](../stories/vegetacion/historia-002-parametros-globales-y-fertilidad.md) | Datos | Lista | 0007 |
| 004 | [Cuánto le sirven la humedad y el suelo de una celda](../stories/vegetacion/historia-004-humedad-efectiva-y-viabilidad.md) | Lógica | Lista | 0004 |
| 007 | [La hierba crece y se agosta en una celda](../stories/vegetacion/historia-007-formula-de-la-hierba.md) | Lógica | Lista | 0004 |
| 026 | [Dónde puede crecer algo](../stories/vegetacion/historia-026-celda-libre.md) | Lógica | Lista | 0008 |
| 027 | [La hierba de cada celda](../stories/vegetacion/historia-027-capas-de-la-hierba.md) | Lógica | Bloqueada (fila en ADR-0008) | 0008, 0002 |
| 028 | [La hierba sigue al agua cada día](../stories/vegetacion/historia-028-paso-diario-de-la-hierba.md) | Lógica | Bloqueada (027) | 0002, 0013 |
| 029 | [La hierba en la partida: montaje y guardado](../stories/vegetacion/historia-029-hierba-en-la-partida.md) | Integración | Bloqueada (028) | 0029, 0012, 0008 |
| 030 | [El verdor de cada celda se publica](../stories/vegetacion/historia-030-publicar-el-verdor.md) | Integración | Bloqueada (029) | 0010 |
| 030b | [El aspecto de la hierba, en datos](../stories/vegetacion/historia-030b-aspecto-de-la-hierba-en-datos.md) | Datos | Lista | 0017, 0007 |
| 031 | [El verde llega al terreno por partes](../stories/vegetacion/historia-031-cola-del-tinte-verde.md) | Lógica | Bloqueada (030, 030b) | 0017 |
| 032 | [El verdor llega a la tarjeta gráfica](../stories/vegetacion/historia-032-el-verdor-en-la-tarjeta.md) | Integración | Bloqueada (031) | 0017 |
| 032b | [La orilla reverdece en pantalla](../stories/vegetacion/historia-032b-la-orilla-reverdece.md) | Visual | Bloqueada (030b, 032) | 0017 |
| 034 | [Cuánta agua se lleva el aire en cada estación](../stories/vegetacion/historia-034-evaporacion-por-estacion.md) | Datos | Bloqueada (pregunta 2) | 0007, 0013 |
| 021 | [La partida lee la humedad publicada](../stories/vegetacion/historia-021-la-partida-lee-la-humedad.md) | Integración | Bloqueada (hidrología 034b) | 0013, 0029 |
| 021b | [Al empezar la partida, la ribera ya está verde](../stories/vegetacion/historia-021b-la-hierba-empieza-en-su-sitio.md) | Integración | Bloqueada (021, 029) | 0013, 0029 |
| 038 | [Zanja, presa y verano seco, comprobados](../stories/vegetacion/historia-038-zanja-presa-y-verano-seco.md) | Integración | Bloqueada (021b) | 0002, 0013 |
| 039 | [Coste con el valle verde y revisión final](../stories/vegetacion/historia-039-coste-y-revision-final.md) | Integración | Bloqueada (032b, 038, hidrología 039c) | 0002, 0017 |

## Historias aplazadas (después del MVP)
No se reparten. Cada ficha dice en su estado qué era antes («Antes: lista» o qué esperaba). Al retomarlas se pasa `/story-readiness`: la 029 ya habrá creado `SessionVegetation.cs` y `VegetationDayProcess.cs`, y hay que recontar archivos.

| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | [Condiciones y crecimiento de cada especie en datos](../stories/vegetacion/historia-001-datos-de-las-especies.md) | Datos | Bloqueada (aplazada) | 0007 |
| 003 | [El catálogo de plantas se rechaza si no puede vivir](../stories/vegetacion/historia-003-validacion-del-catalogo.md) | Lógica | Bloqueada (aplazada) | 0007 |
| 004b | [Cuánto le sirve un sitio a una planta](../stories/vegetacion/historia-004b-viabilidad-de-una-planta.md) | Lógica | Bloqueada (aplazada) | 0004 |
| 005 | [Vigor, tamaño y edad](../stories/vegetacion/historia-005-vigor-tamano-y-edad.md) | Lógica | Bloqueada (aplazada) | 0004 |
| 006 | [Cuánta celda cubre una copa y cuánta agua pide](../stories/vegetacion/historia-006-copa-cobertura-y-consumo.md) | Lógica | Bloqueada (aplazada) | 0004 |
| 008 | [Puerto entre la vegetación y el agua](../stories/vegetacion/historia-008-puerto-de-cobertura-y-consumo.md) | Integración | Bloqueada (aplazada) | 0013, 0029 |
| 009 | [La tabla de plantas](../stories/vegetacion/historia-009-tabla-de-plantas.md) | Lógica | Bloqueada (aplazada) | 0006, 0002 |
| 010 | [El valle solo coloca plantas donde el suelo las admite](../stories/vegetacion/historia-010-colocar-con-fertilidad.md) | Lógica | Bloqueada (aplazada) | 0005 |
| 010b | [El valle no coloca plantas pegadas](../stories/vegetacion/historia-010b-plantas-con-distancia-minima.md) | Lógica | Bloqueada (aplazada) | 0005 |
| 011 | [Las plantas de la semilla llegan a la partida](../stories/vegetacion/historia-011-plantas-iniciales-en-la-partida.md) | Integración | Bloqueada (aplazada) | 0029, 0005, 0006 |
| 012 | [La vegetación corre en la partida](../stories/vegetacion/historia-012-cableado-minimo.md) | Integración | Bloqueada (aplazada) | 0029, 0002, 0006 |
| 013 | [La tabla de plantas se guarda y se lee](../stories/vegetacion/historia-013-la-tabla-de-plantas-se-guarda.md) | Lógica | Bloqueada (aplazada) | 0012, 0006 |
| 014 | [Retirar una planta y lo que da](../stories/vegetacion/historia-014-retirar-una-planta.md) | Integración | Bloqueada (aplazada) | 0003, 0006 |
| 015 | [Un camino despeja las plantas de su huella](../stories/vegetacion/historia-015-los-caminos-despejan-plantas.md) | Integración | Bloqueada (aplazada) | 0029 |
| 016 | [Un trozo publicado admite un número variable de elementos](../stories/vegetacion/historia-016-trozos-de-longitud-variable.md) | Lógica | Bloqueada (aplazada) | 0010 |
| 016b | [Las plantas se publican a la vista](../stories/vegetacion/historia-016b-publicar-las-plantas.md) | Integración | Bloqueada (aplazada) | 0010 |
| 017 | [Qué malla dibuja cada especie](../stories/vegetacion/historia-017-catalogo-de-aspectos.md) | Datos | Bloqueada (aplazada) | 0018, 0007 |
| 018 | [Listas de plantas por bloque](../stories/vegetacion/historia-018-listas-de-plantas-por-bloque.md) | Lógica | Bloqueada (aplazada) | 0018 |
| 019 | [El soto se ve en el valle](../stories/vegetacion/historia-019-el-soto-se-ve.md) | Visual | Bloqueada (aplazada) | 0018 |
| 020 | [Se distingue una planta sana, una con sed y una muerta](../stories/vegetacion/historia-020-estados-de-planta-legibles.md) | Visual | Bloqueada (aplazada) | 0018 |
| 022 | [La raíz encuentra el agua cercana](../stories/vegetacion/historia-022-la-raiz-busca-agua.md) | Lógica | Bloqueada (aplazada) | 0015, 0004 |
| 023 | [Unas plantas dan sombra a otras](../stories/vegetacion/historia-023-sombra-entre-plantas.md) | Lógica | Bloqueada (aplazada) | 0015, 0004 |
| 024 | [Cada día las plantas viven, crecen o mueren según el agua](../stories/vegetacion/historia-024-vivir-crecer-y-morir.md) | Integración | Bloqueada (aplazada) | 0002, 0006, 0013 |
| 025 | [Valores de sequía por especie](../stories/vegetacion/historia-025-valores-de-sequia-calibrados.md) | Datos | Bloqueada (aplazada) | 0007 |
| 033 | [La cobertura de cada celda, una vez al día](../stories/vegetacion/historia-033-cobertura-diaria.md) | Integración | Bloqueada (aplazada) | 0008, 0013 |
| 035 | [El agua nota las plantas](../stories/vegetacion/historia-035-el-agua-nota-las-plantas.md) | Integración | Bloqueada (aplazada) | 0013, 0029 |
| 036 | [Dónde caen las semillas](../stories/vegetacion/historia-036-semillas-que-lanza-una-planta.md) | Lógica | Bloqueada (aplazada) | 0005, 0004 |
| 037 | [Nacen plantas solas donde hay agua](../stories/vegetacion/historia-037-nacen-plantas-solas.md) | Integración | Bloqueada (aplazada) | 0002, 0005, 0015 |

## Riesgos y avisos
- **En arena y grava la hierba será rala.** Con la fertilidad aprobada, y aunque sobre agua, la hierba llega al 100 % en limo y arcilla, al 37 % en arena y al 12 % en grava. Si la zanja o la presa caen en grava, casi no se notará (pregunta 14).
- **El río no se seca en verano:** baja al 10 % del caudal de primavera. La orilla del propio río puede seguir verde sin presa; el contraste se verá en lo que solo moja la presa. Lo mide la 038.
- **Hoy no llueve en la partida** (no hay clima). El erial no reverdece nunca; todo el verde sale del río, la zanja y la presa.
- **La memoria queda en el tope exacto** (128 MB a 4 km): la próxima capa por celda, de quien sea, no cabe sin subirlo.
- **Hueco entre épicas:** hidrología 034b publica la humedad, pero nadie cambia el lector vacío de la partida. Lo recoge la 021.

## Archivos disputados
| Archivo | Historias | Con quién choca (reclamos del 2026-12-24) |
|---|---|---|
| `Session/GameSession.cs`, `SessionPorts.cs`, `AbsentPorts.cs` | 021, 029, 030 (`GameSession.cs`) | r323 |
| `Content/BaseGameContent.cs` | 002 | r748 |
| `Session/SessionWater.cs` | 021, 034 | hidrología 032a, 033a y 034a |
| `Game/Valley/ValleyView.cs`, `terrain_surface.gdshader` | 032b | r747, render 023b-2 y 023c |

## Deudas que recoge
En el MVP, ninguna. Con lo aplazado: TD-079, solo la parte de plantas (009); TD-421 y TD-423 (010b); TD-517, solo las plantas (011); TD-499 (012). Siguen abiertas hasta entonces: la principal decide si su disparador cambia.

## Criterios de `pruebas.md`
| Criterios | Dónde |
|---|---|
| CA-02, 04, 06 | 004 |
| CA-17, 18 (pregunta 11), 47, 59 | 007, 028 |
| CA-05 (roca), 46 | 026 |
| CA-01, 35 (hierba) | 029, 021b |
| CA-33 (la materia orgánica, a un puerto neutro) | 028, 029 |
| CA-38 (solo la hierba), 40 (hierba) | 038 |
| CA-41 (solo hierba verde y agostada) | 030 a 032b, 039 |
| CA-03, 05 (sustrato), 07, 08, 10 a 16, 21, 25 a 27, 29 a 32, 34, 36, 39, 48 a 51, 53 a 55, 58 | Aplazadas con sus fichas |
| CA-09, 19, 20, 22 a 24, 28, 37, 42 a 45, 52, 56, 57, 60 a 69 | Después del MVP, sin ficha |

## Después del MVP
- Las 28 historias aplazadas: plantas de la semilla, su vida y su dibujo, sombra, semillas, retirar, y el efecto de la vegetación sobre el agua.
- Plantar, talar, tocones, rebrote y agotamiento de la cepa; la etiqueta del árbol del difunto.
- Descomposición, hojarasca y todo el sistema de suelo (especificación aprobada, sin épica).
- Heladas y calor (microclima), lluvia, año seco y clima completo.
- Cultivos y fruta del nopal.
- Formas propias de cada nopal, hierba con volumen, viento y sonido.
- Capa de información y ficha de planta; especies de mods probadas de punta a punta.
- Mapa de 8 km, estratos y asociaciones (permacultura).

## Documentos que contradicen el recorte
Los ajusta la principal con el usuario (`/propagate-design-change`); aquí no se tocan.
- `especificacion.md` de vegetación: la regla 16 (la dispersión «entra en el MVP») y la regla 29 (plantación mínima en el MVP).
- Las historias de otras épicas que esperaban a las plantas: terraformación 024 (esperaba la 014) y montaje 040 (su parte de plantas era de la 012).

## Preguntas abiertas
Del MVP:

1. `[PREGUNTA]` Permiso P-V: ¿se crean `src/Simulation/Vegetation/` y su carpeta de tests? Recomendado: sí.
2. `[PREGUNTA]` ¿De dónde sale la evaporación de cada estación? Recomendado: cuatro valores en `data/water/hydrology/` hasta que haya clima (4, 7, 3 y 1 mm al día, los aprobados), antes de hidrología 032a. Hay que preguntarlo porque la especificación de hidrología dice que esos valores son de clima.
3. `[PREGUNTA: aplicada la recomendada]` Fertilidad fija por sustrato en datos (grava 2,5; arena 7,5; limo 20; arcilla 25) hasta que haya sistema de suelo.
5. `[PREGUNTA]` La hierba seca se guarda (decidido: el recorte pide conservar su masa). Falta el sí para añadir la hierba a la tabla de ADR-0008, que deja la rejilla en 128 de 128 MB. Recomendado: sí.
8. Resuelta por el recorte: la fase 1 no espera al spike.
11. `[PREGUNTA: aplicada la recomendada]` CA-18 pide que en el erial la hierba sea 0 tras el primer verano. Con el agostamiento aprobado (0,03 por día) solo es exacto donde nunca hubo hierba; donde la había queda el 6,5 %. Recomendado: dejar los valores y aclarar CA-18 en `pruebas.md` (borrador). La alternativa, subir el agostamiento a 0,05 (quedaría un 1 %), cambia la especificación.
12. Resuelta por el recorte: plantar a mano no entra en el MVP.
13. `[PREGUNTA: aplicada la recomendada]` La hierba agostada se ve pajiza, como pide la especificación. Como en el MVP no se pudre, ese color se queda donde hubo hierba hasta que vuelva el verde. La alternativa es no dibujarla y ver el suelo desnudo.
14. `[PREGUNTA]` ¿Basta con que la hierba sea rala en arena y grava? Recomendado: sí, y reforzar solo el color en pantalla (030b y 032b). La alternativa es subir la fertilidad de esos suelos, que cambia la especificación.
15. `[PREGUNTA: aplicada la recomendada]` En el MVP la hierba lee el agua pero no la cambia: ni da sombra al suelo ni bebe (008, 033 y 035, aplazadas). No se nota en la escena y ahorra tres historias y memoria.
16. `[PREGUNTA: aplicada la recomendada]` En cuántos escalones se envía el verdor a la pantalla es una constante técnica, no un dato de `data/` (030): la simulación no lee los datos de presentación. La alternativa es un parámetro de simulación en `data/`, que entraría en el hash.

De lo aplazado (se preguntan al retomarlo):

4. `[PREGUNTA: aplicada la recomendada]` Una planta muerta se queda en pie, sin pudrirse, hasta que haya descomposición.
6. `[PREGUNTA]` ¿En qué carpeta de `data/` va el catálogo de aspectos? (RI10 de `render-de-instancias.md`.) Recomendado: `data/game/aspects/`.
7. `[PREGUNTA]` ¿Mallas de árbol provisionales (Kenney o formas simples)? Recomendado: provisionales.
9. `[PREGUNTA]` ¿Cuántas plantas resistentes, como mínimo, deben seguir vivas a los 10 años sin tocar nada? La 038 solo comprueba ya la hierba de la ribera.
10. `[PREGUNTA]` ¿Las historias 017 a 019 se quedan aquí o pasan a `render-de-instancias`? Recomendado: aquí.

## Definición de hecho de la épica
- Las 17 historias del MVP cerradas con `/story-done` y ningún hallazgo serio o medio abierto. Las aplazadas no cuentan.
- Los criterios de la tabla que son del MVP, verificados con test o captura.
- Soak de 10 días en PASS y línea base renovada con OK del usuario.
- El usuario ha visto en el juego la escena de la «Visión general».
