# Épica: Vegetación del MVP
> **Capa**: Núcleo (con su dibujo en Presentación) · **Estado**: Lista · **Historias**: 52: 20 en el MVP (15 hechas, 1 implementada, 3 listas y 1 bloqueada) y 32 después del MVP (28 de plantas y 4 de la humedad de verdad)
> **Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (aprobada) · **Pruebas**: `pruebas.md` del mismo subsistema (**en borrador**: los criterios pueden cambiar con ella) · **Módulo**: Vegetación (`TheGrass.Simulation.Vegetation`)
> **Manifiesto de control**: 2026-12-12b · Creada el 2026-12-24 a petición del usuario, sin usuario delante, sin informe de puerta de fase y sin revisión de `qa-tester` ni de `producer`.
> **Recortada el 2026-12-24** por decisión del usuario: «Para MVP solo hierba».
> **Humedad provisional desde el 2026-12-25** (usuario): sin infiltración ni evaporación por ahora, la humedad de la hierba sale de la distancia al agua (especificación, F1). La épica deja de esperar a hidrología 032a a 039e.

## Visión general
Lo que hay que ver al terminar: cavo una zanja desde el río, llega el agua y la hierba de la orilla reverdece; hago una presa y la hierba de alrededor sigue verde en verano, mientras donde el agua se retira se agosta y queda pajiza. Sin colonos y con obra al instante. La franja verde será de unos 10 m (pregunta 18).

Lo que se construye: la hierba espontánea de cada celda, que sigue a la cercanía del agua, se agosta sin perder su masa, se guarda y se ve. La «vegetación que necesita agua todo el año» del MVP es esa hierba que la presa mantiene verde.

Fuera del MVP: árboles, arbustos, matas, nopal, semillas, sombra, tala y plantado. Sus 28 fichas se conservan, aplazadas. También la humedad de verdad (021, 034) y la retirada de la provisional (041, 041b).

## Qué falta antes de poder programar
Nada de fuera de la épica. La cadena de hidrología (032a a 034b, 035 y 039a a 039e) ya no bloquea ninguna historia del MVP.

**La simulación sabe dónde hay agua, también en el juego con ventana** (comprobado en el código, 2026-12-25). La tarjeta gráfica calcula el agua, pero al cerrar cada día la simulación le pide la lámina de todas las celdas, y con ella guarda qué celdas tienen agua visible (5 cm o más). La hierba lee eso (040). Detalle en la ficha.

**Lo que ha dejado de bloquear con solo hierba:**
- **El spike de ecología.** Lo que le quedaba por resolver era el coste de las plantas, el suelo y las copas, y cuánto tarda en morir un árbol. El coste de la hierba lo mide la 028, con un límite; si no lo cumple, se para y se hace una historia de arreglo. El spike sigue haciendo falta para lo aplazado (025, 033).
- **La memoria de la hierba seca.** El usuario pide conservar su masa y cabe: lo que se pasaba del tope era la capa del consumo de las plantas (033), que queda para después. Escrito en ADR-0008 D9 el 2026-12-24.
- **La evaporación (034).** Sale del MVP el 2026-12-25. Sigue `Lista` porque hidrología 033a la necesita.

## Fases del MVP
| Fase | Historias | Qué se nota al acabarla | Espera a |
|---|---|---|---|
| Fase 1: Las cuentas de la hierba | 002, 004, 007, 026, 040 | Nada en pantalla: el juego sabe qué humedad da el agua cercana y cuánto crece o se seca la hierba de un sitio, y está probado | — |
| Fase 2: La hierba existe en la partida | 027 a 029, 021b | Nada en pantalla: la hierba sigue al río y a las obras, la ribera empieza verde, y se guarda | Fase 1 |
| Fase 3: La hierba se ve | 030 a 032b | El suelo se pinta de verde o de pajizo, con hierba de prueba | 029 (la 030b, a nada) |
| Fase 3b: Retoques vistos jugando (2026-12-30) | 040b, 040b-2, 040b-3 | La hierba ralea al alejarse del agua, la grava solo tiene matas sueltas y el paso a tierra no hace escalón | 032b; capturas con el río nuevo |
| Fase 4: Comprobación | 038, 039 | La escena entera en el juego: zanja, presa y verano, vista por el usuario | Todo |

**Orden:** 007 → 027 → 028 → 029 → 030 → 031 → 032 → 032b. La 040, a la vez que la 007 y antes de la 029; la 030b, en cualquier momento antes de la 031. Tras la 029, 021b → 038. La 039, la última.

