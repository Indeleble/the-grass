# Impacto del cambio: modelo de zonas urbanas, zonas de explotación y trabajadores

Origen: `docs/10-sistemas/produccion/zonas/propuesta-modelo-de-trabajo.md`, sección «Decisiones del usuario (2026-11-27)» · Aprobado por el usuario el 2026-11-27 · Aplicado por una sesión auxiliar de la principal en modo admin.
No se han tocado `colonos/trabajo`, `colonos/ciclo-de-vida`, `construccion/edificios`, `produccion/recoleccion` ni `produccion/mineria` (los rehacen otras sesiones), ni `docs/00-vision/descripcion-del-juego.md`.

## Resumen
Hay tres clases de zona: **urbana** (edificios, subzonas, pilas; con **dominio**), de **explotación** (otra capa, donde se tala, recolecta, pica o cultiva; sin solape entre sí) y **Bosque de difuntos**. El edificio de trabajadores da **aforo** y es el comedor de la jornada; los edificios de proceso descuentan sus puestos del aforo; el resto son **genéricos** del dominio (siempre queda 1). Las zonas de explotación se asignan **a mano** a edificios de trabajadores (salvo el botón «crear zona»). Un genérico sin explotación está en **ocio** y no se desasigna; se avisa como estado. El **campamento** es una zona urbana implícita cuyo aforo se descuenta del de las zonas con dominio. La asignación es automática y la manual (cupos, fijados, exclusiones) es opcional.

Decisiones del usuario que mandan sobre la propuesta: pilares (sin microgestión **obligatoria**); preguntas 1 a 19 las recomendadas salvo 7 (ocio), 10 (sin solape), 12 (asignación siempre a mano a edificios), 13 (mínimo 1 genérico) y 14 (Bosque de difuntos, tercer tipo).

## Documentos aprobados cambiados (todos conservan `estado: aprobado`)
| Documento | Cambio | Commit |
|---|---|---|
| `produccion/zonas` (especificación, pruebas, revisiones) | Tres clases de zona; reglas 1, 2, 3, 6 a 13 reescritas; reglas nuevas 14 a 17; F1 y F2 adaptadas, F3 a F6 nuevas; parámetros, interfaz, dependencias, casos límite y arquitectura. Pruebas: reescritos 20 criterios, nuevos CA-49 a CA-72 y CI-08 a CI-12 | 6c61bd4 |
| `colonos/necesidades` | Regla 12 (comida de la jornada en el edificio de trabajadores) y 28.5 (servicio y ocio); requisito 4a a trabajo; CA-82 a CA-84 | 667ba88 |
| `construccion/obras` | Regla 4 (constructores del dominio construcción y del campamento), regla 5 (acarreo mixto), caso límite 1; CA-36 reescrito, CA-56 y CA-57 | 06883a0 |
| `logistica/almacenamiento` | Regla 4: local o general en la zona urbana; destino de lo producido en la zona urbana del trabajador | b08bf03 |
| `produccion/recursos-y-materiales` | Regla 9: el almacén es el de la zona urbana del trabajador | b08bf03 |
| `interfaz/avisos` | Tipo nuevo `edificio_sin_explotacion` (estado, informativo, P); CA-108 | ea3889d |
| `docs/00-vision/pilares.md` | Pilar 2 y anti-pilar a «sin microgestión obligatoria» (§4.7) | a67630c |
| `colonos/atributos-y-habilidades` | Nota en la regla 8: los dominios no son categorías | 83c835f |

Índices y agregados (esta sesión): `mapa-de-sistemas.md` (filas de zonas, trabajo, obras, recolección, minería e inicio y fin) y `requisitos-tecnicos.md` (TR-zonas-004 a 007, sin renumerar).

