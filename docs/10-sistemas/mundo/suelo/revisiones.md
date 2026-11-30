---
titulo: Revisiones — Suelo
sistema: mundo/suelo
estado: borrador
fecha: 2026-11-27
relacionados:
  - docs/10-sistemas/mundo/suelo/especificacion.md
  - docs/10-sistemas/mundo/suelo/pruebas.md
---

# Revisiones — Suelo

## Cambio admin (2026-11-30): restos de la revisión cruzada
Sesión adm-rc-restos. Confirmación del usuario (2026-11-30): quién aplica las enmiendas en el MVP (tarea `abonar` de la zona `cultivo`, compost y ceniza desde la pila local, `horas_abonar_m2` = 0,02 provisional) pasa de `[PREGUNTA: aplicada la recomendada]` a decisión del usuario; cerrada en Preguntas abiertas. `estado` sin cambios.

## Cambio admin (2026-11-30): revisión cruzada
**D-A4/E-A7**: la regla 8 y la dependencia con procesos dicen quién aplica las enmiendas (tarea `abonar` de la zona `cultivo`; recomendada marcada en Preguntas abiertas). La tasa del montón pasivo sigue sin existir en el MVP (aclarado). Sin criterios nuevos en `pruebas.md` (CA-L15 de cultivos cubre la tarea; CA-13a/13b cubren la ficha).

## Cambio admin (2026-11-30): propagación de procesos y subproductos
Fuente: `produccion/procesos-y-subproductos`, propuesta 6. El `estado` no se toca (la propuesta lo daba por borrador; el documento figura `aprobado`). Ficha del `compost` actualizada: recurso del MVP con etiqueta `enmienda`, nace como montón junto a la compostera y se aplica desde un almacenamiento, con el esquema de la `ceniza`; valores (0,6 / 0 / 0,25 por m²) sin cambio. Pruebas: CA-13a y CA-13b. `[PREGUNTA: aplicada la recomendada — los valores de la ficha se mantienen; la tasa pasiva de un montón de compost sigue sin fijar]`.

## Redacción inicial — 2026-11-27 (sesión en paralelo «suelo»)

Primera versión de la especificación y de `pruebas.md`, en borrador, con 13 `[PREGUNTA]` abiertas. Todavía no hay `/design-review` independiente: se hace en una sesión nueva.

Se redactó en un solo paso, a petición del usuario («en borrador y con [PREGUNTA] para lo que no esté decidido»), y no sección a sección con aprobación como describe la skill `/design-system`. Por eso las decisiones de diseño son propuestas del autor, no elecciones del usuario, y están en las preguntas abiertas.

### Contexto respetado (no se reabrió)
- Hidrología (aprobada): la humedad la fija hidrología y suelo la lee. Suelo adopta con los mismos valores las propiedades hidráulicas por sustrato que hidrología tenía como provisionales.
- Vegetación publica cobertura y aporte de materia orgánica; suelo y clima solo leen la cobertura (ciclo 3). La lectura lleva un día de retraso.
- Generación da el catálogo de sustratos con `tipo`; suelo usa la marca de suelo de la columna y no el nombre.
- R-05: materia orgánica y pH, además de la humedad; humedad y evapotranspiración por paso diario (fase 3).
- Principios del usuario: el agua no es una entidad, la única limitación es la física, el mundo puede sorprender, sin avisos de lo que podría pasar (la regla 13 prohíbe los avisos de suelo).

### Revisión de pilares (autorrevisión del autor): CONCERNS
- **Pilar 1** (`Reglas 7, 11`; `F3`): sirve (estado local, sin indicador global; la vegetación y el desnudo cambian el suelo). Preocupación: el ejemplo del pilar «talar la ladera aumenta la erosión justo debajo» no tiene soporte en el MVP porque hidrología no erosiona; solo se cubre el empobrecimiento por mineralización (pregunta 4).
- **Pilar 2** (`Reglas 8, 13`): sirve; el jugador pone causas (plantar, cubrir, enmendar); no hay acción «fertilizar el mapa». Las enmiendas las aplican los colonos y su política es de zonas y agricultura.
- **Pilar 3** (`Reglas 8, 9; F4`): sirve; la materia orgánica total se conserva al mover tierra, y lo no aplicado de una enmienda no se consume. Preocupación menor: la mineralización «pierde» materia orgánica sin destino visible; se acepta porque su consecuencia es la salud y el rendimiento (pregunta 11 para calibrar).
- **Principio transversal** (`Requisitos visuales`): el suelo se lee en el tono y la textura; no hay avisos. La señal sin color es la textura.
- **Anti-pilares:** sin indicadores globales (la salud es por sitio; la zona es una consulta, D3); la tecnología no cierra el balance de suelo (D34): una enmienda sube la materia orgánica con un tope y la salud con tope, y el exceso de ceniza la baja.

