# Documentación de The Grass
> Generado por /indexar-docs el 2027-01-01 (estados, fechas y documentos nuevos al día; las preguntas abiertas son las del recuento del 2026-12-07 y los documentos nuevos llevan «—»). No editar a mano dentro del bloque.

<!-- indice:inicio -->
## Estado general
| Estado | Documentos |
|---|---|
| borrador | 150 |
| en-revision | 0 |
| aprobado | 91 |
| Preguntas abiertas | sin recontar (18 el 2026-12-07) |

Cuenta los 241 documentos con cabecera YAML (los README no la llevan). Aprobados: 38 especificaciones, 22 documentos de pruebas, 2 de visión y 29 ADR.

**Criterio de recuento** (usuario, 2026-11-24): preguntas abiertas únicas de la lista «Preguntas abiertas» de cada documento. No cuentan las leyendas de marcas, las menciones en el texto, las de `revisiones.md` o `pruebas.md`, las cerradas ni las que dicen «aplicada la recomendada». Recuento del 2026-12-07: generación 2, hidrología 4, atributos 3, clima 1, tiempo 1, caminos 1, mapa de sistemas 2, `colonos/transporte` 1 (en su README) y registro TR 3; total 18. Los documentos temáticos de `20-arquitectura/` y los ADR llevan su cuenta en su lista y no se suman. Las fichas de `30-investigacion/` no se recuentan.

## Visión
- [Visión](00-vision/README.md): índice de la carpeta
- [Descripción del juego](00-vision/descripcion-del-juego.md): del usuario (aprobado, sin preguntas abiertas)
- [Pilares](00-vision/pilares.md): aprobado
- [Lore](00-vision/lore.md): borrador
- Glosario: pendiente
- [Borradores de entrada](00-vision/borradores/README.md) (15 `.md` y el PDF de referencias visuales); su destino está en la [trazabilidad](10-sistemas/trazabilidad-borradores.md)

## Sistemas
[Mapa de sistemas](10-sistemas/mapa-de-sistemas.md) (borrador, 2 preguntas) · [Trazabilidad de los borradores](10-sistemas/trazabilidad-borradores.md) (borrador) · [Revisión cruzada 2026-11-30](10-sistemas/revision-cruzada-2026-11-30.md) (borrador; FAIL con 8 bloqueos, decididos por el usuario y propagados en admin) · [Revisión cruzada 2026-11-30b](10-sistemas/revision-cruzada-2026-11-30b.md) (borrador; CONCERNS: bloqueos resueltos, 6 avisos para los ADR)

