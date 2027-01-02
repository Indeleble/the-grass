# Épica: Calidad de código
> **Capa**: transversal · **Estado**: Abierta · **MVP**: no cambia el juego; va antes de otra herramienta de trazado · **Historias**: 81
> **Especificaciones**: ninguna (no cambia lo que hace el juego) · **Reglas**: `.claude/rules/codigo.md` · **ADR**: los que cita cada ficha, todos aprobados
> Creada el 2027-01-01 con permiso del usuario. Decisiones: `production/informes/revisiones/medidas-calidad-2027-01-01.md`. Detalle: `auditoria-calidad-2027-01-01-arquitectura.md`, `-codigo.md` y `-tdd-flujo.md`, en la misma carpeta.

## Visión general
La auditoría vio que lo que un script o un test vigila se cumple, y lo que solo está escrito, no. Esta épica hace dos cosas: pone tests que impiden que el código empeore, y divide lo que ya es demasiado grande, está copiado o se usa en círculo.

Ninguna historia cambia lo que hace el juego. En las que mueven o dividen código, los tests pasan antes y después y el hash es el mismo.

## Decisiones del usuario
- 2027-01-01, **capa de los caminos (opción B)**: los caminos van por encima de la terraformación, en Funcionalidad (`docs/20-arquitectura/capas.md`).
- 2027-01-01, **medida 2**: nada nuevo pasa de los límites y lo existente no crece; además, se divide ya lo más grande: las herramientas de dibujo copiadas, `ValleyView.Start` y `WorkOrders`.
- 2027-01-01, **medida 3**: un test impide círculos nuevos entre carpetas, o que crezcan; además, historias para deshacer los de hoy.
- 2027-01-01, **medida 4**: cobertura como informe junto a la batería completa. No bloquea.
- 2027-01-01, **medida 5**: **`src/Game` lo más fino posible: las decisiones van a `Presentation`, con tests, y los revisores lo comprueban. Sin proyecto de tests de `Game`.** Todo revisor de una rama que toque `src/Game` lo mira y lo dice en su informe.
- 2027-01-01, **dependencias aprobadas**, solo en tests: `Microsoft.CodeAnalysis.CSharp` (Roslyn) y `coverlet.collector` (Coverlet).

Límites (`codigo.md`): método de 30 líneas, clase de 300 sumando sus partes, 4 parámetros y complejidad 10. La complejidad ya la para el build.

## Pendiente
| Id | Pendiente | Origen | Antes hace falta | Historias |
|---|---|---|---|---|
| P1 | Deshacer el círculo entre `Preview`, `Roads` y `Terraforming` en el código | Q-A1 (A1g) | La nota al ADR-0016 (036) | 060 a 075 |
| P2 | Los avisos de fallo al arrancar salen en inglés (`SessionHost.cs:156,192`, `GameTexts.cs:67`) | Q-A7 | Decidido (2027-01-01): frase traducida y detalle técnico en inglés | montaje 049a |
| P3 | Manifiesto de control y `capas.md` desfasados; `capas.md` debe decir también que los caminos van por encima de la terraformación (A1f). **Cerrado el 2027-01-01:** propuesta aplicada entera (`propuesta-manifiesto-2027-01-01.md`), manifiesto en la versión 2027-01-01 | Q-A11 | — (el usuario la aprobó el 2027-01-01, opción B) | documentos, hecho; el código que obliga a mover, 058 |
| P4 | Ampliar las reglas de comandos a campos y propiedades (M6) | arquitectura, M6 | Decidir si un auxiliar de un manejador puede recibir el permiso de escritura | — |
| P5 | Desbloquear herramientas 083 (`r863` está integrada desde el 2026-12-26): **hecho**, está `Lista`. Falta probar su test omitido (`CurveNodeCrossTests.Network.cs:188`), que es su primer criterio | Q-T4 | — | herramientas 083 |
| P6 | **Cerrado (2027-01-01, `2deb3757f`).** Scripts que solo avisan: `comprobar-archivos-y-orden.ps1` (más de 6 archivos sin permiso escrito, y test antes que código, por historia), `comprobar-manifiesto.ps1` (M9) y `comprobar-recorridos.ps1` (M8). Los llama `comprobar-antes-de-revisar.ps1`. Sus 15 avisos de recorridos están revisados y son seguros (`recorridos-de-diccionarios-2027-01-01.md`). De M8 no está hecho el aviso de constantes nuevas sin comentario | Q-T3; M8 y M9 | — | hecho en `tools/` |
| P7 | 34 archivos sin ningún tipo con su nombre, y la lista de puertos sin implementar | Q-H7 y Q-H8 | — | se arregla en la historia que toque cada archivo; no lleva ficha propia |
| P8 | **Resuelta (2027-01-02, el usuario: sí, anotar).** Nota a ADR-0016 D5 y ADR-0020 (y al manifiesto): dicen «formas a celdas o caras solo con `GridResolve`», y para sacar los canales de `Geometry` la resolución pasa a `World/Terrain.ChannelResolve`. Recomendada: anotar que ese es el único camino de trazo a caras de acequia. La otra opción: dejar el cruce en la línea base | Partición de la 024 (2027-01-02) | Aprobada | 024c a 024e |