### Cobertura de borradores
Propuesta de estado para `trazabilidad-borradores.md` (el índice lo actualiza la sesión principal):

| Borrador | Sección | Estado propuesto | Detalle |
|---|---|---|---|
| agriculture.md | Gestión del Suelo | parcial | Enmiendas: incluido (regla 8, F4, fichas; los números de «salud» se convirtieron a materia orgánica). Rotación, monocultivo y barbecho: aplazado a `agricultura/cultivos` (publican su aporte, regla 7) |
| agriculture.md | Ganadería Regenerativa | aplazado | Estiércol como enmienda: incluido (fichas). Compactación por pastoreo, −3 y +3–5 de salud, y la humedad que baja: aplazado a `agricultura/ganaderia` (regla 12; pregunta 3) |
| ecology.md | 3. Humedad del Suelo (0–100) | incluido | Dato de hidrología que suelo lee y publica (reglas 7 y 11). Los tramos y sus efectos son de vegetación y cultivos (aplazado) |
| ecology.md | 4. Salud del Suelo (0–100) | incluido | F2 (derivada de materia orgánica y pH). Los tramos de efecto en rendimiento y reforestación: aplazado a cultivos y vegetación. Los factores que dañan y recuperan: por el aporte de F3 y las enmiendas (calibración, pregunta 11) |
| ecology.md | Plantas Especiales: Fijadoras de Nitrógeno | aplazado | Actúan por un aporte mayor de materia orgánica de vegetación (pregunta 2); la especie es de vegetación |
| ecology.md | Compostaje | parcial | Fichas de compost, humus, estiércol y ceniza: incluido (F4). El proceso y la vermicultura: `produccion/procesos-y-subproductos` |
| water.md | Agua → Humedad → Bioma → Vegetación | parcial | Humedad: incluido. Bioma: aplazado (pregunta 13); viabilidad: vegetación |
| water.md | Efectos sobre la Ecología | aplazado | Los efectos sobre infiltración y evaporación son de hidrología (aprobada) y vegetación; sin cambio en suelo (regla 11) |
| zone-system.md | Ejemplo de red: del serrín al compost | parcial | La aplicación del compost al campo: incluido (regla 8); el resto de la red: procesos |
| zone-system.md | Ciclos ecológicos | aplazado | Compost y humus como recursos: procesos; suelo define su efecto |
| lore.md | 6.2. Procesos fundamentales | parcial | Suelo: composición (sustrato), materia orgánica, fertilidad (salud), humedad y retención (hidráulica): incluido. Erosión y compactación: aplazado (regla 12). Actividad biológica: aplazada |
| lore.md | 12.3. Criterios de aceptación del diseño ecológico | pendiente | Se comprueban con el soak al implementar (CA-11) |

Ningún punto de los borradores asignados se omite en silencio.

### Propagaciones propuestas (para la sesión principal; no se editó nada aprobado)
- `agua/hidrologia` (aprobada): sus propiedades «provisional, de suelo» pasan a «de suelo»; `humedad_campo_pct` pasa a ser por sustrato (o se queda global; pregunta 12).
- `produccion/recursos-y-materiales` (aprobada): su «atributo `suelo`» pasa a dos atributos continuos, `mo_pct` y `ph`, con el rango de suelo (pregunta 5); añade la etiqueta `enmienda` a `ceniza`.
- `mundo/terraformacion` (aprobada): su regla 6 cita «propiedades que define suelo»; ahora son `mo_pct` y `ph`.
- `mundo/clima` (aprobada): su Dependencias da a suelo como consumidor fuerte de temperatura, viento y humedad locales; el MVP de suelo no lee nada de clima (pregunta 8).
- `partida/tiempo` (aprobado): declarar el orden hidrología → suelo → vegetación en la fase 3 (pregunta 9).
- `docs/10-sistemas/mundo/suelo/README.md`, `mapa-de-sistemas.md`, `trazabilidad-borradores.md`, `requisitos-tecnicos.md` y los índices de `docs/`: los regenera la sesión principal.

