# Épica: Obras hidráulicas
> **Capa**: Núcleo `[PREGUNTA: aplicada la recomendada: Núcleo, como hidrología, porque D1–D6 de ADR-0020 cambian el solver del agua]` · **Estado**: Abierta (lo jugable mínimo) · **MVP**: sí (decisión del usuario, 2026-12-29: las acequias completas entran en el MVP) · **Historias**: 67 y 2 prototipos (el aspecto y la 042); la 016 y la 017 están partidas y no cuentan (20 hechas, 24 implementadas, 5 listas y 18 bloqueadas; contadas en las cabeceras el 2026-12-31)
> **Especificación**: `docs/10-sistemas/agua/obras-hidraulicas/especificacion.md` (aprobada) · **Pruebas**: `pruebas.md` del mismo subsistema (aprobado) · **Módulo**: Agua (`TheGrass.Simulation.Water`; adaptador `TheGrass.WaterGpu`)
> **Manifiesto de control**: 2026-12-12b · Creada el 2026-12-20 (sesión r437, permiso del usuario del 2026-12-20) por el hueco H5 de `production/informes/revisiones/auditoria-spikes-2026-12-19.md`: hidrología dice «Fuera de esta épica: canales de cara, conductos y compuertas (ADR-0020, D1–D6; obras hidráulicas)» y esa épica no existía.

## Visión general
Acequias, conductos bajo muro y compuertas dentro del solver del agua: los campos por cara de la rejilla, la acequia como entidad con su trazo, el formato en la GPU y en la gemela, el planificador de subpasos con canales, el conducto C3KF y la compuerta de fondo. Lo que ya existe no se repite: el contrato de extracciones y el reparto a igual fracción (ADR-0020 D7 y D8) están en hidrología, y la función pura que pasa del trazo a las caras está hecha (geometría compartida 014).

Lo jugable mínimo de la acequia está escrito; shaduf y pozo quedan sin historia. La compuerta y el paso bajo muro (OH5, OH6 y OH7), con la pared y la acequia de piedra, van en la épica [acequias-que-riegan](acequias-que-riegan.md) (decisión del usuario, 2026-12-31).

**Tamaño libre y toma (usuario, 2026-12-29).** Ancho y hondo de 0,2 a 1 m elegidos con botones, el hondo medido desde la orilla, toma ajustable, fondo plano por defecto, corte máximo de 1,5 m y roce de las paredes. Trae las historias 034 a 045 y rehace la 031. Fuente: [propuesta con las respuestas](../../docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md).

**Desagüe de los extremos (usuario, 2026-12-29).** El extremo de una acequia que toca terreno más bajo que su fondo, natural o excavado, queda abierto, sin aviso: historia 046. Y una acequia infiltra solo por lo que moja (033; nota aprobada).

**El sentido del agua (usuario, 2026-12-31).** El fondo lo decide el terreno, no el trazo; botón «a nivel»; continuar una acequia construida no deja escalón. Trae 015g, 015h y 015i y rehace la 015e. Fuente: [informe](../informes/sentido-del-agua-2026-12-31.md) e [impacto](../informes/cambios-de-diseno/impacto-2026-12-31-sentido-del-agua.md).

**El alcance crece: toca `/scope-check` antes de repartir las nuevas.** La épica pasa de 32 a 44 historias (+38 %), más el prototipo 042; el límite de la práctica 2 de épica es +25 %. La propuesta calculaba 9 historias nuevas; son 12 porque, al contar archivos, sale la marca de boca en la rejilla (044) y el dibujo se parte en dos (043 y 045), y el usuario añade el desagüe de los extremos (046).

**Partición de la 016 (r1242, 2026-12-31).** Pasa de 1 a 7 historias sin alcance nuevo: salían 7 archivos o más. La 053, aprobada en la especificación y sin historia, añade 2.

## Orden de lo que queda
1. **Agua**: 010 → 034 (medir) → 036 (paredes) → 037 (boca) → 038 (boca en la GPU) → 046 (desagüe de los extremos; también espera a la 044). La 012a, tras la 010.
2. **Datos y estado**, a la vez que lo anterior: 035 → 039, y 044 suelta.
3. **040** (construir con tamaño y toma) junta las dos ramas. Después, 012b (basta la 038), 031 (también espera a la 046) y 032.
4. **Herramienta**: 014 → 041 → 015 (con la 015a, que puede ir ya) → 015g → 015h → 015i → 015e. **Primera acequia trazable**: 016a, en cuanto estén la 031 y la 032, sin esperar a la 015g ni a las siguientes `[PREGUNTA: aplicada la recomendada]`. Después 016b → 016c → 016f; 016d → 016e (con la 015h); y 016g, jugada, al final.
5. **Dibujo**, en paralelo con el agua: 042 (prototipo) → 043 (también espera a la 039) → 045; 017g ya; 017h, 017f, 017i y 017j al final.
6. 033, tras la 046; antes de montar el suelo (hidrología 033a).
7. **Quitar una acequia**: 053 (la orden, tras integrar r1238-031-032) → 053-2 (la ficha, tras la 017f y la herramientas-de-trazado 020).

