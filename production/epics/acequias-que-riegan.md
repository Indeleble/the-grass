# Épica: Acequias que riegan
> **Capa**: Núcleo · **Estado**: Abierta (detrás de la 016 de obras hidráulicas) · **MVP**: sí (decisión del usuario, 2026-12-31), salvo AR9 y AR10 · **Historias**: 43
> **Especificaciones**: `agua/obras-hidraulicas` (reglas 1, 3, 4, 6 y 13; F1; caso 25), `interfaz/herramientas-de-trazado/extension.md` (reglas 32 y 33), `agua/hidrologia` (regla 15 y F2), `agua/riego` (regla 2), `mundo/terraformacion` (regla 11), `agricultura/cultivos` (regla 5); todas aprobadas · **Pruebas**: CA-62 a CA-68 de obras y CE-27 y CE-32 de la extensión
> Creada el 2026-12-31 (sesión r1232-aplicar-acequias). Informe: `production/informes/cambios-de-diseno/impacto-2026-12-31-acequias-que-riegan.md`.

## Visión general
Las acequias sirven para transportar e infiltrar agua. Aquí van la compuerta, el paso por los muros, la pared, la acequia de piedra y el dato de filtración de los muros. Va aparte de [obras-hidraulicas](obras-hidraulicas.md), que ya superó su límite de crecimiento.

Las fichas de AR1 a AR8 están escritas (r1243, 2026-12-31), con los archivos contados en el código. AR9 y AR10 quedan fuera del MVP.

## Decisiones del usuario
- 2026-12-31: **una compuerta se puede quitar sola** y el borde queda cerrado, sin tocar la acequia. En obras, regla 6 y CA-73; fichas 043 (la orden) y 017 (el botón).
- 2026-12-31: **al quitar una compuerta de borde de una punta o una esquina** vuelve a valer el desagüe de los extremos (regla 3), como si nunca hubiera estado. En obras, regla 6 y CA-73; ficha 043.
- 2026-12-31: **«a nivel» con pared**: el fondo va a la altura de la punta más baja y la pared salva la hondonada de en medio, hasta su máximo. En obras, regla 3, F1, CA-72 y CE-105; fichas 028 y 041.

Informe: `production/informes/cambios-de-diseno/impacto-2026-12-31-quitar-compuerta-y-nivel-con-pared.md`.

## Pendiente
«C1» a «C9» son las contradicciones del informe de impacto. C1 a C6 y C8 están resueltas en los documentos (decisión del usuario, 2026-12-31). Quedan abiertas C7 y C9: su fila no pasa a `Lista` hasta que el usuario las resuelva.
| Id | Pendiente | Decisión o fuente | Antes hace falta | Historias |
|---|---|---|---|---|
| AR1 | Compuerta a través de la acequia (recoge OH7 de obras-hidraulicas) | obras, regla 6 y F2; ADR-0020 D6 y nota S-7e | 016 de obras | 002, 004 a 017, 023, 037, 040, 043 |
| AR2 | Compuerta de borde: estado, agua en CPU y en GPU, herramienta | obras, regla 6; extensión, regla 33, tabla de causas y CE-32; ADR-0020, nota del 2026-12-31 | AR1 | 002 a 007, 012 a 017, 037, 040, 043 |
| AR3 | La acequia atraviesa un muro, abierta o cubierta (recoge OH5 y OH6) | obras, regla 13; extensión, tabla de causas y CE-27; ADR-0020 D5 y notas del 2026-12-12 y del 2026-12-31 | — | 018 a 024, 038 |
| AR4 | Muro levantado sobre una acequia. Hoy la validación no lo mira | obras, regla 3, casos 5 y 25 y CA-66; terraformación, regla 11 y CA-97; ADR-0008, nota del 2026-12-31 | AR3 | 025 a 027 |
| AR5 | Prueba con agua de la acequia con pared, también corriendo sobre un muro (`/spike`) | ADR-0020, notas del 2026-12-31 | — | 001 |
| AR6 | Pared: datos y F1; construir y guardar; agua en GPU; herramienta; dibujo (unas 5 historias) | obras, reglas 3, 4 y 13 y F1; extensión, reglas 28 y 32 | AR5; **C7 abierta** (qué celda de la cara lleva la pared y si una pasarela la cruza) | 028 a 032, 041 |
| AR7 | Tipo de piedra: datos, material y aspecto | obras, reglas 1 y 4, `bed_infiltration_factor`, `bed_stone_m3_per_m2` (valor por fijar), CA-67 y CA-68; ADR-0013 y ADR-0020, notas del 2026-12-31 (id del tipo por fijar) | 033 de obras | 033 a 035, 039, 042 |
| AR8 | Dato de filtración de los muros, `seepage_mm_per_day`, a 0 | hidrología, regla 15; terraformación, Parámetros | — | 036 |
| AR9 | Después del MVP: formas y materiales realistas de la pared | obras, regla 3 | AR6 y diseño | — |
| AR10 | Después del MVP: surcos preparados a la vista (RF8 del informe de cambios). Pasa a la épica de cultivos cuando exista | cultivos, regla 5; riego, regla 2 | Diseño: cómo lleva el agua un surco de menos de 0,2 m; **C9 abierta** (la tercera tarea de cultivos no cuenta en su prioridad, su capacidad ni F7) | — |

