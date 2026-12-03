---
titulo: Revisiones — Herramientas de trazado, extensión (acequias, zonas y edificios)
sistema: interfaz/herramientas-de-trazado
estado: borrador
fecha: 2026-11-30
relacionados:
  - docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas-extension.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/revisiones.md
---

# Revisiones — Herramientas de trazado, extensión

## Cambio admin (2026-12-03): ADR-0020 y ADR-0021
Fuente: ADR-0020 (aprobado el 2026-12-03), «Migración» y «Decisión del usuario». De ADR-0021 nada afecta a la extensión. Modo admin; `estado` sin cambios.
- Regla 32, F `caras(trazo)` y casos límite: reparto `T/n`, soleras intermedias en un solo trazo, vuelta inmediata sin caras.
- Radio: `radio_curva_min_acequia_m` = 2 m (2–50); cierra la pregunta 1.
- `conducto_no_admitido`: muro de más de una celda o giro dentro del muro; el cruce recto de una celda se admite. `[PREGUNTA: aplicada la recomendada]`: se mantiene también la solera sobre la coronación (nueva pregunta 1).
- Pruebas: CE-27 y CE-98 ajustados; CE-100 nuevo.

## Cambio admin (2026-12-03): restos de acequias libres
Decisiones del usuario (2026-12-03). Modo admin; `estado` sin cambios.
- Regla 30: los tramos de camino sirven de referencia a las guías al trazar una acequia (confirmado).
- Regla 32: confirmado el código de causa `radio_curva_min` en clase «ajustada».
- Editar nodos de una acequia del plano: por ahora no; en «Partes aplazadas» (regla 32).
- «Preguntas abiertas»: cierran dos de las tres; queda el valor y rango de `radio_curva_min_acequia_m`, pendiente de ADR-0020 (S-7c recomienda 2 m, sin fijarlo).
- Propuesta 6 (cámara y controles) anotada como aplicada. `pruebas-extension.md`: CE-96 cubre la referencia de acequia y la de camino.

## Cambio admin (2026-12-03): acequias con trazado libre
Decisiones del usuario (2026-12-03). Modo admin; `estado` sin cambios.
- Reglas 28, 30, 31 y 32: la herramienta de acequias tiene la misma libertad que la de caminos (puntos, rectas y arcos, trazo libre con `tolerancia_trazo_libre_m`, imán, guías). Sustituye la decisión del 2026-11-30 de la regla 32 (secuencia de caras más próxima a la recta) y, para acequias, la de la regla 30 (sin guías).
- E2: cadena 4-conexa que sigue la curva, con el largo real del trazo por cara (SC de S-7 generalizada); la malla sigue la curva; enlace en diagonal apagado. Detalle: ADR-0020 / S-7c.
- Radio mínimo por tipo (`radio_curva_min_acequia_m`, en obras hidráulicas), causa «ajustada» `radio_curva_min`; valor y rango pendientes de S-7c.
- `pruebas-extension.md`: CE-10, CE-12 y CE-21 precisados; nuevos CE-92 a CE-99. `conducto_no_admitido` sin cambios.
- Preguntas abiertas: 3 nuevas.

## Cambio admin (2026-12-02): ADR-0016 y revisión de arquitectura
Fuente: ADR-0016 (geometría compartida, aprobado el 2026-12-02), sección «Propagaciones». Modo admin; `estado` sin cambios.
- **E2** y regla de las acequias: la secuencia de caras es la de una cadena 4-conexa de celdas; la esquina en diagonal queda apagada hasta ADR-0020 (S-7).
- **E1:** la regla de la celda cortada por el borde es la de ADR-0016 D5 (centro de la celda, con borde izquierdo y superior dentro).
- «Pendiente de arquitectura»: E1, E2 y la consulta de la vista previa, resueltos en ADR-0016 (D5, D7, D8); la diagonal sigue en ADR-0020.
- `pruebas-extension.md`: sin cambios; ningún criterio usaba la diagonal de acequias. Pendiente para otra tarea: un criterio de la regla de borde de E1.

## Cambio admin (2026-11-30): revisión cruzada
**D-A9**: la Fantasía añade que trazar sin cifras es el camino por defecto (criterio CA-78k en `pruebas.md` de la base, que cubre también la extensión). `estado` sin cambios.

