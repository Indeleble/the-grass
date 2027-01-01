# Revisiones — Obras hidráulicas

## Cambio admin (2026-12-29): desagüe de los extremos
Decisión del usuario (2026-12-29), con sus palabras: «una acequia desagua hacia cualquier agujero […] Será tarea del jugador allanar el terreno o lo que necesite». Modo admin; `estado` sin cambios.
- Regla 3: el extremo que toca terreno más bajo que la solera queda abierto, natural o excavado. Caso límite 2 precisado; 23 y 24 nuevos.
- No cambian la boca, la toma, F1, la ocupación ni el recorte del trazo.
- Pruebas: CA-58 a CA-61 nuevos. ADR-0020, nota de la misma fecha; historia 046.
- `[PREGUNTA]` abierta: qué cuenta como esquina.

## Cambio admin (2026-12-04): compuerta sobre conducto
Decisión del usuario (2026-12-03); nota posterior de ADR-0020. Modo admin; `estado` sin cambios.
- Regla 13: una compuerta en una cara de conducto está solo abierta o cerrada hasta medirla; en el MVP no se ofrece la posición media. Caso límite 19 nuevo; requisitos de interfaz ajustados.
- Pregunta abierta cerrada: no queda ninguna.
- Pruebas: CA-48 nuevo.

## Cambio admin (2026-12-03): compuerta GR
Decisión del usuario sobre S-7e (`docs/30-investigacion/spike-compuerta.md`) y S-7d; notas posteriores de ADR-0020. Modo admin; `estado` sin cambios.
- Regla 6 y F2: compuerta de fondo. «Ancho efectivo = ancho × apertura» pasa a «altura de la hoja = apertura × profundidad»; el ancho no cambia. `apertura_media` = 0,5 es la hoja a media altura (deja pasar 82–90 %).
- Parámetro nuevo `perdida_compuerta` = 2,7 (2,0–4,0). Se quita la validación del ancho mínimo de 0,05 m: la apertura ya no cambia el ancho.
- Pruebas: CA-11 reescrito; CA-47 nuevo (respuesta a media apertura dentro de la banda del orificio); CA-46 anota que S-7d cumple.
- Pregunta abierta nueva: compuerta en una cara de conducto (sin medir ni decidir).
- Pendiente: carga de estrés cumplida (TFx); S-7f (Courant al reabrir, depósito profundo), en curso.

## Cambio admin (2026-12-03): compuerta cerrada
ADR-0020 D1. Modo admin; `estado` sin cambios.
- Regla 6 y F2: «con 0, la cara no tiene canal» pasa a «no pasa agua por el canal; la cara sigue siendo de acequia». Nota de F2 ajustada.

## Cambio admin (2026-12-03): ADR-0020 y ADR-0021
Fuente: ADR-0020 (aprobado el 2026-12-03), «Migración» y «Decisión del usuario». De ADR-0021 nada afecta a obras. Modo admin; `estado` sin cambios.
- Reglas 2 y 3 y F1: «largo real dentro de su celda» pasa a parte igual `T/n` del largo del trazo; soleras intermedias, un solo trazo. Regla 4 y N4 ajustadas.
- Regla 13: conducto solo bajo muro de una celda y en cruce recto; al demoler el muro, canal abierto. Caso límite 18 cerrado.
- F2 sin cambio, con nota: pérdida local según la apertura, a medir (S-7e).
- Parámetros: `radio_curva_min_acequia_m` = 2 (2–50), `perdida_local_conducto` = 1,5 (1,0–2,8), `altura_conducto_m` = 0,5 (0,2–1).
- Pendiente de arquitectura y preguntas: radio cerrado; carga de estrés ≤ 10 % con 2.000 acequias (S-7d).
- Pruebas: CA-26 sin condicional, CA-39 (`T/n` ± 1 mm), CA-40 (rango); CA-42 a CA-46 nuevos.

## Aprobación (2026-11-30)
El usuario confirma N1 (la cara con acequia ocupa solo su celda baja) y aprueba la especificación y sus pruebas.

## Revisión — 2026-11-30 — Verdict: APPROVED (con correcciones aplicadas en borrador)

Modo: lean (primera revisión; la skill pide focal en un sistema núcleo, pero la sesión era sin especialistas por ahorro de tokens) · Tamaño: L · Especialistas: ninguno · Revisión independiente: sí · Bloqueos: 0 (3 errores de una sola lectura, corregidos) · Recomendaciones: 5 · Veredicto anterior resuelto: primera