## Historias
| Id | Historia | Tipo | Est. | Archivos | Depende de | Estado |
|---|---|---|---|---|---|---|
| 001 | [Prueba con agua de la acequia con pared](../stories/acequias-que-riegan/historia-001-prueba-con-agua-de-la-pared.md) | Prototipo | M | 0 | — | Bloqueada (el usuario aprueba los criterios del spike) |
| 002 | [Registro de compuertas](../stories/acequias-que-riegan/historia-002-registro-de-compuertas.md) | Lógica | M | 4 | — | Lista |
| 003 | [La compuerta de borde deja salir el agua](../stories/acequias-que-riegan/historia-003-compuerta-de-borde-en-el-agua.md) | Lógica | M | 3 | — | Lista |
| 004 | [Dónde se puede poner una compuerta](../stories/acequias-que-riegan/historia-004-donde-se-puede-poner-una-compuerta.md) | Lógica | S | 5 | 002 | Bloqueada (002) |
| 005 | [Poner compuertas con la orden de construir](../stories/acequias-que-riegan/historia-005-poner-compuertas-con-la-orden-de-construir.md) | Lógica | M | 3 | 002 y 004 | Bloqueada (002 y 004) |
| 006 | [Orden para cambiar la apertura de una compuerta](../stories/acequias-que-riegan/historia-006-cambiar-la-apertura.md) | Lógica | S | 3 | 002 | Bloqueada (002) |
| 007 | [Las compuertas, en la partida](../stories/acequias-que-riegan/historia-007-cableado-de-las-compuertas.md) | Integración | S | 4 | 003, 005 y 006 | Bloqueada (003, 005 y 006) |
| 008 | [Datos de la compuerta: media y pérdida](../stories/acequias-que-riegan/historia-008-datos-de-la-compuerta.md) | Datos | S | 4 | — | Lista |
| 009 | [La altura de la hoja llega al agua](../stories/acequias-que-riegan/historia-009-la-hoja-llega-al-agua.md) | Lógica | M | 5 | 003, 007 y 008 | Bloqueada (003, 007 y 008) |
| 010 | [Compuerta a media: el agua pasa por debajo (gemela)](../stories/acequias-que-riegan/historia-010-compuerta-a-media-en-la-gemela.md) | Lógica | M | 3 | 009 | Bloqueada (009) |
| 011 | [Compuerta a media en la tarjeta gráfica](../stories/acequias-que-riegan/historia-011-compuerta-a-media-en-la-gpu.md) | Integración | L | 5 | 006 y 010 | Bloqueada (006 y 010) |
| 012 | [Publicar las compuertas a la vista](../stories/acequias-que-riegan/historia-012-publicar-las-compuertas.md) | Lógica | S | 4 | 007 | Bloqueada (007) |
| 013 | [Las compuertas del plano se comprueban antes de confirmar](../stories/acequias-que-riegan/historia-013-las-compuertas-en-la-vista-previa.md) | Lógica | S | 3 | 004, 005 y 012 | Bloqueada (004, 005 y 012) |
| 014 | [La subherramienta Compuerta](../stories/acequias-que-riegan/historia-014-subherramienta-compuerta.md) | UI | S | 5 | — | Lista |
| 015 | [Poner una compuerta con un clic](../stories/acequias-que-riegan/historia-015-poner-una-compuerta-en-el-plano.md) | UI | M | 5 | 013 y 014 | Bloqueada (013 y 014) |
| 016 | [La compuerta se ve en el valle](../stories/acequias-que-riegan/historia-016-la-compuerta-se-ve-en-el-valle.md) | Visual | M | 3 | 003, 012 y 040 | Bloqueada (003, 012 y 040) |
| 017 | [La ficha de la compuerta: cerrada, media y abierta](../stories/acequias-que-riegan/historia-017-la-ficha-de-la-compuerta.md) | UI | M | 5 | 006, 011, 016, 043 y la 053-2 de obras | Bloqueada (006, 011, 016, 043 y la 053-2 de obras) |
| 018 | [La acequia abre el muro de un bancal](../stories/acequias-que-riegan/historia-018-la-acequia-abre-el-bancal.md) | Lógica | M | 3 | — | Lista |
| 019 | [Datos del conducto: altura y pérdida](../stories/acequias-que-riegan/historia-019-datos-del-conducto.md) | Datos | S | 4 | — | Lista |
| 020 | [Construir una acequia bajo un muro](../stories/acequias-que-riegan/historia-020-construir-un-conducto-bajo-un-muro.md) | Lógica | M | 5 | 004, 018 y 019 | Bloqueada (004, 018 y 019) |
| 021 | [El agua pasa por el conducto (gemela)](../stories/acequias-que-riegan/historia-021-conducto-en-la-gemela.md) | Lógica | L | 5 | 020 | Bloqueada (020) |
| 022 | [El conducto en la tarjeta gráfica](../stories/acequias-que-riegan/historia-022-conducto-en-la-gpu.md) | Integración | L | 5 | 011 y 021 | Bloqueada (011 y 021) |
| 023 | [Compuerta en un conducto: abierta o cerrada](../stories/acequias-que-riegan/historia-023-compuerta-en-un-conducto.md) | Lógica | S | 5 | 006, 011 y 022 | Bloqueada (006, 011 y 022) |
| 024 | [El plano dice cómo cruza el muro](../stories/acequias-que-riegan/historia-024-el-plano-dice-como-cruza-el-muro.md) | UI | S | 4 | 022 | Bloqueada (022) |
| 025 | [Levantar un muro sobre una acequia: cuándo se puede](../stories/acequias-que-riegan/historia-025-validar-un-muro-sobre-una-acequia.md) | Lógica | S | 5 | — | Lista |
| 026 | [La acequia sigue pasando al levantar o demoler el muro](../stories/acequias-que-riegan/historia-026-la-acequia-sigue-pasando-bajo-el-muro.md) | Lógica | M | 4 | 022 y 025 | Bloqueada (022 y 025) |
| 027 | [Tests de cruce: compuertas, muros y acequias](../stories/acequias-que-riegan/historia-027-cruces-de-compuertas-muros-y-acequias.md) | Integración | M | 0 | 023, 026 y 043 | Bloqueada (023, 026 y 043) |
| 028 | [Pared: datos y perfil del fondo](../stories/acequias-que-riegan/historia-028-datos-y-solera-de-la-pared.md) | Lógica | M | 5 | 001; C7 (qué celdas ocupa la pared) | Bloqueada (001 y la decisión C7) |
| 029 | [Construir y guardar una acequia con pared](../stories/acequias-que-riegan/historia-029-construir-una-acequia-con-pared.md) | Lógica | L | 5 | 028; C7 | Bloqueada (028 y la decisión C7) |
| 030 | [El agua corre por la acequia con pared](../stories/acequias-que-riegan/historia-030-el-agua-sobre-la-pared.md) | Integración | M | 1 | 001 y 029 | Bloqueada (001 y 029) |
| 031 | [La opción «pared» en la herramienta](../stories/acequias-que-riegan/historia-031-la-opcion-de-pared-en-la-herramienta.md) | UI | M | 5 | 029; cantidades por m² decididas | Bloqueada (029 y las cantidades de piedra y tierra) |
| 032 | [La pared se ve en el valle](../stories/acequias-que-riegan/historia-032-dibujo-de-la-pared.md) | Visual | M | 3 | 030, 031 y la 045 de obras | Bloqueada (030, 031 y la 045 de obras) |
| 033 | [La acequia de piedra: datos](../stories/acequias-que-riegan/historia-033-datos-de-la-acequia-de-piedra.md) | Datos | S | 4 | la decisión del usuario | Bloqueada (decisión: piedra por m²) |
| 034 | [La acequia de piedra pierde menos agua](../stories/acequias-que-riegan/historia-034-la-acequia-de-piedra-pierde-menos.md) | Lógica | S | 5 | 033 y la 033 de obras | Bloqueada (033 y la 033 de obras) |
| 035 | [Elegir la acequia de piedra y lo que gasta](../stories/acequias-que-riegan/historia-035-elegir-y-ver-la-acequia-de-piedra.md) | UI | M | 5 | 033 | Bloqueada (033) |
| 036 | [Dato de filtración de los muros, a 0](../stories/acequias-que-riegan/historia-036-dato-de-filtracion-de-los-muros.md) | Datos | S | 4 | — | Lista |
| 037 | [Las compuertas se van con su acequia](../stories/acequias-que-riegan/historia-037-las-compuertas-se-van-con-su-acequia.md) | Lógica | S | 2 | 007 y la 053 de obras | Bloqueada (007 y la 053 de obras) |
| 038 | [El hueco del bancal y las bocas del conducto se ven](../stories/acequias-que-riegan/historia-038-el-cruce-del-muro-se-ve.md) | Visual | M | 3 | 024 y la 017f de obras | Bloqueada (024 y la 017f de obras) |
| 039 | [La acequia de piedra se ve de piedra](../stories/acequias-que-riegan/historia-039-aspecto-de-la-acequia-de-piedra.md) | Visual | M | 3 | 035 y la 045 de obras | Bloqueada (035 y la 045 de obras) |
| 040 | [Poner compuertas en el valle con el ratón](../stories/acequias-que-riegan/historia-040-la-compuerta-con-el-raton.md) | Visual | S | 3 | 015 y la 016b de obras | Bloqueada (015 y la 016b de obras) |
| 041 | [El botón de pared en el panel](../stories/acequias-que-riegan/historia-041-boton-de-pared-en-el-panel.md) | UI | M | 5 | 031 y las 015h y 016d de obras | Bloqueada (031 y las 015h y 016d de obras) |
| 042 | [El tipo de acequia en el panel](../stories/acequias-que-riegan/historia-042-elegir-el-tipo-en-el-panel.md) | UI | S | 4 | 035 y la 016d de obras | Bloqueada (035 y la 016d de obras) |
| 043 | [Quitar una compuerta sin tocar la acequia](../stories/acequias-que-riegan/historia-043-quitar-una-compuerta.md) | Lógica | S | 5 | 007 | Bloqueada (007) |