## Historias
| Id | Historia | Tipo | Est. | Archivos | Depende de | Estado |
|---|---|---|---|---|---|---|
| 001 | [Un test vigila el tamaño de métodos, clases y firmas](../stories/calidad-de-codigo/historia-001-test-de-tamanos.md) | Lógica | M | 0 | — | Hecha |
| 002 | [Un test prohíbe ciclos nuevos entre carpetas](../stories/calidad-de-codigo/historia-002-test-de-ciclos-entre-carpetas.md) | Lógica | M | 0 | 001 | Hecha |
| 003 | [Informe de cobertura junto a la batería completa](../stories/calidad-de-codigo/historia-003-informe-de-cobertura.md) | Integración | S | 0 | 001 (mismo archivo) | Lista |
| 004 | [Los tests de arquitectura vigilan los ensamblados que faltan](../stories/calidad-de-codigo/historia-004-guardas-de-arquitectura-que-faltan.md) | Lógica | M | 2 | — | Hecha |
| 005 | [El build para de verdad las faltas de estilo](../stories/calidad-de-codigo/historia-005-el-build-vigila-el-estilo.md) | Datos | S | 2 | — | Lista |
| 006 | [Game no puede llegar al estado de trabajo de la simulación](../stories/calidad-de-codigo/historia-006-game-no-llega-al-estado-de-trabajo.md) | Lógica | S | 4 | herramientas 162-2 (mismo archivo) | Lista |
| 007 | [La región del plano se declara y se espera en un solo sitio](../stories/calidad-de-codigo/historia-007-la-region-del-plano-una-sola-vez.md) | Lógica | S | 4 | — | Hecha |
| 008 | [Preguntar por el plano y caducar la respuesta, en un solo sitio](../stories/calidad-de-codigo/historia-008-la-pregunta-del-plano-una-sola-vez.md) | Lógica | M | 4 | 007 | Hecha |
| 009 | [Terreno y acequias confirman con el mismo código](../stories/calidad-de-codigo/historia-009-confirmar-terreno-y-acequias-igual.md) | Lógica | M | 3 | 008 | Lista |
| 010 | [Caminos confirma con el mismo código que las demás](../stories/calidad-de-codigo/historia-010-caminos-confirma-con-el-mismo-codigo.md) | Lógica | M | 4 | 009 | Bloqueada (009) |
| 011 | [El ratón y Enter de las herramientas, en un solo sitio](../stories/calidad-de-codigo/historia-011-el-raton-de-las-herramientas-una-sola-vez.md) | UI | M | 4 | herramientas 162 y 162-2 | Bloqueada (162 y 162-2 de herramientas) |
| 012 | [Un solo árbitro decide quién escribe el panel](../stories/calidad-de-codigo/historia-012-un-solo-arbitro-del-panel.md) | Lógica | M | 5 | 011 | Bloqueada (011) |
| 013 | [Una tabla describe cada herramienta](../stories/calidad-de-codigo/historia-013-una-tabla-describe-las-herramientas.md) | Lógica | M | 3 | herramientas 162 | Bloqueada (162 de herramientas) |
| 014 | [La entrada común de trazos se llama StrokeInput](../stories/calidad-de-codigo/historia-014-la-entrada-comun-se-llama-strokeinput.md) | Lógica | S | 5 | 011 | Bloqueada (011) |
| 015 | [Los muros y las pasarelas salen de ValleyView](../stories/calidad-de-codigo/historia-015-muros-y-pasarelas-fuera-de-valleyview.md) | UI | M | 2 | — | Hecha |
| 016 | [El agua sale de ValleyView](../stories/calidad-de-codigo/historia-016-el-agua-fuera-de-valleyview.md) | UI | S | 2 | 015 | Hecha |
| 017 | [El terreno sale de ValleyView](../stories/calidad-de-codigo/historia-017-el-terreno-fuera-de-valleyview.md) | UI | M | 2 | 016 | Lista |
| 018 | [La sonda y los escenarios de prueba salen de ValleyView](../stories/calidad-de-codigo/historia-018-lo-de-desarrollo-fuera-de-valleyview.md) | UI | S | 2 | 017 | Bloqueada (017) |
| 019 | [El orden de servicio sale de WorkOrders](../stories/calidad-de-codigo/historia-019-el-orden-de-servicio-fuera-de-workorders.md) | Lógica | M | 5 | — | Lista |
| 020 | [Lo que se publica de las obras sale de WorkOrders](../stories/calidad-de-codigo/historia-020-lo-que-se-publica-fuera-de-workorders.md) | Lógica | M | 5 | 019 | Bloqueada (019) |
| 021 | [Las preguntas sobre obras de camino salen de WorkOrders](../stories/calidad-de-codigo/historia-021-las-obras-de-camino-fuera-de-workorders.md) | Lógica | M | 5 | 020 | Bloqueada (020) |
| 022 | [El formato de guardado sale de WorkOrders](../stories/calidad-de-codigo/historia-022-el-guardado-fuera-de-workorders.md) | Lógica | M | 2 | 021 | Bloqueada (021) |
| 023 | [El terreno no usa el agua, ni el ciclo de vida las necesidades](../stories/calidad-de-codigo/historia-023-terreno-sin-agua-y-vida-sin-necesidades.md) | Lógica | S | 5 | 002 | Lista |
| 024 | [La geometría no conoce los canales ni los índices](../stories/calidad-de-codigo/historia-024-geometria-sin-canales-ni-indices.md) (partida en 024a a 024e) | — | — | — | — | Partida |
| 024a | [El índice por trozo de la red va con los caminos](../stories/calidad-de-codigo/historia-024a-el-indice-de-la-red-va-con-los-caminos.md) | Lógica | S | 1 | 002 | Implementada |
| 024b | [La cadena de caras y quien la recorre van con el terreno](../stories/calidad-de-codigo/historia-024b-los-tipos-de-canal-van-con-el-terreno.md) | Lógica | S | 5 | 002 | Implementada |
| 024c | [La celda de arranque de un trazo sale de GridResolve](../stories/calidad-de-codigo/historia-024c-la-celda-de-arranque-sale-de-gridresolve.md) | Lógica | S | 5 | 024b y P8 | Implementada |
| 024d | [La resolución de un trazo a caras va con el terreno](../stories/calidad-de-codigo/historia-024d-la-resolucion-de-canales-va-con-el-terreno.md) | Lógica | S | 4 | 024c | Implementada |
| 024e | [GridResolve deja de resolver canales](../stories/calidad-de-codigo/historia-024e-gridresolve-deja-de-resolver-canales.md) | Lógica | S | 5 | 024d | Implementada |
| 025 | [La banda de un trazo va con el terreno](../stories/calidad-de-codigo/historia-025-la-banda-de-un-trazo-va-con-el-terreno.md) | Lógica | S | 3 | 024a y 024e | Implementada |
| 026 | [Los comandos no usan la publicación, ni el guardado las entidades](../stories/calidad-de-codigo/historia-026-comandos-sin-publicacion-y-guardado-sin-entidades.md) | Lógica | S | 4 | 002 | Lista |
| 027 | [Quien coordina el guardado va con la sesión](../stories/calidad-de-codigo/historia-027-quien-coordina-el-guardado-va-con-la-sesion.md) | Lógica | S | 5 | 002 | Lista |
| 028 | [Quien carga el mundo va con la sesión](../stories/calidad-de-codigo/historia-028-quien-carga-el-mundo-va-con-la-sesion.md) | Lógica | S | 5 | 027 | Bloqueada (027) |
| 029 | [El estado de la partida que se publica es de la publicación](../stories/calidad-de-codigo/historia-029-el-estado-publicado-de-la-partida.md) | Lógica | S | 5 | 027 | Bloqueada (027) |
| 030 | [La creación de la partida, en la carpeta que dice su nombre](../stories/calidad-de-codigo/historia-030-la-creacion-de-partida-en-su-carpeta.md) | Lógica | S | 5 | 029 | Bloqueada (029) |
| 031 | [Los pilares publicados tienen su propio tipo](../stories/calidad-de-codigo/historia-031-los-pilares-publicados-tienen-su-tipo.md) | Lógica | S | 5 | 002 | Lista |
| 032 | [El colono publicado lleva su número, no un tipo de colonos](../stories/calidad-de-codigo/historia-032-el-colono-publicado-con-su-numero.md) | Lógica | S | 3 | 002 | Lista |
| 033 | [La acequia publicada lleva números de celda](../stories/calidad-de-codigo/historia-033-la-acequia-publicada-con-numeros.md) | Lógica | S | 5 | 002 | Lista |
| 034 | [Las obras publicadas van con su sistema](../stories/calidad-de-codigo/historia-034-las-obras-publicadas-con-su-sistema.md) | Lógica | M | 5 | 002 y 020 | Bloqueada (020) |
| 035 | [Lo excavado que se publica va con su sistema](../stories/calidad-de-codigo/historia-035-lo-excavado-publicado-con-su-sistema.md) | Lógica | S | 5 | 034 | Bloqueada (034) |
| 036 | [Decidir dónde viven los lectores de la vista previa](../stories/calidad-de-codigo/historia-036-disenar-los-lectores-de-la-vista-previa.md) | Datos | S | 0 | 002 | Hecha |
| 037 | [Partir WaterProcesses y separar su formato de guardado](../stories/calidad-de-codigo/historia-037-partir-waterprocesses.md) | Lógica | M | 4 | — | Lista |
| 038 | [Partir PlanPieceMesh](../stories/calidad-de-codigo/historia-038-partir-planpiecemesh.md) | Lógica | S | 5 | — | Lista |
| 039 | [Partir Walls](../stories/calidad-de-codigo/historia-039-partir-walls.md) | Lógica | S | 3 | — | Implementada |
| 040 | [Partir GpuChannelRecords](../stories/calidad-de-codigo/historia-040-partir-gpuchannelrecords.md) | Lógica | S | 3 | — | Lista |
| 041 | [Un solo máximo común divisor en la simulación](../stories/calidad-de-codigo/historia-041-un-solo-maximo-comun-divisor.md) | Lógica | S | 5 | — | Lista |
| 042 | [Una sola tangente en grados al generar el mapa](../stories/calidad-de-codigo/historia-042-una-sola-tangente-en-grados.md) | Lógica | S | 5 | — | Lista |
| 043 | [Un solo polinomio de suavizado al generar el mapa](../stories/calidad-de-codigo/historia-043-un-solo-suavizado-del-relieve.md) | Lógica | S | 5 | 042 | Bloqueada (042) |
| 044 | [Leer cantidades de los datos, en un solo sitio](../stories/calidad-de-codigo/historia-044-leer-cantidades-de-los-datos-una-sola-vez.md) | Lógica | S | 4 | — | Lista |
| 045 | [La activación del agua se comprueba en un solo sitio](../stories/calidad-de-codigo/historia-045-la-activacion-del-agua-se-comprueba-una-vez.md) | Lógica | S | 4 | 041 | Bloqueada (041) |
| 046 | [Si hay un acopio mojado en una celda lo dicen los acopios](../stories/calidad-de-codigo/historia-046-el-acopio-mojado-lo-dice-el-acopio.md) | Lógica | S | 3 | — | Lista |
| 047 | [Barro y desgaste guardan sus celdas igual](../stories/calidad-de-codigo/historia-047-barro-y-desgaste-con-el-mismo-almacen.md) | Lógica | S | 3 | — | Implementada |
| 048 | [Quitar las copias del plano de caminos](../stories/calidad-de-codigo/historia-048-copias-en-el-plano-de-caminos.md) | Lógica | M | 5 | herramientas 090 | Bloqueada (090 de herramientas) |
| 049 | [La vista no usa las herramientas ni la cámara](../stories/calidad-de-codigo/historia-049-vista-sin-herramientas-ni-camara.md) | Lógica | S | 5 | 002 | Lista |
| 050 | [En Game, el terreno no usa el valle](../stories/calidad-de-codigo/historia-050-el-terreno-de-game-no-usa-el-valle.md) | Lógica | S | 4 | 002 y 057 | Bloqueada (057) |
| 051 | [El color del cielo y la luz ambiente salen de los datos](../stories/calidad-de-codigo/historia-051-el-cielo-sale-de-los-datos.md) | Datos | S | 5 | 017 y 054 | Bloqueada (017 y 054) |
| 052 | [El disco de un camino toma su tamaño de los datos](../stories/calidad-de-codigo/historia-052-el-disco-de-un-camino-sale-de-los-datos.md) | Datos | S | 5 | 054 | Bloqueada (054) |
| 053 | [Reservar tierra sin buscar por textos ni métodos largos](../stories/calidad-de-codigo/historia-053-reservar-tierra-sin-textos-ni-metodos-largos.md) | Lógica | M | 4 | 022 | Bloqueada (022) |
| 054 | [Los datos de la vista, por temas y por nombre](../stories/calidad-de-codigo/historia-054-los-datos-de-la-vista-por-temas.md) | Lógica | M | 3 | — | Lista |
| 055 | [Los bancos de prueba salen de src](../stories/calidad-de-codigo/historia-055-los-bancos-de-prueba-fuera-de-src.md) | Lógica | M | 4 y 2 escenas | — | Lista |
| 056 | [Los tests de tiempo van aparte y los omitidos se vigilan](../stories/calidad-de-codigo/historia-056-tests-de-tiempo-aparte-y-omitidos-vigilados.md) | Lógica | M | 0 | — | Lista |
| 057 | [El lado del trozo de mapa, en un solo sitio](../stories/calidad-de-codigo/historia-057-el-lado-del-trozo-en-un-solo-sitio.md) | Lógica | S | 5 | 040 y geometría compartida 024 | Bloqueada (024 de geometría compartida y 040) |
| 058 | [La vegetación no conoce los caminos](../stories/calidad-de-codigo/historia-058-la-vegetacion-no-conoce-los-caminos.md) | Lógica | S | 3 | 002 | Lista |
| 059 | [Al recargar la escena del valle, el valle vuelve a dibujarse](../stories/calidad-de-codigo/historia-059-recargar-la-escena-del-valle-no-lo-recupera.md) | Lógica | S | 2 | — | Implementada |
| 060 | [La vegetación define qué es una celda edificada](../stories/calidad-de-codigo/historia-060-la-vegetacion-define-que-es-una-celda-edificada.md) | Lógica | S | — | 020, 058 | Bloqueada (020, 058) |
| 061 | [Los caminos definen lo que leen del agua y de los obstáculos](../stories/calidad-de-codigo/historia-061-los-caminos-definen-lo-que-leen-del-sitio.md) | Lógica | S | — | 060 | Bloqueada (060) |
| 062 | [La terraformación define cómo se valora una obra](../stories/calidad-de-codigo/historia-062-la-terraformacion-define-como-se-valora-una-obra.md) | Lógica | S | — | 061 | Bloqueada (061) |
| 063 | [Cada sistema declara los lectores de su plano](../stories/calidad-de-codigo/historia-063-cada-sistema-declara-los-lectores-de-su-plano.md) | Lógica | S | — | 062 | Bloqueada (062) |
| 064 | [Un evaluador dice qué lectores necesita](../stories/calidad-de-codigo/historia-064-un-evaluador-dice-que-lectores-necesita.md) | Lógica | S | — | 063 | Bloqueada (063) |
| 065 | [Caminos y terreno evalúan con sus propios lectores](../stories/calidad-de-codigo/historia-065-caminos-y-terreno-evaluan-con-sus-lectores.md) | Lógica | S | — | 064 | Bloqueada (064) |
| 066 | [Las bocas y los cortes de una acequia van con su sistema](../stories/calidad-de-codigo/historia-066-las-bocas-de-una-acequia-van-con-su-sistema.md) | Lógica | S | — | 031 | Bloqueada (031) |
| 067 | [El trazo de una acequia va con su sistema](../stories/calidad-de-codigo/historia-067-el-trazo-de-una-acequia-va-con-su-sistema.md) | Lógica | S | — | 066 | Bloqueada (066) |
| 068 | [El plano de acequias va con su sistema](../stories/calidad-de-codigo/historia-068-el-plano-de-acequias-va-con-su-sistema.md) | Lógica | S | — | 067 | Bloqueada (067) |
| 069 | [El evaluador de acequias va con las capturas](../stories/calidad-de-codigo/historia-069-el-evaluador-de-acequias-va-con-las-capturas.md) | Lógica | S | — | 068 | Bloqueada (068) |
| 070 | [Los auxiliares del evaluador de acequias van con él](../stories/calidad-de-codigo/historia-070-los-auxiliares-del-evaluador-de-acequias.md) | Lógica | S | — | 069 | Bloqueada (069) |
| 071 | [Los lectores de obras de la captura, en su carpeta](../stories/calidad-de-codigo/historia-071-los-lectores-de-obras-van-con-las-capturas.md) | Lógica | S | — | 062, 034, 070 | Bloqueada (062, 034, 070) |
| 072 | [Los lectores de red y de terreno de la captura, en su carpeta](../stories/calidad-de-codigo/historia-072-los-lectores-de-red-y-terreno-van-con-las-capturas.md) | Lógica | S | — | 031, 071 | Bloqueada (031, 071) |
| 073 | [La captura del mundo, en su carpeta](../stories/calidad-de-codigo/historia-073-la-captura-del-mundo-en-su-carpeta.md) | Lógica | S | — | 033, 034, 072 | Bloqueada (033, 034, 072) |
| 074 | [IWorldReaders, por encima de los sistemas](../stories/calidad-de-codigo/historia-074-iworldreaders-por-encima-de-los-sistemas.md) | Lógica | S | — | 065, 073 | Bloqueada (065, 073) |
| 075 | [La vista previa no conoce ningún sistema](../stories/calidad-de-codigo/historia-075-la-vista-previa-no-conoce-ningun-sistema.md) | Lógica | S | — | 074 | Bloqueada (074) |
| 076 | [El análisis de textos ve un `new("…")` de tipo no evidente](../stories/calidad-de-codigo/historia-076-textos-con-tipo-no-evidente.md) | Lógica | M | 0 | — | Implementada |