## Decisiones del usuario aplicadas — 2026-11-27
Sesión: aplicar-sve (rama `sesion/aplicar-sve`) · Estado de la especificación: borrador (sin cambio).
Resumen: el usuario eligió la opción recomendada en las 13 preguntas. Todas pasan a «Resuelta (usuario, 2026-11-27)», con su número, porque otros documentos las citan.
- **Cambios de contenido:**
  - Regla 15 nueva, el contrato con vegetación (S1 a S6): suelo publica la salud 0–100 que vegetación lee como fertilidad; el aporte de materia orgánica es en **kg por celda y día natural** (unidad de vegetación) y suelo lo convierte a `mo_pct` con la masa de la capa activa (F3, parámetro nuevo `densidad_suelo_kg_m3` = 1300, valor técnico propuesto); las fijadoras actúan por más aporte, sin lectura de presencia; la herbácea de una celda terraformada entra como aporte de la celda; el orden de la fase 3 es hidrología → suelo → vegetación → cultivos. Sustituye al contrato provisional `aporte_mo_pct_dia` × cobertura.
  - Pregunta 4: sin erosión en el MVP; el ejemplo del pilar 1 «talar la ladera sube la erosión» queda sin soporte en el MVP y sigue siendo deseable más adelante (regla 12).
  - Pregunta 7: un montón de ceniza o de residuo vegetal aplica su enmienda de forma pasiva y lenta con la misma ficha; la tasa es de procesos (provisional) (regla 8).
  - Pregunta 12: `humedad_campo_pct` por sustrato (50 en todos), propiedades hidráulicas adoptadas de hidrología.
  - Pregunta 5: dos atributos continuos; la etiqueta `enmienda` es de la ceniza en el MVP.
  - Caso límite nuevo: aporte en un sitio sin suelo o con agua visible, no se aplica (simplificación declarada).
- **Sin cambio de regla** (la redacción ya recogía la recomendada): preguntas 1, 2, 3, 6, 8, 9, 10, 11 y 13.
- **Pruebas:** nuevos CA-04i a CA-04m, CA-10e a CA-10i; CA-10d y CA-11a ajustados a «decidida».
- **Provisional:** montón pasivo y unidades de los recursos de enmienda que aún no existen (procesos-y-subproductos); contrato con vegetación hasta que vegetación se apruebe.
- **Aviso de calibración (no es decisión nueva):** con la hojarasca y las biomasas propuestas por vegetación, el aporte sale muy por debajo del objetivo de la pregunta 11 (erial a fértil en unos 10 años). Se calibra con el soak; ver Preguntas nuevas del informe.
- Propagaciones para la principal: las listadas arriba, ya sin condicional (hidrología: `humedad_campo_pct` por sustrato; recursos: dos atributos y etiqueta `enmienda` a `ceniza`; terraformación regla 6; clima: sin lectura; tiempo: orden de la fase 3 con cultivos).

## Primera /design-review (lean) — 2026-11-27 (sesión en paralelo «suelo-rev1»)
Veredicto: **APPROVED** (el `estado:` no cambia; lo decide el usuario). Revisión ligera por decisión del usuario: sin especialistas, lectura directa del revisor contra las especificaciones aprobadas.