Si en la 034 el agua de 0,2 m tiembla o llega mal, se para y el usuario decide si el mínimo sube a 0,3 m. La 032 espera además la revisión de criterios de `qa-tester`.

## Historias
El usuario autorizó las carpetas nuevas el 2026-12-23. Detalle: [propuesta de r685](../stories/obras-hidraulicas/propuesta-para-la-epica.md).

| Id | Historia | Tipo | Est. | Archivos | Depende de | Estado |
|---|---|---|---|---|---|---|
| — | [Prototipo del aspecto](../../prototypes/aspecto-acequia/README.md) | Prototipo | 1 día | — | — | PROCEED, opción E (usuario, 2026-12-29) |
| 001 | [Datos de los tipos de acequia](../stories/obras-hidraulicas/historia-001-datos-de-los-tipos-de-acequia.md) | Datos | S | 5 | carpetas (usuario) | Hecha |
| 002 | [Puerto: los canales llegan al agua](../stories/obras-hidraulicas/historia-002-puerto-los-canales-llegan-al-agua.md) | Lógica | M | 5 | — | Hecha |
| 003 | [Solera F1](../stories/obras-hidraulicas/historia-003-solera-de-la-acequia-f1.md) | Lógica | S | 2 | 001 | Hecha |
| 004 | [La acequia como entidad](../stories/obras-hidraulicas/historia-004-la-acequia-como-entidad.md) | Lógica | M | 5 | 001 | Hecha |
| 005 | [Construir acequia al instante](../stories/obras-hidraulicas/historia-005-trazar-una-acequia-al-instante.md) | Lógica | M | 5 | 003, 004 | Hecha |
| 006 | [Cableado en la partida](../stories/obras-hidraulicas/historia-006-cableado-de-la-acequia-en-la-partida.md) | Integración | S | 6 | 002, 005 | Hecha |
| 007 | [Zanja de una celda y su nivel](../stories/obras-hidraulicas/historia-007-zanja-de-una-celda-y-su-nivel.md) | Lógica | S | 3 | 002 | Hecha |
| 008 | [Caudal de canal como estado](../stories/obras-hidraulicas/historia-008-caudal-de-canal-como-estado.md) | Lógica | S | 5 | 002 | Hecha |
| 009 | [El agua corre (gemela)](../stories/obras-hidraulicas/historia-009-el-agua-entra-y-corre-por-la-acequia-gemela.md) | Lógica | L | 3 | 006, 007, 008 | Hecha |
| 010 | [Subpasos SCp](../stories/obras-hidraulicas/historia-010-subpasos-con-acequias-scp.md) | Lógica | S | 4 | 007, 009 | Hecha |
| 011 | [Canales en la GPU (TFx)](../stories/obras-hidraulicas/historia-011-canales-en-la-gpu-formato-tfx.md) | Integración | M | 6 | 002, 007, 008 | Hecha |
| 012 | [El agua corre en la GPU](../stories/obras-hidraulicas/historia-012-el-agua-corre-por-la-acequia-en-la-gpu.md) | Integración | L | 4 | 009, 011 | Hecha |
| 012a | [Subpasos con acequias en la GPU](../stories/obras-hidraulicas/historia-012a-subpasos-con-acequias-en-la-gpu.md) | Integración | S | 3 | 010, 011, 012, 048 | Hecha |
| 012a2 | [Una sola constante de lado de celda](../stories/obras-hidraulicas/historia-012a2-una-sola-constante-de-lado-de-celda.md) | Integración | S | 3 | 012a | Hecha |
| 012b | [La lámina de la acequia en la GPU](../stories/obras-hidraulicas/historia-012b-la-lamina-de-la-acequia-en-la-gpu.md) | Integración | S | 3 | 012, 038 | Implementada |
| 013 | [Publicar las acequias](../stories/obras-hidraulicas/historia-013-publicar-las-acequias-a-la-vista.md) | Lógica | S | 4 | 006 | Hecha |
| 014 | [Evaluador del plano](../stories/obras-hidraulicas/historia-014-evaluador-del-plano-de-acequias.md) | Lógica | M | 4 | 003, 005, 040 | Hecha |
| 015a | [Pasos de los botones](../stories/obras-hidraulicas/historia-015a-paso-de-pendiente-de-la-acequia.md) | Datos | S | 3 | — | Hecha |
| 015b | [Datos de la herramienta](../stories/obras-hidraulicas/historia-015b-datos-de-la-herramienta-de-acequias.md) | Datos | S | 4 | — | Hecha |
| 015c | [Selector y textos](../stories/obras-hidraulicas/historia-015c-selector-y-textos-de-acequias.md) | Lógica | S | 5 | 015b | Hecha |
| 015d | [Opciones por trazo](../stories/obras-hidraulicas/historia-015d-opciones-de-la-acequia-por-trazo.md) | Lógica | M | 5 | 015b, 015c | Hecha |
| 015f | [El ancho nuevo antes de la primera cara](../stories/obras-hidraulicas/historia-015f-el-ancho-nuevo-antes-de-la-primera-cara.md) | Lógica | S | — | 015 | Hecha |
| 015g | [El fondo lo decide el terreno](../stories/obras-hidraulicas/historia-015g-el-fondo-lo-decide-el-terreno.md) | Lógica | S | 4 | 015 | Hecha |
| 015h | [Acequia a nivel](../stories/obras-hidraulicas/historia-015h-acequia-a-nivel.md) | Lógica | M | 5 | 015g | Hecha |
| 015i | [Continuar una acequia construida](../stories/obras-hidraulicas/historia-015i-continuar-una-acequia-construida.md) | Lógica | S | 3 | 015g, 015h | Hecha |
| 015e | [El tramo nuevo no queda más alto](../stories/obras-hidraulicas/historia-015e-el-tramo-nuevo-no-empieza-mas-alto.md) | Lógica | S | 5 | 015g, 015h, 015i | Hecha |
| 015 | [Controlador de la herramienta](../stories/obras-hidraulicas/historia-015-controlador-de-la-herramienta-de-acequias.md) | Lógica | M | 4 | 015b, 015c, 015d | Hecha |
| 016 | [Trazar en el valle](../stories/obras-hidraulicas/historia-016-trazar-una-acequia-en-el-valle.md) | Visual | — | — | — | Partida (2026-12-31) en 016a a 016g; no se ejecuta |
| 016a | [Trazar y confirmar con el botón](../stories/obras-hidraulicas/historia-016a-trazar-y-confirmar-una-acequia.md) | Integración | M | 5 | 031, 032 | Hecha |
| 054 | [Los subpasos y la velocidad del agua](../stories/obras-hidraulicas/historia-054-los-subpasos-y-la-velocidad-del-agua.md) | Lógica | M | 9 (aprobado) | 031 | Hecha |
| 055 | [Una acequia no es mayor que su celda](../stories/obras-hidraulicas/historia-055-una-acequia-no-es-mayor-que-su-celda.md) | Lógica | S | 1 | 032 | Hecha |
| 016b | [El plano dibujado](../stories/obras-hidraulicas/historia-016b-el-plano-de-acequias-dibujado.md) | Visual | M | 4 | 016a | Implementada |
| 016c | [Fantasma recortado](../stories/obras-hidraulicas/historia-016c-fantasma-de-la-acequia-recortado.md) | Visual | M | 5 | 016b | Hecha |
| 016d | [Botones de tamaño, toma y pendiente](../stories/obras-hidraulicas/historia-016d-botones-de-tamano-toma-y-pendiente.md) | UI | S | 5 | 016a | Hecha |
| 016e | [Botón «A nivel»](../stories/obras-hidraulicas/historia-016e-boton-a-nivel.md) | UI | S | 5 | 015h, 016d | Hecha |
| 016f | [Acequias en curva](../stories/obras-hidraulicas/historia-016f-acequias-en-curva.md) | Integración | M | 5 | 016c | Implementada |
| 016g | [Jugar las acequias y medir](../stories/obras-hidraulicas/historia-016g-jugar-las-acequias-en-el-valle.md) | Visual | M | 0 | 015e, 015g, 015h, 015i, 016b a 016f, 017i | Bloqueada (015e, 015g, 015h, 015i, 016b a 016f y 017i) |
| 017 | [Ver la acequia y su agua](../stories/obras-hidraulicas/historia-017-ver-la-acequia-y-su-agua.md) | Visual | — | — | — | Partida (2026-12-29) en 017a a 017j; no se ejecuta |
| 017a | [Hueco en la GPU](../stories/obras-hidraulicas/historia-017a-hueco-de-gpu-para-la-acequia.md) | Visual | M | 4 | — | Hecha |
| 017b | [Datos de aspecto](../stories/obras-hidraulicas/historia-017b-datos-de-aspecto-de-la-acequia.md) | Datos | S | 4 | — | Hecha |
| 017c | [Campo de la acequia](../stories/obras-hidraulicas/historia-017c-campo-de-la-acequia.md) | Lógica | M | 5 | 013, 017b | Hecha |
| 017d | [Teselas en la tarjeta](../stories/obras-hidraulicas/historia-017d-teselas-de-la-acequia-en-la-tarjeta.md) | Integración | S | 4 | 017b, 017c | Hecha |
| 017e | [El terreno la talla](../stories/obras-hidraulicas/historia-017e-el-terreno-talla-la-acequia.md) | Visual | M | 4 | 017a, 017d | Hecha |
| 017f | [Se ve en el valle](../stories/obras-hidraulicas/historia-017f-la-acequia-se-ve-en-el-valle.md) | Visual | S | 3 | 013, 016a, 017e | Implementada |
| 017g | [Malla de la cinta](../stories/obras-hidraulicas/historia-017g-malla-de-la-cinta-de-agua.md) | Lógica | S | 2 | 013, 017c | Hecha |
| 017h | [El agua dentro](../stories/obras-hidraulicas/historia-017h-la-cinta-de-agua-dibujada.md) | Visual | M | 5 | 012b, 017d, 017e, 017g | Hecha |
| 017i | [El agua en el valle](../stories/obras-hidraulicas/historia-017i-el-agua-de-la-acequia-en-el-valle.md) | Visual | S | 2 | 012, 012a, 016a, 017f, 017h, 045 | Bloqueada (017f, 017h y 045) |
| 017j | [De lejos, sin rayas](../stories/obras-hidraulicas/historia-017j-la-acequia-de-lejos.md) | Visual | S | 3 | 017i | Bloqueada (017i) |
| 031 | [Agua entre zanja excavada y acequia](../stories/obras-hidraulicas/historia-031-agua-entre-zanja-excavada-y-acequia.md) | Integración | M | 0 (tests) | 040, 046 | Hecha |
| 032 | [Uniones de acequias con agua](../stories/obras-hidraulicas/historia-032-uniones-de-acequias-con-agua.md) | Integración | M | 0 (tests) | 036, 037, 040 | Hecha |
| 033 | [Infiltración desde la acequia](../stories/obras-hidraulicas/historia-033-infiltracion-desde-la-acequia.md) | Lógica | M | 5 | 007, 009, 037, 046 | Lista |
| 034 | [Medir de 0,2 a 1 m](../stories/obras-hidraulicas/historia-034-medir-acequias-de-02-a-1-m.md) | Integración | M | 0 (tests) | 010 | Hecha |
| 035 | [Un tipo con rangos](../stories/obras-hidraulicas/historia-035-un-tipo-de-acequia-con-rangos.md) | Datos | S | 4 | — | Hecha |
| 036 | [Roce de las paredes](../stories/obras-hidraulicas/historia-036-roce-de-las-paredes.md) | Lógica | M | 3 | 034 | Implementada |
| 037 | [La boca en la gemela](../stories/obras-hidraulicas/historia-037-la-boca-en-f1-y-en-la-gemela.md) | Lógica | M | 3 | 036 | Hecha |
| 038 | [La boca en la GPU](../stories/obras-hidraulicas/historia-038-la-boca-en-la-gpu.md) | Integración | S | 2 | 037 | Hecha |
| 039 | [Estado con tamaño y bocas](../stories/obras-hidraulicas/historia-039-estado-y-guardado-con-tamano-y-bocas.md) | Lógica | S | 4 | 035 | Hecha |
| 040 | [Construir con tamaño y toma](../stories/obras-hidraulicas/historia-040-construir-acequia-con-tamano-y-toma.md) | Lógica | M | 5 | 037, 038, 039, 044, 051 | Hecha |
| 041 | [Recortar en la boca y partir](../stories/obras-hidraulicas/historia-041-recortar-en-la-boca-y-partir-al-cruzar.md) | Lógica | M | 5 | 014, 040, 052 | Hecha |
| 042 | [Prototipo del dibujo de 0,2 m](../stories/obras-hidraulicas/historia-042-prototipo-del-dibujo-de-02-m.md) | Prototipo | 1 día | 0 | 017e | Hecha |
| 043 | [Campo con eje y ancho](../stories/obras-hidraulicas/historia-043-campo-de-la-acequia-con-eje-y-ancho.md) | Lógica | M | 5 | 039, 042 | Hecha |
| 044 | [Marca de boca en la rejilla](../stories/obras-hidraulicas/historia-044-la-marca-de-boca-en-la-rejilla.md) | Lógica | S | 6 | — | Hecha |
| 045a | [Datos del dibujo de la acequia estrecha](../stories/obras-hidraulicas/historia-045a-datos-del-dibujo-de-la-acequia-estrecha.md) | Datos | S | 4 | 043 | Hecha |
| 045 | [El terreno talla las estrechas](../stories/obras-hidraulicas/historia-045-el-terreno-talla-acequias-estrechas.md) | Visual | — | — | — | Partida (2027-01-01) en 045b a 045e; no se ejecuta |
| 045b | [Las teselas nuevas van a la tarjeta](../stories/obras-hidraulicas/historia-045b-las-teselas-del-campo-nuevo-van-a-la-tarjeta.md) | Integración | S | 4 | 043, 045a | Lista |
| 045c | [El agua no sabe la forma del campo](../stories/obras-hidraulicas/historia-045c-el-agua-pregunta-a-la-acequia-sin-saber-su-forma.md) | Visual | S | 4 | — | Lista |
| 045d | [El terreno talla con el campo nuevo](../stories/obras-hidraulicas/historia-045d-el-terreno-talla-con-el-campo-nuevo.md) | Visual | M | 5 | 045b, 045c | Bloqueada (045b y 045c) |
| 045e | [Retirar el campo antiguo](../stories/obras-hidraulicas/historia-045e-retirar-el-campo-antiguo-de-la-acequia.md) | Lógica | S | por contar | 045d | Bloqueada (045d) |
| 046 | [Desagua en terreno más bajo](../stories/obras-hidraulicas/historia-046-la-acequia-desagua-en-terreno-mas-bajo.md) | Lógica | M | 4 | 037, 038, 044 | Hecha |
| 056 | [Cancelar junto a una acequia termina](../stories/obras-hidraulicas/historia-056-cancelar-una-obra-junto-a-una-acequia-termina.md) | Integración | S | 2 | — | Hecha |
| 057 | [Continuar un plano en cola](../stories/obras-hidraulicas/historia-057-continuar-un-plano-todavia-en-cola.md) | Lógica | M | 4 | — | Hecha |
| 058 | [No hay acopio sobre una acequia](../stories/obras-hidraulicas/historia-058-no-hay-acopio-sobre-una-acequia.md) | Lógica | S | 4 | — | Hecha |
| 058a | [No se traza sobre un acopio](../stories/obras-hidraulicas/historia-058a-no-se-traza-una-acequia-sobre-un-acopio.md) | Lógica | S | 4 | 057 | Hecha |
| 058b | [El motivo del acopio, aparte](../stories/obras-hidraulicas/historia-058b-el-motivo-del-acopio-se-dice-aparte.md) | Lógica | S | 5 | 058a | Hecha |
| 059 | [La acequia no corta un cruce](../stories/obras-hidraulicas/historia-059-una-acequia-no-corta-la-explanada-de-un-cruce.md) | Lógica | S | 3 | 057, 058a | Hecha |
| 060 | [El soak construye obras](../stories/obras-hidraulicas/historia-060-el-soak-construye-zanjas-muros-y-acequias.md) | Integración | M | 0 (tests) | 056, 057, 058, 058a, 059 | Lista |
| 061 | [El plano señala la cara que falla](../stories/obras-hidraulicas/historia-061-el-plano-senala-la-cara-que-falla.md) | Visual | por estimar | por contar | — | Bloqueada (por detallar) |
| 062 | [Aviso del punto demasiado cercano](../stories/obras-hidraulicas/historia-062-avisar-del-punto-demasiado-cercano.md) | UI | S | — | — | Partida (la recoge la 065) |
| 063 | [Tests de que el agua se invierte](../stories/obras-hidraulicas/historia-063-tests-de-que-el-agua-se-invierte.md) | Lógica | S | 0 | — | Lista |
| 064 | [La silueta de lo dibujado se distingue](../stories/obras-hidraulicas/historia-064-la-silueta-de-lo-dibujado-se-distingue.md) | Visual | S | 5 | — | Lista |
| 065 | [Un clic que no pone nada dice por qué](../stories/obras-hidraulicas/historia-065-un-clic-que-no-pone-nada-dice-por-que.md) | UI | S | 3 | — | Lista |
| 066 | [«En cola» respeta los anchos](../stories/obras-hidraulicas/historia-066-en-cola-respeta-el-ancho-de-cada-trazo.md) | Visual | S | 3 | — | Lista |
| 067 | [La sombra de la acequia no sale rota](../stories/obras-hidraulicas/historia-067-la-sombra-de-la-acequia-no-sale-rota.md) | Visual | S | 1 | — | Lista |
| 047 | [Dato del largo mínimo](../stories/obras-hidraulicas/historia-047-dato-del-largo-minimo-de-cara.md) | Datos | S | 4 | 010 | Hecha |
| 048 | [Las caras cortas cuentan como el mínimo](../stories/obras-hidraulicas/historia-048-las-caras-cortas-cuentan-como-el-minimo.md) | Lógica | S | 4 | 047 | Hecha |
| 049 | [El caudal no depende de los subpasos](../stories/obras-hidraulicas/historia-049-la-difusion-y-los-subpasos-en-las-acequias.md) | Lógica | M | por contar | 010 | Lista |
| 050 | [El tope no frena la acequia en pendiente](../stories/obras-hidraulicas/historia-050-el-tope-frena-la-acequia-en-pendiente.md) | Integración | M | por contar | 036 | Hecha |
| 051 | [Subpasos al abrir una boca](../stories/obras-hidraulicas/historia-051-subpasos-al-abrir-una-boca.md) | Lógica | M | 3 | 037, 038 | Hecha |
| 052 | [Un solo comando por plano](../stories/obras-hidraulicas/historia-052-un-solo-comando-por-plano-de-acequias.md) | Lógica | M | 4 | 014 | Hecha |
| 053 | [Quitar una acequia (la orden)](../stories/obras-hidraulicas/historia-053-quitar-una-acequia.md) | Lógica | M | 5 | 005, 006, 013, 046, 052 | Lista (tras integrar r1238-031-032) |
| 053-2 | [La ficha de la acequia](../stories/obras-hidraulicas/historia-053-2-la-ficha-de-la-acequia.md) | UI | M | 5 | 053, 017f, herramientas 020 | Bloqueada (053, 017f y herramientas-de-trazado 020) |