Resumen: completa (todas las obligatorias), fórmulas verificadas con sus ejemplos y con valores de frontera, y conservación del agua correcta. Había tres errores de redacción en la tabla de estados y un caso de F3 sin proteger; corregidos. Queda un hueco real de ocupación de celdas (N1, recomendada aplicada) y varios pendientes técnicos del solver.

Completitud: 11/11 obligatorias (Resumen, Origen, Visión, Diseño, Fórmulas, Casos límite, Dependencias, Parámetros, Preguntas abiertas, pruebas.md, Requisitos visuales/interfaz y Referencias cruzadas). Dependencias: todas existen (hidrología, terraformación, obras, caminos, tiempo, riego, ADR-0001, agua-nucleo).

Decisiones del usuario (2026-11-30): obras 1–13 aceptadas todas; convertidas en el texto y «Preguntas abiertas» vaciada.

Hallazgos:
- [CORREGIDO] Estados: «Pozo Con agua → Seco» decía V/V_max ≥ umbral (invertido); «Acequia Operativa → Demolida» tenía como condición «tramos terminados»; las dos filas del shaduf tenían las condiciones cruzadas.
- [CORREGIDO] F3: `mín(X_tramo, V+ΣP−D)` podía ser negativo; ahora `máx(0, …)`. Pozo seco se evalúa por el estado con histéresis, no por el umbral crudo (CA-31, CA-32).
- [CORREGIDO] F3: el ejemplo usaba «k = 0,01» y «k ≈ 6,09» (dos k distintas); renombrado `k_descarga`. Comprobado: 80 × 6,09 = 487; 80/300 = 27 %.
- [CORREGIDO] Regla 8: la extracción y el aporte del shaduf figuraban «en la misma celda»; ahora toma y descarga, mismo sistema, saldo cerrado en el acto (W11).
- [CORREGIDO] Frontera por ancho: el tramo 1–2 m no tenía dueño; ahora «acequia ≤ 1 m (D7) o zanja de celda».
- [CORREGIDO] Regla 4: «regla de destino del material» no existe con ese nombre; apunta al acopio de terraformación.
- [RECOMENDADO, aplicado, N1] Regla 3: «una celda con una cara de acequia» no decía cuál de las dos celdas de la cara se ocupa; si fueran las dos, con la separación útil de riego (≈ 4 m) un campo regado quedaría sin superficie. Aplicada: ocupa la de menor cota para sembrar y edificar; ambas bloquean su columna (CA-33).
- [RECOMENDADO] F4: con los valores por defecto el término de trabajo solo manda por encima de 3,67 m, fuera de `altura_max_shaduf_m` = 2,5; el cubo manda siempre. Fórmula correcta (ejemplo 9,2·10⁻⁴ m³/s, 3,3 m³/h, 10,8 m³/día verificado); calibrar P/η/Q_cubo en el soak. Añadidas fronteras (CA-29, CA-30).
- [RECOMENDADO] Reloj de la extracción al acuífero: hidrología aplica las extracciones «al empezar el paso siguiente» y F3 las aplica en el paso diario del acuífero; el ADR debe fijar cuál manda. Ya en Pendiente de arquitectura.
- [RECOMENDADO] Conducto bajo muro (regla 13): depende del solver (S-7); CA-26 «si el solver lo admite» queda condicionada.
- [RECOMENDADO] Notación: `profundidad_acequia` (F1) frente a `profundidad_acequia_m` (parámetros); L en F1 figura «data/» pero es el tamaño de celda (constante del mapa). Unificar al crear `data/`.

Cruces: ADR-0001 D7 y agua-nucleo §6/§8 coherentes (canal de cara, `ChannelEdits` en la fase 1). Hidrología reglas 12 y 15, F5 y W11 coherentes salvo el término de extracción de F5 (propuesta). Terraformación: acopio, reglas 9–11 y 14, y obras reglas 7 y 10 existen. Tiempo observable: actividad × k y tasa lenta por día natural coherentes (CA-22).