**Comprobado y correcto:**
- Fórmulas con los valores de los ejemplos: F2 (20 y 50), F3 (subida 0,00125, pérdida 0,0006, neto +0,00065; +0,0040 por día de juego; 0,24 por año; sin cobertura 0,0008; conversión del aporte 0,0024038), F4 (frac 0,5; MO' 1,275; salud 31,875; tope de 5 unidades), F5 (8,05 y 7,87), F1 (1,6 y 7,7) y las medias de CA-08a e CA-10i. La calibración de F4 (10–20, 20–30, 12–15, 4–6 y 5 puntos de salud) sale con 0,04 de MO por punto.
- Encaje con las aprobadas: propiedades hidráulicas idénticas a la tabla de hidrología (CA-10a); `H_campo` ponderado por sustrato; `espesor_capa_m` y regla 6 de terraformación; atributos `mo_pct` y `ph` y etiqueta `enmienda` en recursos; clima sin lectura de suelo; orden de la fase 3 en tiempo; contrato S1–S6 idéntico en vegetación (kg por celda y día natural, fertilidad = salud).
- `pruebas.md` cubre las reglas 1 a 15, F1 a F5 y los casos límite con criterios comprobables.

**Correcciones aplicadas (una sola lectura):**
1. F3, «Equilibrio de referencia»: con cob = 1 el equilibrio no es ≈ 7 %, sino ≈ 5,3 % con el aporte del ejemplo (0,0015); el de cob = 0,5 es 4,1 %. Se añaden los supuestos y la cuenta. (Con ningún aporte único salían a la vez 4 y 7.)
2. CA-04g: se fija el aporte (0,0015) y el resultado ≈ 5,3 %; el segundo sitio, con aporte 0.
3. F3, variable `días_naturales`: el rango 1,01–9,13 no cubría el primer día parcial de `partida/tiempo` (hasta 0,59); pasa a 0,59–9,13.
4. CA-11b: indica que el compost es provisional (procesos; en el MVP solo hay ceniza), que el aporte es el del soak, y cita la pregunta 11 como decidida (decía «abierta»).

**Hallazgos que exigen elegir (en el informe de la sesión):** `dosis_ref` de la ceniza sin fijar (único recurso de enmienda del MVP); reparto del aporte de F3 cuando la capa activa tiene suelo solo en parte; rango de `aporte` incoherente con el de `aporte_kg_dia`.

**Observaciones menores, sin acción:** CA-04a y CA-07c usan `factor_calendario` 1, fuera del rango real (1,01–9,13); vale como test unitario. Los valores de especie, factores de apilado y parámetros de suelo son provisionales y marcados como tales: no bloquean (calibración por soak).

## Decisiones del usuario aplicadas — 2026-11-27 (tras la primera revisión)
Sesión: aplicar-rev1 (rama `sesion/aplicar-rev1`) · Estado de la especificación: borrador (sin cambio).
Resumen: el usuario eligió la opción recomendada en las tres decisiones de la revisión de suelo y en las que la revisión de vegetación (decisiones 2a y 4a) trasladó a suelo. Entran como preguntas 14 a 19 de «Preguntas abiertas».
- **14 (suelo, decisión 2):** el aporte se convierte con la masa de los estratos con suelo de la capa activa (`e_suelo`), de modo que los kg se conservan. F3 y CA-04i.
- **15 (vegetación, decisión 4a):** el contrato S2 publica **kg por celda y paso, el total**; suelo no lo multiplica por días. F3, regla 7, regla 15, tablas de interacción y CA-04n.
- **16 (vegetación, decisión 2a):** `k_mineralizacion` 0,0004 → 0,00005 (rango 0–0,0005) y `factor_aporte_fijadora` con rango 1–10 y valor 3 (en vegetación); contrato S2b y criterio conjunto de soak CA-11d. Ejemplos de F3 recalculados (neto +0,001175; pérdida desnuda 0,0001; equilibrios 3,1 % con cob 1 y 2,3 % con cob 0,5; 40 años: 1,55 %). CA-04a, CA-04b y CA-04g recalculados.
- **18 (suelo, decisión 1):** `dosis_ref` de la `ceniza` = 0,25 por m² provisional. CA-06g.
- **19 (suelo, decisión 3):** el rango de `aporte_paso` (%) queda como derivado (−0,01–0,05 % por paso) y el de kg baja a −2–10 por celda y paso.
- **[PREGUNTA 17] nueva:** con el aporte realista el erial tarda décadas en ser fértil con vegetación sola; el objetivo de la pregunta 11 (unos 10 años) solo se alcanza con enmiendas. Tres opciones en la especificación; no se elige.
Pruebas: CA-04a, CA-04b, CA-04g, CA-04i y CA-04k ajustados; nuevos CA-04n, CA-06g y CA-11d; cabecera de pruebas.md al día.
Propagaciones para la principal (no tocadas): ninguna a documentos aprobados. Vegetación (borrador) comparte el contrato y se actualiza en esta misma sesión. Memoria: anotar la pregunta 17 abierta.

## Decisiones del usuario aplicadas — 2026-11-27 (preguntas tras la primera revisión)
Sesión: principal, modo admin · Estado de la especificación: borrador (sin cambio).
- **17 (ritmo de recuperación), opción (a):** se mantiene el aporte realista. El objetivo de pasar de erial a fértil en unos 10 años solo vale con enmiendas; con vegetación sola tarda décadas (≈ 1,55 % de MO a los 40 años). Consecuencia: en el MVP la única enmienda es la ceniza, así que el suelo mejora despacio hasta que lleguen el compost y los procesos. Cerrada como «Resuelta (usuario, 2026-11-27)»; ajustados la cita de F3 y las notas de pruebas.md (CA-11d). CA-11a y CA-11b no cambian.
- Preguntas abiertas de suelo: 0.

## Segunda /design-review (lean, comprobación ligera) — 2026-11-27 (sesión en paralelo «suelo-rev2»)
Veredicto: **APPROVED** (el `estado:` no cambia; lo decide el usuario). Comprobación ligera por decisión del usuario: sin especialistas, lectura directa contra la revisión anterior, la especificación de vegetación y las aprobadas. Sin hallazgos nuevos ni bloqueos.

**Comprobado y correcto:**
- Las tres decisiones de la primera revisión (preguntas 14, 18 y 19) y las trasladadas desde vegetación (15 y 16) están aplicadas en las reglas 7 y 15, F3, F4, Parámetros y `pruebas.md` (CA-04i, CA-04n, CA-06g, CA-11d). La pregunta 17 (opción a) está recogida en F3, en las preguntas y en CA-11a, CA-11b, CA-11d y la cabecera de `pruebas.md`. Preguntas abiertas: 0.
- Cifras recalculadas a mano, todas cuadran: conversión del aporte (0,0015 %; 0,0024038 %; 0,0048 % con `e_suelo` 0,5), ejemplo de F3 (+0,001175; pérdida desnuda 0,0001, 0,036 al año), equilibrios (3,1 % con cob 1 y 2,3 % con cob 0,5, salud 78 y 57), constante de tiempo ≈ 100 años, 1,55 % a los 40 años (salud ≈ 39) y 0,45 % del sitio desnudo, F4 (1,275; 1,0917; pH 7,65), F2 (20 y 50), calibración de fichas (compost 15, humus 25, estiércol 13,75, ceniza 5 puntos de salud), derivación de los rangos de `aporte_paso` (−0,01–0,05 %) desde −2–10 kg en 16 m², y la salud inicial por sustrato (2,5 / 7,5 / 20 / 25) que cita vegetación.
- Coherencia con vegetación: S1 a S6 idénticos en ambos lados (kg por celda y paso, el total; sin multiplicar por días; fertilidad = salud; fijadoras por `factor_aporte_fijadora`; orden de la fase 3; CA-11d ↔ CA-60 conjunto). Con las aprobadas (hidrología, terraformación, generación, recursos, clima, tiempo): sin contradicción nueva.

**Para la principal (propuesta; no es de suelo):** en `ecologia/vegetacion/especificacion.md`, la decisión 6b (línea 699) todavía dice «kg por celda y día natural»; la sustituye la 25 (kg por celda y paso, el total). Conviene añadir en esa línea «sustituida por la 25». No afecta a la lógica ni a las fórmulas.

**Observaciones menores, sin acción:** el rango de `aporte_kg_paso` admite negativos (cultivos y ganado) aunque vegetación solo publica ≥ 0; es coherente, porque lo negativo llegará de cultivos. Los valores provisionales (fichas de enmienda, `dosis_ref` de la ceniza, densidad, `k_*`) se calibran con el soak y no bloquean.

## Aprobación del usuario — 2026-11-27 (tras la comprobación ligera)
- La comprobación ligera dio APPROVED (sin bloqueos ni preguntas abiertas). El usuario aprueba la especificación (estado: aprobado). Su `pruebas.md` sigue en borrador, como en las demás aprobadas.
- Queda para el soak: la calibración de los valores provisionales, junto con vegetación (CA-11d ↔ CA-60). Sin erosión en el MVP: el ejemplo del pilar 1 «talar la ladera sube la erosión» sigue siendo deseable más adelante.
- Desde aquí, cualquier cambio pasa por `/propagate-design-change` y se aplica en modo admin.