Los cruces A1b (`StandingWall`) y A1c (`Substrate`) no llevan ficha: son en un solo sentido y, calculado sobre el código, no hacen falta para deshacer el círculo. A1f (caminos usan terraformación) queda cerrado: el usuario decidió el 2027-01-01 que los caminos van por encima de la terraformación, así que ese uso es correcto; lo que obliga a mover es la 058. Q-A8 (`SubscriberPhase`) lo cierra montaje 014, que ya está `Lista`.

### Orden de trabajo
Nada que toque `tests/Simulation.Tests`, `Roads` o `World/Terraforming` empieza hasta integrar `r1330-escalon`, que los reclama.

1. **Vigilantes:** 001 → 002 y 003. A la vez, 004, 005 y 056. Van primero para que lo demás no vuelva a crecer.
2. **Lo que el usuario pidió dividir ya**, en tres filas que pueden ir a la vez:
   - Herramientas: 007 → 008 → 009 → 010; y, tras las 162 y 162-2 de herramientas, 011 → 012 y 014. La 013, tras la 162 y antes de acequias 014.
   - Valle: 015 → 016 → 017 → 018.
   - Obras: 019 → 020 → 021 → 022 → 053.
3. **Círculos:** 023, 024a, 024b → 024c → 024d → 024e → 025, 026, 027 → 028 y 029 → 030, 031, 032, 033 y 058. Con la 020 hecha, 034 → 035. Al final, 036 y P1.
4. **Archivos grandes y copias,** sueltas, cuando nadie tenga abierto el archivo: 037 a 042, 044, 046, 047 y 054; después, 043, 045, 048, 057 → 050, 051, 052 y 049. La 055, cuando el usuario decida.
5. La 006, tras la 162-2 de herramientas.