### Propuestas a documentos aprobados (para aplicar en admin)
1. `docs/10-sistemas/agua/hidrologia/especificacion.md`, F5, línea «Sin extracciones: los pozos están aplazados a `agua/obras-hidraulicas` (regla 12; decisión del usuario W9 a, 2026-11-25), que especificará cómo y con qué reloj retiran agua de V.» → «Extracciones de pozos (`agua/obras-hidraulicas`, F3): `V ← V + ΣP − D − mín(X_tramo, máx(0, V + ΣP − D))` en el paso diario; `X_tramo` es la suma de lo servido a los pozos del tramo en orden de identificador.»
2. Hidrología, regla 12 (Extracción) y su Interacción/Dependencias: sustituir «hasta entonces el acuífero no atiende extracciones» por «el acuífero atiende las extracciones de pozos en el paso diario, con el reparto por identificador de pozo (`agua/obras-hidraulicas`, regla 7)»; indicar que las extracciones a lámina siguen en la fase 2 del paso.
3. Hidrología, F5 y Variables: añadir `X_tramo` (m³, calculado, `agua/obras-hidraulicas` F3) y un criterio de aceptación en su `pruebas.md` equivalente a CA-15 y CA-32 de obras.
4. `mundo/terraformacion`, Restricciones (regla 11): añadir «una celda con pozo o shaduf, o la celda baja de una cara con acequia, no admite siembra ni edificio; las dos celdas de una cara con acequia no admiten cambio de columna mientras la acequia exista (`agua/obras-hidraulicas`, regla 3)». Sin cambio de contrato: ya existía la orden «no cambiar la columna».
5. `docs/20-arquitectura/agua-nucleo.md` §8 (`ChannelEdits`) y §6: anotar el conducto bajo muro (cara con canal bajo una celda más alta) como caso a decidir en S-7.
6. `produccion/zonas`: la celda ocupada por obra hidráulica cuenta como celda ocupada, igual que edificio o pila (regla de «celdas bajo edificios y pilas»): añadir «o por una obra hidráulica».

Huellas (git hash-object):
- docs/10-sistemas/agua/obras-hidraulicas/especificacion.md: 0d683c4a6857ad1d15f3657442452f7e3eb859d0
- docs/10-sistemas/agua/obras-hidraulicas/pruebas.md: 2d2a9ac2be502b86cfe11bced608b1040add6069
- docs/10-sistemas/agua/hidrologia/especificacion.md: 90e32d718c886c2fb5a8dd54ba2f91f9429909d1
- .claude/skills/design-review/SKILL.md: 2309d98c9c53d4c085aa81026d1efbbf3315c78b

## Cambio admin (2026-12-03): acequias con trazado libre
Decisiones del usuario (2026-12-03). Modo admin; `estado` sin cambios.
- Reglas 1–4 y F1: curva libre como la de caminos; cadena 4-conexa de caras con el largo real del trazo por cara (L pasa a L_i, calculado); obra visible sobre la curva; enlace en diagonal apagado. Detalle: ADR-0020 / S-7c.
- Parámetro nuevo `radio_curva_min_acequia_m` por tipo; valor y rango `[PREGUNTA: lo fija el spike S-7c]`.
- Casos límite 14 precisado y 18 nuevo; «esquina en diagonal» pasa a «trazado libre, S-7c y ADR-0020».
- `pruebas.md`: CA-03 precisado; nuevos CA-39 a CA-41. La regla 5 no cambia.

## Cambio admin (2026-11-30): revisión cruzada
N2 y N3 (y la marca de la regla 3 y de la regla 8, antes `[PREGUNTA: aplicada la recomendada]`) pasan a «decisión del usuario, 2026-11-30» y desaparecen de las preguntas abiertas. Sin cambio de reglas ni de `pruebas.md`. La entrada siguiente conserva su texto original.

## Cambio admin (2026-11-30): propuestas de panel, pantallas, extensión y opciones

Aplicada la propuesta 4 de la extensión de trazado, con tres decisiones **recomendadas aplicadas** (`[PREGUNTA]`, N2 y N3 en «Preguntas abiertas»):
1. Regla 8: separación máxima toma–descarga = parámetro `separacion_max_toma_descarga_celdas` (1, 4-vecinas); la toma no tiene que ser de orilla.
2. Regla 3: pozo y shaduf piden celda libre; la compuerta no ocupa celda propia; del shaduf queda ocupada la celda de descarga; la descarga en la celda de arranque de una acequia no choca con la ocupación.
3. La extensión de trazado queda nombrada como la herramienta de esta especificación.
Criterios nuevos CA-36, CA-37 y CA-38.