## Preguntas nuevas que ha abierto la aplicación (con recomendada)
Las tres están en la especificación de zonas, «Por confirmar», marcadas `(P)`:
1. **P-A. Genéricos por edificio.** Al asignar las zonas de explotación a edificios (decisión 12), el reparto (F5) necesita genéricos por edificio. Recomendada: `G(e)` proporcional al aforo del edificio, en enteros, con el resto a los de menor identificador.
2. **P-B. Campamento sin edificio.** No hay edificio al que asignar la zona de explotación el día 1. Recomendada: el campamento es asignable a mano como un edificio de trabajadores virtual y el «crear zona» está también en su panel. Alternativa (choca con la decisión 12): asignación automática al campamento mientras no haya edificios.
3. **P-C. Solape del Bosque de difuntos.** Recomendada: solapa zonas urbanas, no solapa zonas de explotación ni otro Bosque.
Además: la gravedad del aviso `edificio_sin_explotacion` (informativo, sin pausa) es (P); el usuario no la fijó.

## Lo que queda para los borradores (otras sesiones)
- **`colonos/trabajo`:** invertir «lo que no se toma» (asignación manual opcional); regla 3 (aforo, puestos de proceso, genéricos por edificio y zona de explotación); reglas 4 y F5 (reparto dentro de cada zona de explotación y reparto de genéricos, F5 de zonas); reglas 7, 10 a 15, 17, 21, 23; cupos, fijaciones, exclusiones, aprendices con puestos manuales; mínimo 1 genérico y prioridad aforo-proceso; ocio; sitio del genérico = su zona de explotación; publicar zona urbana y sitio por colono (comedor); contrato con obras (constructores).
- **`construccion/edificios`:** `edificio_de_trabajadores` da aforo y es comedor; función `proceso` con `puestos_proceso`; «Plazas» → «Aforo»; botón «crear zona»; sitio de los genéricos; ampliar queda fuera del MVP; celdas bajo el edificio respecto a zonas de explotación (exclusión derivada).
- **`produccion/recoleccion`:** `area_recoleccion` pasa a tipos de explotación `tala` y `recoleccion`, sin solape entre ellos; reglas 6, 8, 9, 10; **cambio de balance importante (reglas 12 y F4):** con el campamento, recolectar fruta ya no exige el primer edificio de trabajo; recalcular la tabla de sensibilidad y medirlo en el soak (CI-12).
- **`produccion/mineria`:** `area_extraccion` pasa a zona de explotación `extraccion`; M5: edificio de trabajadores en zona urbana de dominio minería; demanda = contenido; destino y hueco por zona urbana; edificio Anegado → *Sin aforo*.
- **`colonos/ciclo-de-vida`:** Bosque de difuntos como tercer tipo de zona (regla 19, requisito 20).
- **Por escribir:** agricultura (dominio, `cultivo`), procesos (puestos de proceso, dominio, categoría), transporte (porteadores de logística, acarreo de cada dominio), inicio y fin (campamento, `aforo_inicial_campamento`), capas de información y extensión de herramientas de trazado (herramienta y paneles de zonas de explotación), progresión.

## Para la principal
- `/indexar-docs` (README de zonas, avisos y demás); la descripción del juego sigue diciendo «no microgestiona» (§4, §6, §9): propuesta de texto en la propuesta, §4.8, si el usuario quiere editarla.
- Ejecutar `/soak-test` o recalcular, cuando existan, el camino crítico del día 31 (R6).
- Memoria: el modelo B está decidido y aplicado a los aprobados el 2026-11-27.