### Orden de trabajo
1. **Primero:** 001 (prueba de la pared) y 002 y 003 (la compuerta de borde). La 001 no toca `src/` y puede ir a la vez que cualquiera. La 002 y la 003 esperan a que se integre `r1238-031-032`, que reclama sus carpetas.
2. **Regar a manta:** 004 → 005 y 006 → 007 (cableado y soak corto) → 012 → 013 → 015 → 040 → 016.
3. **Compuerta a media:** 008 → 009 → 010 → 011 → 017 (con la 043 hecha).
4. **Muros:** 018, 019 y 025 → 020 → 021 → 022 → 023, 024 y 026 → 027 (con la 043 hecha) y 038.
5. **Pared:** 028 a 032 y 041, con la 001 hecha y C7 decidida.
6. **Piedra:** 033 → 034 y 035 → 039 y 042. **Sueltas:** 036 y 037.

Solo lo que se usa o se ve en el valle (016, 017, 032 y 038 a 042) espera a las partes de la 016 y a otras visuales de obras hidráulicas; el resto no.
Las `Lista` 008, 019 y 036 cambian el hash del contenido: conviene hacerlas en la misma tanda.

## Prácticas que le tocan
- **Cableado pronto:** en su primer tercio, registro en la raíz, SimCli y soak corto con semilla fija.
- **Tests de cruce:** compuerta con muro, pared con esquina y muro con acequia.

## Definición de hecho de la épica
- Cada fila, con historia cerrada o movida a la épica de su sistema.