| Sistema | Subsistema | Especificación | Pruebas | Técnica | ADRs | Preguntas |
|---|---|---|---|---|---|---|
| [mundo](10-sistemas/mundo/README.md) | generacion-del-mapa | [aprobado](10-sistemas/mundo/generacion-del-mapa/especificacion.md) | [borrador](10-sistemas/mundo/generacion-del-mapa/pruebas.md) | — | — | 2 |
| | terraformacion | [aprobado](10-sistemas/mundo/terraformacion/especificacion.md) | [borrador](10-sistemas/mundo/terraformacion/pruebas.md) | — | — | 0 |
| | suelo | [aprobado](10-sistemas/mundo/suelo/especificacion.md) | [borrador](10-sistemas/mundo/suelo/pruebas.md) | — | — | 0 |
| | clima | [aprobado](10-sistemas/mundo/clima/especificacion.md) | [borrador](10-sistemas/mundo/clima/pruebas.md) | — | [0023](40-decisiones/adr-0023-microclima.md) | 1 (diseño futuro) |
| [agua](10-sistemas/agua/README.md) | hidrologia | [aprobado](10-sistemas/agua/hidrologia/especificacion.md) | [borrador](10-sistemas/agua/hidrologia/pruebas.md) | — | — | 4 (spike R-04) |
| | obras-hidraulicas | [aprobado](10-sistemas/agua/obras-hidraulicas/especificacion.md) | [aprobado](10-sistemas/agua/obras-hidraulicas/pruebas.md) | — | [0020](40-decisiones/adr-0020-canales-y-obras-hidraulicas.md) | 0 |
| | riego | [aprobado](10-sistemas/agua/riego/especificacion.md) | [aprobado](10-sistemas/agua/riego/pruebas.md) | — | [0020](40-decisiones/adr-0020-canales-y-obras-hidraulicas.md) | 0 |
| [ecologia](10-sistemas/ecologia/README.md) | estado-ecologico | pendiente | pendiente | — | — | 0 |
| | vegetacion | [aprobado](10-sistemas/ecologia/vegetacion/especificacion.md) | [borrador](10-sistemas/ecologia/vegetacion/pruebas.md) | — | — | 0 |
| | fauna | pendiente | pendiente | — | — | 0 |
| | reforestacion | pendiente | pendiente | — | — | 0 |
| [colonos](10-sistemas/colonos/README.md) | atributos-y-habilidades | [aprobado](10-sistemas/colonos/atributos-y-habilidades/especificacion.md) | [borrador](10-sistemas/colonos/atributos-y-habilidades/pruebas.md) | — | — | 3 (1 y 2 aplazadas; 4 de otra especificación) |
| | ciclo-de-vida | [aprobado](10-sistemas/colonos/ciclo-de-vida/especificacion.md) | [aprobado](10-sistemas/colonos/ciclo-de-vida/pruebas.md) | — | — | 0 (todas decididas) |
| | necesidades | [aprobado](10-sistemas/colonos/necesidades/especificacion.md) | [aprobado](10-sistemas/colonos/necesidades/pruebas.md) | — | — | 0 (19 y 20 resueltas el 2026-11-29) |
| | trabajo | [aprobado](10-sistemas/colonos/trabajo/especificacion.md) | [aprobado](10-sistemas/colonos/trabajo/pruebas.md) | — | [0015](40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md), [0028](40-decisiones/adr-0028-asignacion-con-rutas.md) | 0 (2 de R1 con la recomendada aplicada) |
| | salud | [borrador](10-sistemas/colonos/salud/especificacion.md) | [borrador](10-sistemas/colonos/salud/pruebas.md) | — | — | — |
| | nutricion | pendiente | pendiente | — | — | 0 |
| | animo | pendiente | pendiente | — | — | 0 |
| | ocio | [aprobado](10-sistemas/colonos/ocio/especificacion.md) | [aprobado](10-sistemas/colonos/ocio/pruebas.md) | — | [0014](40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md) | 0 (2 de R1 con la recomendada aplicada) |
| | transporte | [aprobado](10-sistemas/colonos/transporte/especificacion.md) | [aprobado](10-sistemas/colonos/transporte/pruebas.md) | — | [0014](40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md) | 1 (en el README; otras 2 con la recomendada aplicada) |
| [produccion](10-sistemas/produccion/README.md) | recursos-y-materiales | [aprobado](10-sistemas/produccion/recursos-y-materiales/especificacion.md) | [borrador](10-sistemas/produccion/recursos-y-materiales/pruebas.md) | — | — | 0 |
| | zonas | [aprobado](10-sistemas/produccion/zonas/especificacion.md) | [aprobado](10-sistemas/produccion/zonas/pruebas.md) | — | — | 0 |
| | procesos-y-subproductos | [aprobado](10-sistemas/produccion/procesos-y-subproductos/especificacion.md) | [aprobado](10-sistemas/produccion/procesos-y-subproductos/pruebas.md) | — | — | 0 |
| | recoleccion | [aprobado](10-sistemas/produccion/recoleccion/especificacion.md) | [aprobado](10-sistemas/produccion/recoleccion/pruebas.md) | — | — | 0 |
| | mineria | [aprobado](10-sistemas/produccion/mineria/especificacion.md) | [aprobado](10-sistemas/produccion/mineria/pruebas.md) | — | — | 0 |
| | herramientas | pendiente | pendiente | — | — | 0 |
| | cocina | pendiente | pendiente | — | — | 0 |
| [agricultura](10-sistemas/agricultura/README.md) | cultivos | [aprobado](10-sistemas/agricultura/cultivos/especificacion.md) | [aprobado](10-sistemas/agricultura/cultivos/pruebas.md) | — | — | 0 |
| | ganaderia | pendiente | pendiente | — | — | 0 |
| [logistica](10-sistemas/logistica/README.md) | almacenamiento | [aprobado](10-sistemas/logistica/almacenamiento/especificacion.md) | [borrador](10-sistemas/logistica/almacenamiento/pruebas.md) | — | — | 0 |
| | transporte | [aprobado](10-sistemas/logistica/transporte/especificacion.md) | [aprobado](10-sistemas/logistica/transporte/pruebas.md) | — | — | 0 |
| | caminos | [aprobado](10-sistemas/logistica/caminos/especificacion.md) | [borrador](10-sistemas/logistica/caminos/pruebas.md) | — | [0014](40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md), [0016](40-decisiones/adr-0016-geometria-compartida.md) | 1 (aplazada) |
| [construccion](10-sistemas/construccion/README.md) | edificios | [aprobado](10-sistemas/construccion/edificios/especificacion.md) | [aprobado](10-sistemas/construccion/edificios/pruebas.md) | — | — | 0 |
| | obras | [aprobado](10-sistemas/construccion/obras/especificacion.md) | [aprobado](10-sistemas/construccion/obras/pruebas.md) | — | — | 0 |
| [energia](10-sistemas/energia/README.md) | mecanica | pendiente | pendiente | — | — | 0 |
| | vapor-y-carbon | pendiente | pendiente | — | — | 0 |
| | electricidad | pendiente | pendiente | — | — | 0 |
| [progresion](10-sistemas/progresion/README.md) | investigacion | pendiente | pendiente | — | — | 0 |
| | tecnologias | pendiente | pendiente | — | — | 0 |
| | ruinas | pendiente | pendiente | — | — | 0 |
| [partida](10-sistemas/partida/README.md) | tiempo | [aprobado](10-sistemas/partida/tiempo/especificacion.md) | [borrador](10-sistemas/partida/tiempo/pruebas.md) | — | — | 1 (aplazada) |
| | inicio-y-fin | [aprobado](10-sistemas/partida/inicio-y-fin/especificacion.md) | [aprobado](10-sistemas/partida/inicio-y-fin/pruebas.md) | — | [0024](40-decisiones/adr-0024-secuencia-de-creacion-de-la-partida.md) | 0 |
| | inicio-y-fin: pantallas | [aprobado](10-sistemas/partida/inicio-y-fin/pantallas.md) | [aprobado](10-sistemas/partida/inicio-y-fin/pruebas-pantallas.md) | — | — | 0 |
| | guardado | [aprobado](10-sistemas/partida/guardado/especificacion.md) | [aprobado](10-sistemas/partida/guardado/pruebas.md) | — | [0012](40-decisiones/adr-0012-guardado-y-carga.md) | 0 |
| | opciones-y-mods | [aprobado](10-sistemas/partida/opciones-y-mods/especificacion.md) | [aprobado](10-sistemas/partida/opciones-y-mods/pruebas.md) | — | [0021](40-decisiones/adr-0021-modapi-y-mods.md) | 0 |
| [interfaz](10-sistemas/interfaz/README.md) | capas-de-informacion | [aprobado](10-sistemas/interfaz/capas-de-informacion/especificacion.md) | [aprobado](10-sistemas/interfaz/capas-de-informacion/pruebas.md) | — | — | 0 |
| | capas: panel del colono y lista | [aprobado](10-sistemas/interfaz/capas-de-informacion/panel-del-colono.md) | [aprobado](10-sistemas/interfaz/capas-de-informacion/pruebas-panel-del-colono.md) | — | — | 0 |
| | herramientas-de-trazado | [aprobado](10-sistemas/interfaz/herramientas-de-trazado/especificacion.md) | [borrador](10-sistemas/interfaz/herramientas-de-trazado/pruebas.md) | — | — | 0 |
| | trazado: extensión | [aprobado](10-sistemas/interfaz/herramientas-de-trazado/extension.md) | [aprobado](10-sistemas/interfaz/herramientas-de-trazado/pruebas-extension.md) | — | — | 0 |
| | avisos | [aprobado](10-sistemas/interfaz/avisos/especificacion.md) | [borrador](10-sistemas/interfaz/avisos/pruebas.md) | — | — | 0 |
| | camara-y-controles | [aprobado](10-sistemas/interfaz/camara-y-controles/especificacion.md) | [borrador](10-sistemas/interfaz/camara-y-controles/pruebas.md) | — | — | 0 |
| | ayuda | pendiente | pendiente | — | — | 0 |
| | ciclo-de-luz | [aprobado](10-sistemas/interfaz/ciclo-de-luz/especificacion.md) | [borrador](10-sistemas/interfaz/ciclo-de-luz/pruebas.md) | — | [0019](40-decisiones/adr-0019-luz-sombras-y-entorno.md) | 0 |
| | idioma-y-textos | [aprobado](10-sistemas/interfaz/idioma-y-textos/especificacion.md) | [borrador](10-sistemas/interfaz/idioma-y-textos/pruebas.md) | — | [0027](40-decisiones/adr-0027-traduccion.md) | 0 |