## Aprobación (2026-11-30)
El usuario aprueba la extensión y sus pruebas (decisiones recomendadas aceptadas; aprobación tras la revisión lean APPROVED). Quedan como menores el ADR S-7 y el tamaño de celda del ADR del terreno (hallazgos 11 y 12).

Registro de revisiones de `extension.md` y `pruebas-extension.md`. La base tiene el suyo en `revisiones.md`.

## Redacción inicial — 2026-11-30 — sesión en paralelo `trazado-ext` (sin usuario)

Sin `/design-review` (no pedido a esta sesión). Redactada en borrador por la sesión `trazado-ext` sin nadie delante, con las **opciones recomendadas aplicadas** y cada una marcada `[PREGUNTA: aplicada la recomendada …]` en `extension.md` y repetida en sus «Preguntas abiertas» (16). Decisión del usuario previa (2026-11-30): extensión en documento aparte y en borrador; la base aprobada no se edita.

Decisiones aplicadas que la revisión debe confirmar o cambiar:
1. Un plano de acequias o de zonas = un comando atómico; un plano de edificios = N comandos independientes en el mismo paso (regla 27).
2. Imán de la base con objetivos nuevos; sin guías de ángulo (regla 30).
3. Acequias, compuertas, pozos y shadufs: una sola herramienta con cuatro subherramientas y un plano compartido (regla 31).
4. Acequia: el jugador marca puntos y la herramienta los resuelve a caras, con sentido (arranque aguas arriba) e «invertir sentido» (regla 32).
5. Nivel del acuífero, lámina de la toma del shaduf y altura de elevación: **datos de hoy sin clase ni aviso** (reglas 29, 34 y 35).
6. Toma y descarga de un shaduf, 4-vecinas mientras obras hidráulicas no fije otra cosa (regla 35).
7. Banda de humedad lateral con los dos tipos de acequia (regla 36).
8. Forma libre de una zona = polígono (celdas con centro dentro), no pincel (regla 37).
9. Celdas inválidas de una zona: marcadas y parte no construible, sin recorte automático (regla 38).
10. Casillas y prioridad de una zona de explotación: en su panel, no en la herramienta (regla 40).
11. Herramienta de edificios muestra los contornos de las zonas urbanas al abrirse (regla 44; propuesta 2).
12. Demoler y continuar un edificio: desde su ficha (regla 46).
13. Zonas: sin «cancelar último plano confirmado»; la marca «en cola» solo con herramienta o capa de zonas (regla 42).
14. Cambiar el tipo de una zona urbana con trabajadores: «construible con aviso» con el efecto seguro (regla 38).
15. Desagüe de fondo válido con la solera bajo la coronación; `conducto_no_admitido` si el solver no lo admite (ADR S-7).

Huecos que dependen de otros documentos (en «Propuestas a especificaciones aprobadas»): separación toma–descarga del shaduf (obras hidráulicas), acciones nuevas en cámara y controles, contornos de zonas al abrir edificios (capas), aviso de columna bloqueada en la herramienta de terreno, y cambios menores de la base al aprobar la extensión.

Próximo paso: `/design-review` de la extensión por una sesión distinta; si no hay bloqueos, el usuario puede aprobarla y la principal propaga a la base, al mapa y a los README.

## Cierre de decisiones — 2026-11-30

El usuario acepta las **16 decisiones recomendadas** de la redacción inicial. Cada marcador pasa a «decisión del usuario, 2026-11-30» en `extension.md` y «Preguntas abiertas» queda vacía.

## Revisión — 2026-11-30 — Verdict: APPROVED

Sesión en paralelo `rev-trazado-ext`, `/design-review` en modo lean, sin especialistas (sesión distinta de la que escribió). Contrastada con la base (`especificacion.md`, reglas 1–9 y tabla de la regla 3), obras hidráulicas (F1, reglas 3–8, 10, 13, parámetros), riego (regla 9), hidrología (`alcance_humedad_lateral_m`), zonas (reglas 1–4, 15–17), edificios (reglas 3, 11, 12, F2) y obras (regla 7). Comprobados los 91 criterios: cada uno apunta a una regla existente; los ejemplos de acequias (CE-12 a CE-17: 10 caras, 0,006 m por cara, 0,300–0,354 m, 3,3 m³; 0,806 y 1,312 m; frontera 1,200/1,201 m) cuadran con F1 de obras hidráulicas. No hay bloqueos. Pilares: sin predicciones, marcas solo con la herramienta o la obra en curso y río avisado pero no prohibido se cumplen (la banda de humedad lateral es dato de hidrología, solo con la herramienta abierta, como pide obras en sus requisitos visuales).