**Camino crítico:** la propia hierba, de la 007 a la 032b (ocho historias en serie). `GameSession.cs` está reclamado por r323 y lo necesitan la 021b, la 029 y la 030.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0002 | Cierre del día en la fase 3, tras hidrología, ≤ 50 ms | aprobado |
| ADR-0004 | Números exactos | aprobado |
| ADR-0007, ADR-0012, ADR-0029 | Datos, guardado y montaje en la raíz | aprobado |
| ADR-0008 | Capas por celda y tope de memoria | aprobado |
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
| TR-agua-017 | Lectura de la humedad; cobertura y consumo | 021b, 029, 040 (provisional, por cercanía) | 008, 021, 034, 035, 041 |
| Meta del MVP | `[PREGUNTA]` No tiene TR | 038, 039 | — |

## Historias del MVP
Todas con ≤ 5 archivos de producción contados sobre el código del 2026-12-24 (021b, 029 y 040, del 2026-12-25).

| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 002 | [La hierba y la fertilidad de cada sustrato en datos](../stories/vegetacion/historia-002-parametros-globales-y-fertilidad.md) | Datos | Hecha | 0007 |
| 004 | [Cuánto le sirven la humedad y el suelo de una celda](../stories/vegetacion/historia-004-humedad-efectiva-y-viabilidad.md) | Lógica | Hecha | 0004 |
| 007 | [La hierba crece y se agosta en una celda](../stories/vegetacion/historia-007-formula-de-la-hierba.md) | Lógica | Hecha | 0004 |
| 026 | [Dónde puede crecer algo](../stories/vegetacion/historia-026-celda-libre.md) | Lógica | Hecha | 0008 |
| 040 | [La hierba nota el agua que tiene cerca](../stories/vegetacion/historia-040-humedad-por-cercania-al-agua.md) | Lógica | Hecha | 0007, 0002 |
| 027 | [La hierba de cada celda](../stories/vegetacion/historia-027-capas-de-la-hierba.md) | Lógica | Hecha | 0008, 0002 |
| 028 | [La hierba sigue al agua cada día](../stories/vegetacion/historia-028-paso-diario-de-la-hierba.md) | Lógica | Hecha | 0002, 0013 |
| 029 | [La hierba en la partida: montaje y guardado](../stories/vegetacion/historia-029-hierba-en-la-partida.md) | Integración | Hecha | 0029, 0012, 0008 |
| 030 | [El verdor de cada celda se publica](../stories/vegetacion/historia-030-publicar-el-verdor.md) | Integración | Hecha | 0010 |
| 030b | [El aspecto de la hierba, en datos](../stories/vegetacion/historia-030b-aspecto-de-la-hierba-en-datos.md) | Datos | Hecha | 0017, 0007 |
| 031 | [El verde llega al terreno por partes](../stories/vegetacion/historia-031-cola-del-tinte-verde.md) | Lógica | Hecha | 0017 |
| 032 | [El verdor llega a la tarjeta gráfica](../stories/vegetacion/historia-032-el-verdor-en-la-tarjeta.md) | Integración | Hecha | 0017 |
| 032c | [La cola del verde no repite lo ya subido](../stories/vegetacion/historia-032c-la-cola-del-verde-no-repite.md) | Lógica | Hecha | 0017 |
| 032b | [La orilla reverdece en pantalla](../stories/vegetacion/historia-032b-la-orilla-reverdece.md) | Visual | Implementada | 0017 |
| 040b | [La hierba ralea al alejarse del agua](../stories/vegetacion/historia-040b-la-hierba-ralea-al-alejarse-del-agua.md) | Datos | Lista | 0007, 0013 |
| 040b-2 | [En la grava solo salen plantas sueltas](../stories/vegetacion/historia-040b-2-en-la-grava-solo-plantas-sueltas.md) | Visual | Lista | 0017 |
| 040b-3 | [De la grava a la tierra sin escalón](../stories/vegetacion/historia-040b-3-de-la-grava-a-la-tierra-sin-escalon.md) | Visual | Lista | 0017 |
| 021b | [Al empezar la partida, la ribera ya está verde](../stories/vegetacion/historia-021b-la-hierba-empieza-en-su-sitio.md) | Integración | Hecha | 0013, 0029 |
| 038 | [Zanja, presa y verano seco, comprobados](../stories/vegetacion/historia-038-zanja-presa-y-verano-seco.md) | Integración | Hecha | 0002, 0013 |
| 039 | [Coste con el valle verde y revisión final](../stories/vegetacion/historia-039-coste-y-revision-final.md) | Integración | Bloqueada (032b, 038) | 0002, 0017 |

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

### La humedad de verdad (después del MVP)
Van con la infiltración de hidrología: 034 → hidrología 033a → 034b → 021 → hidrología 039e → 041 → 041b.

| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 034 | [Cuánta agua se lleva el aire en cada estación](../stories/vegetacion/historia-034-evaporacion-por-estacion.md) | Datos | Lista | 0007, 0013 |
| 021 | [La partida lee la humedad publicada](../stories/vegetacion/historia-021-la-partida-lee-la-humedad.md) | Integración | Bloqueada (aplazada; hidrología 034b) | 0013, 0029 |
| 041 | [La hierba deja la humedad por cercanía](../stories/vegetacion/historia-041-la-hierba-deja-la-cercania.md) | Integración | Bloqueada (aplazada; 021, hidrología 039e) | 0013, 0029 |
| 041b | [Se quitan los datos de la humedad por cercanía](../stories/vegetacion/historia-041b-retirar-los-datos-de-la-cercania.md) | Lógica | Bloqueada (aplazada; 041) | 0007 |

## Riesgos y avisos
- **Sin evaporación ni infiltración, el agua quieta no baja nunca.** La hierba de un embalse, una charca o una zanja llena sigue verde todo el año. En verano solo se agosta la orilla de la que se retira el río y lo que el jugador deja sin agua. Detalle en la 038; pregunta 17.
- **La cercanía no mira el desnivel ni los muros:** lo alto de un talud a menos de 12 m del agua también reverdece.
- **En arena y grava la hierba será rala.** Con la fertilidad aprobada, y aunque sobre agua, la hierba llega al 100 % en limo y arcilla, al 37 % en arena y al 12 % en grava. Se respeta y solo se refuerza el color en pantalla (usuario, 2026-12-24; pregunta 14).
- **El río no se seca en verano:** baja al 10 % del caudal de primavera. La orilla del propio río puede seguir verde sin presa; el contraste se verá en lo que solo moja la presa. Lo mide la 038.
- **Hoy no llueve en la partida** (no hay clima). El erial no reverdece nunca; todo el verde sale del río, la zanja y la presa.
- **La memoria queda en el tope exacto** (128 MB a 4 km): la próxima capa por celda, de quien sea, no cabe sin subirlo. Antes de ella se estudia si se puede subir (ADR-0008, pregunta 11).
- **Hueco entre épicas (después del MVP):** hidrología 034b publica la humedad, pero nadie cambia el lector vacío de la partida. Lo recoge la 021.

- **Grava y distancia (usuario, 2026-12-30):** la grava deja de pintarse de verde (040b-2; sustituye para ella al «reforzar el color» de la pregunta 14), el borde con la tierra se difumina (040b-3) y la franja se estrecha en degradado de 4 a 12 m (040b; respuesta a la pregunta 18, pide cambiar F1). El río va por 120 m de lecho de grava y, con el caudal nuevo (`r1219-caudal`), no desborda: `[PREGUNTA: aplicada la recomendada]` la orilla del río queda gris con matas y la franja verde se ve donde el agua llega a otros suelos; la «Visión general» y lo que diga la 039 se leen así.

## Archivos disputados
| Archivo | Historias | Con quién choca (reclamos del 2026-12-24) |
|---|---|---|
| `Session/GameSession.cs` | 021b, 029, 030 | r323 |
| `Session/SessionPorts.cs`, `AbsentPorts.cs` | 021 (después del MVP) | r323 |
| `data/ecology/vegetation/vegetation.*`, `VegetationParameters.cs`, `VegetationBinding.cs` | 040 | Nadie |
| `Content/BaseGameContent.cs` | 002 | r748 |
| `Session/SessionWater.cs` | 021, 034 (después del MVP) | hidrología 032a, 033a y 034a |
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
- La humedad de verdad y la retirada de la provisional (034, 021, 041 y 041b).
- La materia orgánica que la hierba entrega al suelo (`OrganicMatterTally`, historia 029) no se guarda ni entra en el hash: hoy nadie la lee y tras cargar empieza en 0. El sistema de suelo la sustituye por un estado propio, con hash y guardado.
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