Todas las especificaciones y `pruebas.md` listadas tienen además su `revisiones.md` (borrador), salvo las pendientes. `produccion/zonas` guarda también la [propuesta del modelo de trabajo](10-sistemas/produccion/zonas/propuesta-modelo-de-trabajo.md) (borrador) y `partida/tiempo`, la [propuesta del tiempo observable](10-sistemas/partida/tiempo/propuesta-tiempo-observable.md) (borrador, 2026-11-30).
Otros documentos: [El arco de la partida](10-sistemas/arco-de-la-partida.md) (borrador) · [Propuesta — sexo, orientación y nombres de los colonos](10-sistemas/colonos/ciclo-de-vida/propuesta-sexo-y-orientacion-2026-12-06.md) (borrador) · [Pantallas de idioma y textos](10-sistemas/interfaz/idioma-y-textos/pantallas.md) (borrador).

## Arquitectura
- [Arquitectura](20-arquitectura/README.md): índice de la carpeta
- [Visión general](20-arquitectura/vision-general.md): borrador, 5 preguntas abiertas
- [Registro de requisitos técnicos (TR)](20-arquitectura/requisitos-tecnicos.md): borrador, 3 preguntas abiertas; 298 TR vigentes: 274 resueltos, 18 parciales y 6 sin ADR
- [Trazabilidad TR → ADR](20-arquitectura/trazabilidad.md): borrador; anterior a la aprobación del 2026-12-07
- [Glosario de identificadores](20-arquitectura/glosario-de-identificadores.md): borrador, sin preguntas abiertas
- [Manifiesto de control](20-arquitectura/manifiesto-de-control.md): borrador, versión 2027-01-01, sin preguntas abiertas
- [Ensamblados, capas y dueños](20-arquitectura/capas.md): borrador, 1 pregunta abierta
- [Bucle de pasos, comandos y determinismo](20-arquitectura/determinismo.md): borrador, 3 preguntas abiertas
- [Datos, registro de contenido y ajustes](20-arquitectura/datos.md): borrador, 1 pregunta abierta
- [Rejilla del terreno y generación](20-arquitectura/rejilla-del-terreno.md): borrador, 1 pregunta abierta
- [Escalas y presupuestos de rendimiento](20-arquitectura/rendimiento.md): borrador, 2 preguntas abiertas
- [Mods y TheGrass.ModApi](20-arquitectura/mods.md): borrador, 1 pregunta abierta
- [Diseño técnico del núcleo del agua](20-arquitectura/agua-nucleo.md): borrador, 5 preguntas abiertas
- [Revisión de arquitectura 2026-12-02](20-arquitectura/revision-arquitectura-2026-12-02.md): borrador; FAIL de cobertura del MVP; sus 7 preguntas, decididas en el propio informe
- [Revisión de arquitectura 2026-12-06](20-arquitectura/revision-arquitectura-2026-12-06.md): borrador
- [Revisión de arquitectura 2026-12-07](20-arquitectura/revision-arquitectura-2026-12-07.md): borrador