## Decisiones que la gobiernan
- **ADR-0020** (aprobado el 2026-12-03, D1–D6) y sus notas posteriores: S-7d (TFx, 2026-12-03), S-7e (compuerta de fondo GR, 2026-12-03), compuerta en una cara de conducto (2026-12-03), S-7f y S-7g (estabilidad, 2026-12-04) y activación de trozos con conductos (2026-12-12).
- **ADR-0001** (nota del 2026-12-04: `factor_cfl_2d` 0,8 y `theta_difusion` 0,9) para la estabilidad del depósito; su implementación es de hidrología.
- **TR-ohid-003** (respuesta de la compuerta al agua), `resuelto` por ADR-0020 D6 con la nota de S-7e.

## Lo que ya existe fuera de esta épica
| Qué | Dónde | Estado |
|---|---|---|
| Del trazo a las caras (reparto `T/n`, ida y vuelta, lista de caras) | [geometría compartida 014](../stories/geometria-compartida/historia-014-acequias-caras-y-uniones.md) | Hecha (desbloqueada por S-7d el 2026-12-03; la auditoría la daba por bloqueada) |
| Contrato de extracciones BT y reparto (ADR-0020 D7, D8) | [hidrología](hidrologia.md) 006, 024a, 024 | Hechas |

## Pendiente
Una fila por decisión, condición o spike que alimenta la épica. Las fichas de S-7, S-7b, S-7c, S-7d, S-7e, S-7f y S-7g tienen `## Destino` (S-7b, S-7c, S-7d, S-7f y S-7g en la sesión r439; S-7 y S-7e en la r467, 2026-12-20) y sus filas B apuntan aquí con «epica aplazada: obras-hidraulicas».