## Segunda ronda (2026-11-28)
Decisiones del usuario en `propuesta-modelo-de-trabajo.md`, «Segunda ronda». Aplicado en modo admin por una sesión auxiliar de la principal; todos los documentos mantienen `estado: aprobado`.
- **`produccion/zonas`:** Q1 (genéricos solo del dominio, no llenan edificios de proceso; resuelve P-A), Q2 (campamento como edificio de trabajadores con asignación manual y «crear zona»; resuelve P-B), Q3 (el Bosque de difuntos no solapa ninguna zona; resuelve P-C), Q5 y Q6 (ocio lo gestiona `colonos/ocio`; un genérico en ocio no cambia de puesto), Q11 (`extraccion` con casillas por material; tipos MVP `tala`, `recoleccion`, `extraccion`; colocar edificios nunca se rechaza). «Por confirmar» queda vacío. Pruebas: CA-55, CA-65, CA-72 ajustados; nuevos CA-73 a CA-76.
- **`interfaz/avisos`:** `edificio_sin_explotacion` con dos motivos, informativo, sin pausa, agrupado por día (Q4); sin (P). CA-108 ajustado.
- **`colonos/necesidades`:** ocio gestionado por `colonos/ocio` (en el MVP pasea); viaje al comedor en la franja de comida (Q10). Sin cambios de reglas.
- **`mapa-de-sistemas.md`:** `colonos/ocio` pasa a MVP (mínimo: pasear) además de su alcance completo en Alpha.
- **Descripción del juego (Q16): NO aplicado.** La edición de §4, §6 y §9 fue denegada por permisos en esta sesión; sigue pendiente de la sesión principal.
- **Pendiente para otras sesiones:** colonos/trabajo, colonos/ocio (por especificar, ahora MVP), construccion/edificios, produccion/recoleccion y produccion/mineria deben alinearse con Q1, Q2 y Q11.
- **Dudas (con recomendada):** (1) F3 conserva `G(e)` proporcional al aforo de cada edificio de trabajadores para repartir genéricos; si Q1 quería que el genérico no dependa del edificio, hay que cambiar F3 y F5 (recomendada: mantener). (2) Agrupar por día un aviso que antes era «uno por edificio» puede requerir ajustar la regla de agrupación de avisos (recomendada: revisarlo en la próxima pasada de avisos).

## Tercera ronda (2026-11-28)
Decisiones del usuario aplicadas en modo admin por una sesión auxiliar de la principal; todos los documentos mantienen `estado: aprobado`, con su entrada «Cambio aprobado por el usuario (2026-11-28)» en `revisiones.md`.
- **A. Genéricos de la zona urbana (Q1, opción a).** Resuelve la duda (1) de la segunda ronda: `produccion/zonas` elimina `G(e)`; F3 y F5 reparten por zona urbana y zona de explotación (alineado con F5a de `colonos/trabajo`); los cupos de genéricos son por zona urbana; una zona urbana cuenta una vez por zona de explotación aunque tenga varios edificios asignados. Pruebas: CA-55, CA-56, CA-60 y CA-72 ajustados; P-A y casos límite reescritos.
- **B. Jornada configurable por edificio (O12 de ocio).** `colonos/necesidades`: horario por defecto de la colonia (el de siempre) y regla 5b (jornada de un puesto: inicio y duración con límites en `data/`; las franjas del colono con puesto derivan de la jornada de su puesto y `tarde` absorbe la diferencia; rige desde el día siguiente); reglas 5, 6, 7, 9, 20 y 25 ajustadas, parámetros nuevos y pruebas CA-61 (ajustado) y CA-85 a CA-88. `partida/tiempo` (nota en la regla 6) y `colonos/atributos-y-habilidades` (caso 17 y dependencias; la práctica ya contaba horas trabajadas): sin cambios de fórmula.
- **Abiertas, con recomendada ya escrita:** (19) jornada de un genérico: (a) la del edificio de trabajadores de su zona urbana con asignada la zona de explotación donde trabaja, menor identificador si hay varios [recomendada]; (b) jornada propia de la zona urbana; (c) la del edificio más cercano. (20) ritmo de `partida/tiempo`: (a) solo el horario por defecto [recomendada]; (b) según los colonos que trabajan en cada hora. Además, `colonos/necesidades` dejó escritos los rangos P de la jornada (inicio 05:00–10:00 para no tener turnos de noche; duración 4–10 h): el usuario puede cambiarlos.
- **Mapa y trazabilidad:** `colonos/ocio` en el mapa con el MVP (paseo) y sus dependencias; las filas de ocio de `colonist-mood` (indirecta, eventos sociales) y `cooking` (taberna, festín) pasan a «aplazado (visión completa de colonos/ocio)».
- **Para otras sesiones:** `colonos/trabajo` (borrador) dice «franjas `trabajo` del horario»: debe pasar a «del puesto» (pregunta 21 de necesidades); `construccion/edificios` (aprobado) debería mostrar la jornada en el panel del edificio y `colonos/ocio` alinear O12 con la regla 5b; la regla de aviso agrupado sigue pendiente.