## Decisiones transversales
- [Decisiones (ADR)](40-decisiones/README.md): índice de la carpeta
- [ADR-0001 — Método del agua](40-decisiones/adr-0001-metodo-del-agua.md): aprobado, 2 preguntas abiertas
- [ADR-0002 — Bucle, fases, orden y hash](40-decisiones/adr-0002-bucle-fases-orden-y-hash.md): aprobado, 2 (P8 y P11, no bloquean)
- [ADR-0003 — Comandos](40-decisiones/adr-0003-comandos.md): aprobado, 2
- [ADR-0004 — Cantidades exactas y números deterministas](40-decisiones/adr-0004-numeros-exactos.md): aprobado, 1
- [ADR-0005 — Azar determinista por clave](40-decisiones/adr-0005-azar-determinista.md): aprobado
- [ADR-0006 — Almacenamiento de entidades](40-decisiones/adr-0006-entidades.md): aprobado
- [ADR-0007 — Datos, registro de contenido y convenciones](40-decisiones/adr-0007-datos-y-convenciones.md): aprobado
- [ADR-0008 — Rejilla del terreno](40-decisiones/adr-0008-rejilla-del-terreno.md): aprobado
- [ADR-0009 — Generación determinista del mapa](40-decisiones/adr-0009-generacion-del-mapa.md): aprobado, 1 (días de G y Terrain3D)
- [ADR-0010 — Publicación de la simulación a la vista](40-decisiones/adr-0010-publicacion-a-la-vista.md): aprobado
- [ADR-0011 — Presentación sin Godot](40-decisiones/adr-0011-presentacion-sin-godot.md): aprobado
- [ADR-0012 — Guardado y carga](40-decisiones/adr-0012-guardado-y-carga.md): aprobado
- [ADR-0013 — Humedad del suelo y acuífero](40-decisiones/adr-0013-humedad-y-acuifero.md): aprobado, 1 (percolación en trozos de dos tramos)
- [ADR-0014 — Rutas, conectividad y desplazamiento de colonos](40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md): aprobado, 6
- [ADR-0015 — Índices espaciales, reservas y asignación a escala](40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md): aprobado, 1
- [ADR-0016 — Geometría compartida](40-decisiones/adr-0016-geometria-compartida.md): aprobado
- [ADR-0017 — Render del terreno y de sus ediciones](40-decisiones/adr-0017-render-del-terreno.md): aprobado, 2
- [ADR-0018 — Render de instancias](40-decisiones/adr-0018-render-de-instancias.md): aprobado, 2
- [ADR-0019 — Luz, sombras y entorno](40-decisiones/adr-0019-luz-sombras-y-entorno.md): aprobado, 3
- [ADR-0020 — Canales y obras hidráulicas](40-decisiones/adr-0020-canales-y-obras-hidraulicas.md): aprobado
- [ADR-0021 — ModApi, carga y aislamiento de mods](40-decisiones/adr-0021-modapi-y-mods.md): aprobado
- [ADR-0022 — Avisos: dónde viven, identidad y registro](40-decisiones/adr-0022-avisos.md): aprobado
- [ADR-0023 — Microclima: resolución, radios grandes y foto diaria](40-decisiones/adr-0023-microclima.md): aprobado
- [ADR-0024 — Secuencia de creación de la partida](40-decisiones/adr-0024-secuencia-de-creacion-de-la-partida.md): aprobado
- [ADR-0025 — Archivos de guardado](40-decisiones/adr-0025-archivos-de-guardado.md): aprobado
- [ADR-0026 — Identificadores técnicos en inglés y migración](40-decisiones/adr-0026-identificadores-en-ingles.md): aprobado
- [ADR-0027 — Textos traducibles](40-decisiones/adr-0027-traduccion.md): aprobado
- [ADR-0028 — Asignación con rutas](40-decisiones/adr-0028-asignacion-con-rutas.md): aprobado, 1
- [ADR-0029 — Raíz de composición de la partida](40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md): aprobado