| Id | Pendiente | Decisión o fuente (ruta:ancla) | Spike (Destino) | Disparador |
|---|---|---|---|---|
| OH1 | Campos por cara: `channelLength`, `opening`, marca `conduit`; la fila existe mientras hay canal; `ChannelEdits` con los seis campos; la tabla de caras es estado (hash y guardado) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D1 | S-7 `spike-esquina-canales` y S-7c `spike-acequias-libres` (C2) | Primera historia de la épica |
| OH2 | La acequia como entidad: trazo canónico, tipo, pendiente, soleras fijadas y estado de obra; cadena de caras derivada y comprobada al cargar; el comando lleva trazo y lista de caras y el manejador la comprueba; se rechazan radios por debajo del mínimo de OH8 y trazos que se tocan a sí mismos (`cara_con_canal`) | ADR-0020 D2 y D10 | S-7c `spike-acequias-libres` (C2, C10) | Tras OH1 |
| OH3 | Formato TF en la GPU con la mejora TFx (bit «extendida») y la misma marca por trozo en la gemela; presupuesto ≤ 5 % (0 y 200 acequias) y ≤ 10 % (2.000). La medida sin acequias se repite en la historia (TFx quedó 0,6 puntos sobre TF). Largo de cara en cm (9 bits). La gemela con activación por celda (PFc) `[PREGUNTA: aplicada la recomendada del spike S-7d: la nota de ADR-0020 la mide sin adoptarla]`. Se mide el coste de un `ChannelEdit` con TF (PF de recambio si sale caro) y el coste con la activación dispersa real (listas de trozos) y el render, a 4 y 8 km (criterios 1 y 5 de ADR-0020) | ADR-0020 D3 (pregunta 2), nota «S-7d, núcleo TFx» y «Criterios de validación» 1 y 5 | S-7b `spike-coste-canales` (K1, K2, K4) y S-7d `spike-nucleo-canales` (X1, X3, X4, X6); S-7c (C6) | Tras OH1 |
| OH4 | Planificador SCp: `maxChannelDepth` en el resumen y N = máx(N₁, N₂) con la cara de canal más corta | ADR-0020 D4 | S-7b `spike-coste-canales` (K3) | Tras OH1 |
| OH5 | Conducto bajo muro C3KF: enlace de A a B, techo, pérdida y salida libre; solo cruce recto de un muro de una celda; demoler el muro deja canal abierto; `conduit_local_loss` (ADR-0020: `perdida_local_conducto`) = 1,5 (1,0–2,8) y `conduit_height_m` (ADR-0020: `altura_conducto_m`) = 0,5 (0,2–1) en la carpeta de OH8; nombres ya en `glosario-de-identificadores.md` | ADR-0020 D5 | S-7 `spike-esquina-canales` (E4, E6); S-7g `spike-remedio-agua` (M5) | Con historia: [acequias-que-riegan](acequias-que-riegan.md) 019 a 022 (AR3) |
| OH6 | Condición del solver con conductos: validar al montar `periodo de activación × salto máximo ≤ lado del trozo` (salto 2) y añadir la sonda P1 con un conducto en el borde de un trozo | `production/epics/hidrologia.md:135-136`; ADR-0020 nota del 2026-12-12 (H2 de la revisión adversaria del agua) | — (revisión `codigo-agua-adversaria-2026-12-12.md`) | Con historia: [acequias-que-riegan](acequias-que-riegan.md) 022 (AR3) |
| OH7 | Compuerta de fondo GR: la apertura limita la lámina a `opening × ditch_depth_m` (ADR-0020: `apertura × profundidad_acequia_m`), `gate_loss` (ADR-0020: `perdida_compuerta`; ya en el glosario) = 2,7 (2,0–4,0), solo si la hoja toca el agua; cerrada pone el caudal a 0; `half_opening_fraction` (ADR-0020: `apertura_media`) 0,5 deja pasar el 82–90 %; en una cara de conducto solo abierta o cerrada (TR-ohid-003) | ADR-0020 D6 y notas «S-7e» y «compuerta en una cara de conducto»; `epics/indice.md:65` («las compuertas no tienen historia todavía») | S-7e `spike-compuerta`; estabilidad S-7f `spike-estabilidad-agua` y S-7g `spike-remedio-agua` (M5) | Con historia: [acequias-que-riegan](acequias-que-riegan.md) 008 a 011 (AR1) y 023 (conducto); la estabilidad (ADR-0001, nota del 2026-12-04), hecha en hidrología |
| OH8 | Datos por tipo de acequia en una carpeta nueva bajo `data/water/` (donde ya viven `core` e `hydrology`), nombre propuesto `data/water/hydraulic_works/` (no se crea aún): `min_ditch_curve_radius_m` (ADR-0020: `radio_curva_min_acequia_m`; ya en el glosario) = 2, rango 2–50 (CA-40), más los de OH5 y OH7. Carpeta, archivos y claves en inglés (CLAUDE.md, «Idioma»; ADR-0026). La carpeta nueva se pregunta al usuario | ADR-0020 D2 y D10; obras hidráulicas «Parámetros» | S-7c `spike-acequias-libres` (C4) | Primera historia de la épica |
| OH9 | Acequia con soleras fijadas en puntos intermedios: **un solo trazo** (decisión del usuario, 2026-12-03, pregunta 8 de ADR-0020); las soleras fijadas son la altura de sus puntos de control y solo el cambio de tipo parte el trazo | ADR-0020 D2 «Un trazo se reparte entero» y «Preguntas abiertas» 8 | S-7c `spike-acequias-libres` (C5) | Decidido; entra en OH2 |
| OH10 | Interpretaciones técnicas no aisladas en S-7: reparto contra el agua del inicio del paso (D7) y zanja con ancho nominal con la compuerta cerrada (D1). Se fijan con el primer test de la gemela | ADR-0020 «Preguntas abiertas», pendiente técnico | S-7 `spike-esquina-canales` (E16) | Primera historia de la épica |
| OH11 | Uniones de dos acequias con agua (celda con 3 o más caras) y acequia que nace de otra: sin medir con agua | ADR-0020 D1 («sin medir con agua»); `spike-acequias-libres.md`, «Pendiente» 2 | S-7c `spike-acequias-libres` (C7) | Historia de uniones de acequias, con medida |
| OH12 | Arranque en seco con R = 8 y w = 1 m: llegada +20 % (12 min frente a 10), aceptada como dato para el MVP; se revalida con el núcleo real. Mitigación posible, sin medir: planificar con la zanja llena durante R pasos tras un `ChannelEdit` | ADR-0020 «Riesgos» (arranque en seco) | S-7b `spike-coste-canales` (K6) y S-7c `spike-acequias-libres` (C9) | Primera historia de acequias con el núcleo real (OH3) |
| OH13 | Pruebas con otras geometrías: conducto con muro de 2 celdas, embalse con salida sumergida y varias tomas; compuerta con aperturas ≤ 0,1, acequia de 1 m, zanjas de 0,1–1 m, compuertas en serie y cara de largo ≠ 2 m. El Courant de la reapertura y la oscilación del depósito ya están corregidos (ADR-0020, nota del 2026-12-04) | ADR-0020 D5 y D6 | S-7 `spike-esquina-canales` (E13) y S-7e `spike-compuerta` (G11) | Historia de compuertas o del conducto (OH5, OH7) |
| AA | Aspecto del canal sobre terreno de casillas que no baja, sin dientes de sierra: historia 017 (y 013 si el veredicto pide la cadena de celdas) | Usuario, 2026-12-23 | [aspecto-acequia](../../prototypes/aspecto-acequia/README.md) | Antes de la 017 |