**A la vez, sin pisarse:** una de herramientas, una del valle, una de obras y una de agua o de mapa. Como mucho dos compilando. Las de círculos comparten `folder-cycles-baseline.txt`, y las que encogen código, `size-baseline.txt`: si coinciden, el choque es de líneas borradas y se resuelve al integrar. Las muy pequeñas del mismo módulo se encadenan (027, 028 y 029; 031, 032 y 033).

### Choques con otras historias abiertas
| Historia abierta | Archivos que comparte | Historias de esta épica | Orden |
|---|---|---|---|
| herramientas 162 | `TerrainToolNode`, `ToolPanel` | 011, 012, 013, 014 | la 162 antes |
| herramientas 162-2 | `RoadToolNode`, `DitchToolNode`, `ValleyTools` | 006, 011, 012, 014 | la 162-2 antes |
| herramientas 160 | sin contar; previsible `TerrainToolNode` | 011, 012, 014 | recomendado: la 011 antes |
| herramientas 090 | `RoadPlanEvaluator`, `RoadPlanJunctions` | 048 | la 090 antes; ya hace la división, aquí no se repite |
| herramientas 154, 115, 076 y 052b | `ValleyView` y `ValleyTools`; controlador de caminos; `PlanPieceMesh` y `PlanGhost`; caminos publicados | 012 y 015 a 018; 007, 008 y 010; 014 y 038; 031 | nunca a la vez |
| acequias 014, 031, 035 y 040 a 042 | `ToolSelector`, `ToolPanel`, `DitchPlanController`, `DitchToolNode` | 007 a 014 | mejor las de aquí antes |
| obras 017i y 053-2; acequias 016, 017 y 032 | `ValleyView` | 015 a 018 | mejor las de aquí antes |
| acequias 003, 009, 021 y 034; varias de hidrología | `WaterProcesses` | 037 | mejor la 037 antes |

## Prácticas que le tocan
- **Mover y cambiar, en commits distintos.** Un revisor tiene que poder ver que un movimiento no cambia nada.
- **Arreglos, no trabajo nuevo:** cada ficha lleva `Arreglo de` y no cuenta para el tope de historias sin cerrar.
- **Revisión:** independiente para todo lo de simulación. Cada 8-10 historias, la del módulo.
- **Sin soak por historia:** el hash no cambia, así que basta el punto del día 1 12:00. Un soak corto al acabar cada grupo de obras, agua o círculos.

## Definición de hecho de la épica
- `folder-cycles-baseline.txt` está vacío, o solo queda lo que el usuario acepte tras la 036.
- `size-baseline.txt` no contiene `ValleyView.Start` ni los controladores de las herramientas, y la cifra de `WorkOrders` es la que dejó la 022.
- Cada fila de Pendiente tiene historia cerrada o decisión escrita del usuario.