## Investigación
- [Síntesis de los borradores de visión](30-investigacion/sintesis-borradores-2026-11-20.md): borrador
- [Revisión del árbol de sistemas](30-investigacion/revision-arbol-sistemas-2026-11-21.md): borrador
- [Revisión de alcance del mapa de sistemas](30-investigacion/revision-alcance-2026-11-21.md): borrador
- [Spike — terreno, agua y caminos juntos (R-01, R-04, R-06)](30-investigacion/spike-terreno-agua-caminos.md): borrador, resultado parcial, 7 preguntas nuevas
- [Spike — método único del agua](30-investigacion/spike-agua-metodo-unico.md): borrador, 6 preguntas nuevas
- [Spike — agua a 10x: GPU dispersa y multirresolución](30-investigacion/spike-agua-gpu-multirresolucion.md): borrador, resultado parcial, 1 pregunta
- [Spike 4 — G con el render y paso local](30-investigacion/spike-agua-render-paso-local.md): borrador
- [Spike 5 — tormenta repartida, palancas de G y obstáculos](30-investigacion/spike-agua-optimizacion-tormenta.md): borrador
- [Spike — agua en subrejilla y embalses de nivel horizontal](30-investigacion/spike-agua-subrejilla-embalses.md): borrador
- [Spike — CFL local por caras y acequias](30-investigacion/spike-agua-cfl-local-acequias.md): borrador
- [Spike — subrejilla de 8 m con refinado local a 2 m](30-investigacion/spike-agua-refinado-local.md): borrador
- [Estado del arte del agua](30-investigacion/estado-del-arte-agua.md): borrador
- [Realismo del agua: fenómenos, ejes y renuncias](30-investigacion/agua-realismo-y-renuncias.md): borrador
- [Spike 9 — tormenta de G repartida en fotogramas y optimizaciones exactas](30-investigacion/spike-agua-fotogramas-optimizacion.md): borrador, 2 preguntas nuevas
- [Síntesis de la investigación del agua](30-investigacion/sintesis-agua.md): borrador (2026-11-29), con las 12 decisiones del usuario (P1) y sin preguntas abiertas
- [Spike — bucle y entidades (SP-2 y SP-3)](30-investigacion/spike-bucle-entidades.md): borrador
- [Spike — formato de data/ (SP-5)](30-investigacion/spike-formato-datos.md): borrador
- [Spike — números deterministas (SP-4)](30-investigacion/spike-numeros-deterministas.md): borrador
- [Spike — generación del mapa (SP-1)](30-investigacion/spike-generacion.md): borrador
- [Spike — generación del mapa, continuación (SP-1b)](30-investigacion/spike-generacion-b.md): borrador
- [Spike — humedad y acuífero (SP-7)](30-investigacion/spike-humedad-acuifero.md): borrador
- [Spike — humedad y acuífero, medición (SP-7b)](30-investigacion/spike-humedad-acuifero-b.md): borrador
- [Spike — guardado (SP-9)](30-investigacion/spike-guardado.md): borrador
- [Spike — rutas a escala (SP-6)](30-investigacion/spike-rutas.md): borrador, resultado parcial, 4 preguntas
- [Spike — rutas a escala, segunda iteración (SP-6b)](30-investigacion/spike-rutas-b.md): borrador, resultado parcial, 8 preguntas (varias cerradas por R1, R2, R8 y R9)
- [Spike — campo local de la casa a escala (SP-6c)](30-investigacion/spike-rutas-c.md): borrador, resultado negativo, 8 preguntas
- [Spike — ocio elegido cerca de donde está el colono (SP-6d)](30-investigacion/spike-rutas-d.md): borrador, resultado parcial, 10 preguntas (varias cerradas por R31 a R34)
- [Spike — render del terreno, instancias, luz y sombras (SP-8)](30-investigacion/spike-render.md): borrador, resultado parcial, 6 preguntas (varias cerradas por R4 a R7)
- [Spike — canales de cara en la esquina (S-7)](30-investigacion/spike-esquina-canales.md): borrador, resultado parcial, 2 preguntas
- [Spike — coste de los canales de cara (S-7b)](30-investigacion/spike-coste-canales.md): borrador, suficiente para ADR-0020, 2 preguntas
- [Spike — acequias con trazado libre (S-7c)](30-investigacion/spike-acequias-libres.md): borrador, suficiente para ADR-0020, 1 pregunta (cerrada en ADR-0020)
- [Spike — núcleo de canales con 2.000 acequias (S-7d)](30-investigacion/spike-nucleo-canales.md): borrador, suficiente; TFx adoptado (nota de ADR-0020)
- [Spike — pérdida local de la compuerta (S-7e)](30-investigacion/spike-compuerta.md): borrador, concluyente; compuerta GR adoptada (nota de ADR-0020)
- [Spike — estabilidad del núcleo del agua (S-7f)](30-investigacion/spike-estabilidad-agua.md): borrador, resultado parcial; remedio adoptado (notas de ADR-0001 y ADR-0020)
- [Spike — validación del remedio de estabilidad del agua (S-7g)](30-investigacion/spike-remedio-agua.md): borrador, resultado parcial; remedio aceptado con su coste y desviaciones
- [Spike — carga de mods (SP-10)](30-investigacion/spike-mods.md): borrador, suficiente para ADR-0021, 5 preguntas (cerradas en ADR-0021, salvo lo que se mide en la historia del cargador)
- [Spike — traducción en el motor (ADR-0027)](30-investigacion/spike-traduccion-motor.md): borrador
- [Spike — librería ICU MessageFormat (ADR-0027 N2)](30-investigacion/spike-icu-messageformat.md): borrador, 2 preguntas
- [Análisis de los huecos TR-guardado-006 y TR-partida-002](30-investigacion/analisis-huecos-guardado-partida.md): borrador, sin preguntas abiertas
- [Usos reales de canales y acequias — qué puede hacer el jugador y qué falta](30-investigacion/canales-y-acequias-usos-2026-12-31.md): borrador
- [Ideas, materiales de origen vegetal](30-investigacion/ideas-materiales-de-origen-vegetal.md): borrador
- [Un muro que corta el río — qué pasa, por qué y qué opciones hay](30-investigacion/muro-en-el-rio-2026-12-31.md): borrador
- [Optimización de GPU — terreno tallado, sombras, agua y lo que viene](30-investigacion/optimizacion-gpu-2026-12-29.md): borrador
- [Permacultura y agricultura sintrópica en The Grass](30-investigacion/permacultura-y-agricultura-sintropica.md): borrador
- [Tolerancia a la sequía y necesidad de agua por especie](30-investigacion/sequia-por-especie.md): borrador
- [Spike — ecología viva a escala del valle (vegetación y suelo que siguen al agua)](30-investigacion/spike-ecologia-viva.md): borrador
- [Toma de agua y tamaño libre de las acequias — propuesta de cambio con su impacto](30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md): borrador
- [Zanjas de 0,5 y 1 m — técnicas para dibujarlas y simularlas](30-investigacion/zanjas-estrechas-2026-12-29.md): borrador
- [Análisis del juego actual (auditoría de diseño, sesión A)](30-investigacion/auditoria-de-diseno/analisis-del-juego-actual.md): borrador
- [Auditoría de jugabilidad (auditoría de diseño, sesión A)](30-investigacion/auditoria-de-diseno/auditoria-de-jugabilidad.md): borrador
- [Auditoría de la simulación ecológica (auditoría de diseño, sesión C)](30-investigacion/auditoria-de-diseno/auditoria-de-simulacion-ecologica.md): borrador
- [Auditoría de diseño, fase 3. Base científica de la ecología](30-investigacion/auditoria-de-diseno/base-cientifica-de-la-ecologia.md): borrador
- [Dirección de diseño propuesta (auditoría de diseño, sesión C)](30-investigacion/auditoria-de-diseno/direccion-de-diseno-propuesta.md): borrador
- [La ecología en el proyecto (auditoría de diseño, sesión A)](30-investigacion/auditoria-de-diseno/ecologia-en-el-proyecto.md): borrador
- [Encargo de la auditoría de diseño (texto del usuario)](30-investigacion/auditoria-de-diseno/encargo.md): borrador
- [Hoja de ruta de diseño (auditoría de diseño, sesión C)](30-investigacion/auditoria-de-diseno/hoja-de-ruta-de-diseno.md): borrador
- [Interacciones entre sistemas (auditoría de diseño, sesión A)](30-investigacion/auditoria-de-diseno/interacciones-entre-sistemas.md): borrador
- [Auditoría de diseño, fase 4. Juegos de referencia](30-investigacion/auditoria-de-diseno/juegos-de-referencia.md): borrador
- [Oportunidades de diseño (auditoría de diseño, sesión C)](30-investigacion/auditoria-de-diseno/oportunidades-de-diseno.md): borrador
- [Paso 2, la comida se estropea (C1)](30-investigacion/auditoria-de-diseno/paso-2-comida-que-se-estropea.md): borrador
- [Paso 2, el nopal de dos caras (C2)](30-investigacion/auditoria-de-diseno/paso-2-nopal.md): borrador
- [Paso 2, los números del primer y segundo año (V4)](30-investigacion/auditoria-de-diseno/paso-2-numeros-del-primer-ano.md): borrador
- [Paso 3, guardar el agua; presas, charcas y zanjas (C4 y N5)](30-investigacion/auditoria-de-diseno/paso-3-agua-guardada.md): borrador
- [Paso 3, la lluvia lava la ladera desnuda (C3 y N4)](30-investigacion/auditoria-de-diseno/paso-3-lavado-de-ladera.md): borrador
- [Paso 3, la permacultura aplicada al valle (N5)](30-investigacion/auditoria-de-diseno/paso-3-permacultura-del-valle.md): borrador
- [Paso 3, semillas y reforestación (N2)](30-investigacion/auditoria-de-diseno/paso-3-semillas-y-reforestacion.md): borrador
- [Paso 3, el suelo vivo retiene agua (C4)](30-investigacion/auditoria-de-diseno/paso-3-suelo-que-retiene-agua.md): borrador
- [Preguntas abiertas (auditoría de diseño, sesión C)](30-investigacion/auditoria-de-diseno/preguntas-abiertas.md): borrador
- [Rejugabilidad y longevidad (auditoría de diseño, sesión C)](30-investigacion/auditoria-de-diseno/rejugabilidad.md): borrador
- [Resumen ejecutivo (auditoría de diseño, sesión C)](30-investigacion/auditoria-de-diseno/resumen-ejecutivo.md): borrador
- [Riesgos y problemas de diseño (auditoría de diseño, sesión A)](30-investigacion/auditoria-de-diseno/riesgos-y-problemas.md): borrador