## Disparador que la reactiva
Reactivada el 2026-12-29 por decisión del usuario (MVP): tras ver `docs/30-investigacion/zanjas-estrechas-2026-12-29.md`, elige las acequias completas. Antes de la primera historia: la historia de cableado mínimo (registro en la raíz, SimCli y soak corto; práctica 4 de épica).

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` Capa de la épica: Núcleo.
- `[PREGUNTA: aplicada la recomendada]` Disparador: tras el hito D129 y la gemela de hidrología.
- `[PREGUNTA]` Carpeta nueva bajo `data/water/`, propuesta `data/water/hydraulic_works/` (OH8): se pregunta al usuario al escribir la historia (CLAUDE.md, «Roles»).

## Pendiente sin historia
- Molino que lee el caudal de una celda (CA-15g de hidrología, TD-434): historia cuando entre el molino.
- Bajar el caudal del río del valle: lleva unos 41 cm y lo previsto eran 2 a 10 cm, así que hoy una acequia de 0,3 m también toma agua (decisión del usuario, 2026-12-31: más adelante). Historia al tocar el agua del valle.

## Previsto a petición del usuario (2026-12-29): realismo del agua en las acequias
| Pendiente | Qué falta | Dónde se recoge |
|---|---|---|
| Infiltración desde la acequia | Hoy no infiltra nada en el juego (hidrología 033a bloqueada). Además, `Infiltration.TakeSheet` toma a la capacidad de la celda entera: en una celda con acequia debe usar la superficie mojada de la zanja (fondo y paredes) mientras el agua quepa en ella, y la celda entera al rebosar | 033, antes de montar la infiltración en la partida (hidrología 033a) |
| Unión de canal excavado (zanja de 2 m) con acequia | No hay prueba con agua de que el paso de uno a otro sea razonable (caudal, nivel, masa), ni de uniones de 3 o más acequias (ADR-0020 lo dice «sin medir con agua») | 031 y 032, antes de la 016 (herramienta) |
| Acequias de tamaño libre, con toma ajustable | Ancho y hondo de 0,2 a 1 m con botones; solo entra agua si la del origen supera el fondo de la acequia en la boca | 034 a 041; el dibujo, 042, 043 y 045 |
| Desagüe de los extremos | Hoy el agua no sale por el extremo hasta llenar la zanja y subir al terreno, aunque al lado haya un barranco | 046; su dibujo, 017h |
| Desborde | El agua que no cabe sale al terreno (gemela, obras 009); falta en la GPU y en el dibujo | 012, 012b y 017h |