Hallazgos (todos menores o de coherencia interna; corregidos en las rutas de esta sesión):

1. **[CORREGIDO]** Regla 35 contradecía su propio «unirlo a una acequia»: prohibía la descarga bajo «otra obra hidráulica», pero obras (regla 8) la pone en la celda de arranque de una acequia. Excepción explícita; CE-40 la prueba.
2. **[CORREGIDO]** `cara_ocupada` decía «otra obra hidráulica», lo que prohibía cruzar dos acequias (válido en CE-23 y en obras, caso 14). Pasa a «pozo o shaduf»; CE-24 ajustado.
3. **[CORREGIDO]** Faltaba en la regla 28 la acción de dibujar la forma de una zona (punto de polígono, rectángulo). Añadida.
4. **[CORREGIDO]** Regla 42 desactivaba «cancelar el último plano confirmado» también con el plano de zonas en cola, contra la base (reglas 6 y 8: en cola, lo retira). CE-62 ajustado.
5. **[CORREGIDO]** Regla 46: la frase sobre «Bloqueado» mezclaba Bloqueado con el rechazo al aplicarse. Aclarado: Bloqueado solo si el dueño lo declara; edificios no.
6. **[CORREGIDO]** `zona_vacia` extendida a subzonas sin respaldo de zonas (regla 4: reducir una subzona es de su dueño). Acotada a zonas.
7. **[CORREGIDO]** CE-09 y CE-26 decían «ningún aviso» cuando la nota `tramo_bajo_agua` puede aparecer con agua visible; precisado.
8. **[CORREGIDO]** CE-53, CE-69 y CE-70 usaban lados de 2,99 m, 12,01 m o áreas de 3 y 8 m² incompatibles con rectángulos alineados con la rejilla y con la celda de 2 m de los valores generales. Reescritos en celdas enteras y con celda de 1 m declarada como dato de prueba.
9. **[CORREGIDO]** CE-88: «100 ms» sin criterio de medición; alineado con CA-83 de la base (p95, máquina de referencia, fuera de la integración continua, → ADR).
10. **[CORREGIDO]** Parámetros usados y no listados: `nivel_pozo_seco_frac`, `m2_por_plaza`, `m2_por_plaza_vivienda`. Añadidos a «Se usan sin duplicarlos». Regla 40: «asignar a edificio» declarado gesto armado (CE-04 ya lo suponía); regla 35: rechazo explícito del segundo clic no vecino (CE-38 ya lo suponía).
11. **[PENDIENTE]** (no bloquea) `conducto_no_admitido` y la «solera sobre la coronación» dependen del ADR S-7 y de qué admita el solver; obras hidráulicas no define la segunda causa por sí misma (F1 la deja bajo la coronación salvo solera fijada por el jugador). Se confirma al cerrar S-7.
12. **[PENDIENTE]** (no bloquea) El tamaño de celda (2 m en obras hidráulicas, abierto en edificios F1) afecta a los números de CE-42 (36 m²) y de las acequias; si el ADR del terreno lo cambia, se reajustan.

Veredicto: **APPROVED** (solo quedan menores). El `estado` lo cambia la principal.

Propuestas a especificaciones aprobadas (las de la sección homónima de `extension.md`, con una ampliación en la 4): (1) base: dependencias, «dos herramientas», revalidación; (2) capas, regla 6: contornos de zonas urbanas con edificios; (3) terraformación y base: columna bloqueada por acequia; (4) obras hidráulicas: separación toma–descarga del shaduf, celda libre, **celda ocupada de un shaduf, toma en orilla y descarga en celda de arranque**, nombrar la extensión; (5) zonas: aviso del validador; (6) cámara y controles: acciones de la regla 28; (7) mapa y README.