## Referencias
- [Referencias](90-referencias/README.md): índice de la carpeta
- [Ficha de versión del motor (Godot)](90-referencias/godot/version.md): borrador

## Problemas encontrados
1. **Borradores sin cabecera YAML** (14): agriculture, colonist-attributes, colonist-mood, cooking, ecology, exploration, logistics, medicine, tech-catalog, tech-tree, tools, water, world-generation y zone-system. Son material de entrada del usuario.
2. **Nombres fuera de la norma** en `00-vision/borradores/`: los borradores están en inglés y el PDF `The_Grass_Referencias_Visuales.pdf` usa mayúsculas y guiones bajos.
3. **README con cabecera**: ninguno la lleva; se mantiene la propuesta de no llevarla (la regla de `docs.md` sigue marcada `[PREGUNTA: confirmar]`).
4. **Preguntas en README**: `colonos/transporte` (frontera con `logistica/transporte`) lleva una `[PREGUNTA]` en el texto manual; se cuenta en su sistema. `colonos/ciclo-de-vida/README.md` aún dice que el lugar del árbol es una `[PREGUNTA]` (ya decidida: zona Bosque de difuntos); es texto manual y solo se informa.
5. **Necesidades, preguntas 19 y 20**: resueltas el 2026-11-29 (J1 y la recomendada) y aplicadas en `colonos/necesidades` en modo admin; sin problema pendiente.
6. **Edificios, minería y recolección**: ya no tienen preguntas abiertas con lista propia (las que quedaban llevan «aplicada la recomendada» en línea). El índice anterior contaba 1, 25 y 0.
7. **Texto manual desfasado en herramientas de trazado**: su README habla de «una herramienta común»; la especificación define dos (caminos y terreno). Su fila de clima en Dependencias dice «viento local» y la regla 16 de clima dice «viento a ras de suelo». Solo se informa.
8. **Calibración pendiente** de materia orgánica en suelo y vegetación (erial a fértil en unos 10 años): se calibra con el soak.
9. **Fechas de cabecera**: varios documentos modificados después conservan su fecha anterior (entre ellos las especificaciones y ADR con propagaciones o notas del 2026-12-01 al 03). El índice sigue las cabeceras.
10. **`revisiones.md` sin cabecera YAML** (4): `agua/obras-hidraulicas`, `agua/riego`, `interfaz/capas-de-informacion` e `interfaz/idioma-y-textos`.
11. **Propagaciones de ADR-0020 y ADR-0021**: aplicadas en obras hidráulicas y riego; las de extensión de trazado, hidrología, opciones y mods y avisos, sin comprobar en esta pasada.
12. **Texto desfasado tras aprobar los 28 ADR** (solo se informa): `20-arquitectura/README.md` (texto manual: «19 ADR aprobados; faltan 0014, 0015 y 0017 a 0019»), `20-arquitectura/trazabilidad.md` (da 0014, 0015 y 0017 a 0019 como borrador) y `colonos/transporte`, pregunta 10 (llama borrador a ADR-0014).

Cabeceras: los 241 documentos tienen `estado` válido. `tools/validar-docs.ps1`: 0 errores y 0 avisos. Los apartados 3 a 12 de arriba son del 2026-12-07 y no se han vuelto a comprobar.
<!-- indice:fin -->