1. Resuelta (usuario, 2026-12-24): permiso dado para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/`.
2. Resuelta (usuario, 2026-12-24: «Si»): cuatro valores fijos en `data/water/hydrology/` hasta que haya clima (4, 7, 3 y 1 mm al día, los de clima). Escrito en la especificación de hidrología, «Parámetros». Los pone la 034.
3. `[PREGUNTA: aplicada la recomendada]` Fertilidad fija por sustrato en datos (grava 2,5; arena 7,5; limo 20; arcilla 25) hasta que haya sistema de suelo.
5. Resuelta (usuario, 2026-12-24): «Añade la hierba». Está en la tabla de ADR-0008 D9 y la rejilla queda en 128 de 128 MB. Si se puede subir el límite, ADR-0008 pregunta 11.
8. Resuelta por el recorte: la fase 1 no espera al spike.
11. `[PREGUNTA: aplicada la recomendada]` CA-18 pide que en el erial la hierba sea 0 tras el primer verano. Con el agostamiento aprobado (0,03 por día) solo es exacto donde nunca hubo hierba; donde la había queda el 6,5 %. Recomendado: dejar los valores y aclarar CA-18 en `pruebas.md` (borrador). La alternativa, subir el agostamiento a 0,05 (quedaría un 1 %), cambia la especificación.
12. Resuelta por el recorte: plantar a mano no entra en el MVP.
13. `[PREGUNTA: aplicada la recomendada]` La hierba agostada se ve pajiza, como pide la especificación. Como en el MVP no se pudre, ese color se queda donde hubo hierba hasta que vuelva el verde. La alternativa es no dibujarla y ver el suelo desnudo.
14. Resuelta (usuario, 2026-12-24: «Si»): en arena la hierba cubre como mucho un 37 % y en grava un 12 %; se respeta y solo se refuerza el color en pantalla (030b y 032b).
15. `[PREGUNTA: aplicada la recomendada]` En el MVP la hierba lee el agua pero no la cambia: ni da sombra al suelo ni bebe (008, 033 y 035, aplazadas). No se nota en la escena y ahorra tres historias y memoria.
16. `[PREGUNTA: aplicada la recomendada]` En cuántos escalones se envía el verdor a la pantalla es una constante técnica, no un dato de `data/` (030): la simulación no lee los datos de presentación. La alternativa es un parámetro de simulación en `data/`, que entraría en el hash.
17. `[PREGUNTA]` Sin evaporación, el verano casi no se nota: solo donde se retira el río. ¿Vale así para el MVP? Es probable que ni eso: con una estimación de Manning **sin medir** (revisión r819), el río lleva unos 35 cm de agua en primavera y 9 cm en verano, los dos dentro del cauce y visibles, así que su orilla no se movería y solo se retiraría lo desbordado en el pico de 3 días. Recomendado: sí, y decidirlo con la medida de la 038 (cuántos metros de verde pierde la orilla). Las fichas no añaden ninguna regla. **Medido por la 038** (2026-12-28, cauce recto de prueba con el caudal del juego, sin la avenida): la orilla pierde **0 m** en verano (10 m de franja en primavera y en verano).
18. `[PREGUNTA: aplicada la recomendada]` Con los valores aprobados la franja verde es de unos 10 m, no de 2 a 4: la hierba está a pleno verdor hasta 11,2 m del agua, porque le basta un 15 % de humedad. Recomendado: dejarlo y juzgarlo en pantalla; estrecharla es cambiar `reach_m` en los datos (040).
19. `[PREGUNTA: aplicada la recomendada]` La distancia al agua se mide de centro a centro de celda, como en la generación del mapa y en hidrología (040).
20. `[PREGUNTA: aplicada la recomendada]` La regla provisional se retira en la 041, no en hidrología 033a: al montar el suelo aún no hay foto de la humedad, y el juego con ventana no la tiene hasta la 039e.

De lo aplazado (se preguntan al retomarlo):

4. `[PREGUNTA: aplicada la recomendada]` Una planta muerta se queda en pie, sin pudrirse, hasta que haya descomposición.
6. `[PREGUNTA]` ¿En qué carpeta de `data/` va el catálogo de aspectos? (RI10 de `render-de-instancias.md`.) Recomendado: `data/game/aspects/`.
7. `[PREGUNTA]` ¿Mallas de árbol provisionales (Kenney o formas simples)? Recomendado: provisionales.
9. `[PREGUNTA]` ¿Cuántas plantas resistentes, como mínimo, deben seguir vivas a los 10 años sin tocar nada? La 038 solo comprueba ya la hierba de la ribera.
10. `[PREGUNTA]` ¿Las historias 017 a 019 se quedan aquí o pasan a `render-de-instancias`? Recomendado: aquí.

## Definición de hecho de la épica
- Las 20 historias del MVP cerradas con `/story-done` y ningún hallazgo serio o medio abierto. Las aplazadas no cuentan.
- Los criterios de la tabla que son del MVP, verificados con test o captura.
- Soak de 10 días en PASS y línea base renovada con OK del usuario.
- El usuario ha visto en el juego la escena de la «Visión general».

## Cambio de diseño del 2026-12-30 (comida que se estropea y nopal)
El nopal gana dispersión por la fruta y plaga (CN9, CN10): al retomar las aplazadas, sus criterios se amplían con `ecologia/vegetacion`, reglas 16, 28 y 30. Filas pendientes en [comida-y-nopal](comida-y-nopal.md). Ninguna historia cerrada se reabre.
