---
titulo: Revisiones — Inicio y fin de la partida
sistema: partida/inicio-y-fin
estado: borrador
fecha: 2026-11-29
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Inicio y fin de la partida

## Cambio admin (2026-12-03): guardado y choques del manifiesto
- Propagación de `partida/guardado` (aprobada el 2026-12-03), propuesta 3. Decisiones del usuario; `estado` sin cambios.
- Caso 13 y requisitos de interfaz: «Guardar y crear» y «Guardar y salir»; la confirmación no aparece con la partida sin cambios (guardado, regla 17). Dependencia con guardado cerrada (regla 13, estados, dependencias).
- Pruebas: CA-37 actualizado. Sin criterios nuevos.

## Cambio admin (2026-11-30): avisos de la revisión cruzada b
Sesión adm-rc-avisos. `plazas_campamento` = 12 confirmado por el usuario el 2026-11-30: el `[PREGUNTA: aplicada la recomendada …]` de la regla 5 pasa a «decisión del usuario» y se quita de «Preguntas abiertas». `estado` sin cambios.

## Cambio admin (2026-11-30): restos de la revisión cruzada
Sesión adm-rc-restos. **E-A10 / pregunta 20 de ciclo de vida** (decisión del usuario, 2026-11-30): nuevo parámetro `plazas_campamento` = 12 (provisional hasta el soak; sin más base numérica que los 12 fundadores y `aforo_inicial_campamento`), plazas de refugio distintas del aforo de trabajo; regla 5, Parámetros, validación, dependencias y pregunta abierta 1 (`[PREGUNTA: aplicada la recomendada]`; alternativa 16). **C-A5:** la interacción con `colonos/transporte` pasa a decir que este sistema emite el comando de colocación de cada fundador (regla 1 de transporte). Pruebas: CA-39, CA-40, CA-41. `estado` sin cambios.

## Cambio admin (2026-11-30): revisión cruzada
Hallazgos aplicados: **E-B2** (decisión del usuario, opción a): `data/` en unidades naturales y k una sola vez al crear la existencia; regla 7, F1 (con ejemplo 540 → 3.287 y consumo 1,5 natural), Parámetros y Resumen corregidos; CA-14, CA-16 reescritos. **C-A5** (recomendada): dependencia y interacción con `colonos/transporte`. **D-A8** y **PA-23** en `pantallas.md` y `pruebas-pantallas.md` (resolución 1280×720; el rango 4–8 km entra con la versión completa). `estado` sin cambios.

## Cambio admin (2026-11-30): pila del campamento = dos pila_exterior
Decisión del usuario. Regla 6 y CA-34: leña y madera en una `pila_exterior` (70 celdas, 7 × 10) y comida en otra `pila_exterior` contigua de 6 celdas (3.287 kg × 0,0025 = 8,2 m³ aparentes, 5,48 m² a 1,5 m); la `pila_de_material` queda solo para piedra y tierra. Cerrada la `[PREGUNTA]` del tipo de pila; abierta la de las 6 celdas (recomendada aplicada). `estado` sin cambios.

## Cambio admin (2026-11-30): suelo y colocación de la pila del campamento
`estado: aprobado` se mantiene. Regla 6: la pila de leña y madera con los límites × k (24,4 y 36,5 m³) ocupa 103,55 m³ aparentes (leña 2,0, madera 1,5, `altura_pila_m` 1,5) = 69,03 m², reservados como 70 celdas (7 × 10) contiguas al punto de inicio. Corrección: esas pilas son `pila_exterior` (la `pila_de_material` solo admite piedra y tierra, almacenamiento regla 2); el 1,5 / 1,2 del encargo eran los factores de madera y tierra, no de leña. CA-17 y CA-34 ajustados; de paso CA-16 pasa de 1,0 y 7 m³ a 6,09 y ~42,6 m³ (× k). `[PREGUNTA: aplicada la recomendada — 70 m² contiguos al punto de inicio; tipo pila_exterior]`. Para la principal: `produccion/recoleccion` y `colonos/necesidades` pueden seguir nombrando `pila_de_material` para leña y madera.

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
Fuente: `partida/tiempo/propuesta-tiempo-observable.md`. `estado: aprobado` se mantiene. Existencias de arranque × k (6,0875): comida 540 → 3.287 kg (F1 con consumo 9,13 kg por colono y día de juego; primer día de hambre sigue en el 31), leña de la pila 1 → 6,09 m³, límites de la pila del campamento 4,0 → 24,4 m³ de leña y 6,0 → 36,5 m³ de madera; leña en pie de generación ~42,6 m³ y nopalera 974. CA-14, CA-17 y CA-34 recalculados. Sin umbrales de fin por día de juego que cambiar.

## Aprobación (2026-11-30)
El usuario acepta la recomendada de la última pregunta (días vividos = contador de días de la fecha, día entero en curso) y aprueba la especificación y sus pruebas.

## Revisión 1 (2026-11-29, lean, núcleo pequeño, sin especialistas)
Veredicto: **APROBABLE** (solo menores, aplicados). Decisión de aprobar: del usuario.

Comprobado: completitud de secciones, coherencia interna (reglas, estados, casos, pruebas), fórmulas con valores de frontera (F1 540/45/2.250 kg; F2 16/31/45, 30 edades, media 30,5; caso 6 ≈ 1/4096), un solo dueño de parámetros (los de otros sistemas solo se referencian), arquitectura (azar de la semilla propuesta solo en `Game`) y pilares (sin avisos ni predicciones).

Decisiones del usuario aplicadas (2026-11-29): las 7 recomendadas quedan cerradas en el texto (edades, sin forzar gestantes, después de la extinción, resumen, extinción definitiva con hijo en el mismo paso, silencio final, pilas del campamento).

Correcciones aplicadas:
1. Regla 4: «los pasos 4 y 5 usan azar» → solo el paso 5 (el campamento no sortea).
2. Pruebas: faltaban criterios para la comida en `pila_exterior` y leña en `pila_de_material` (CA-34), las opciones «nueva partida» y «salir al menú» (CA-35) y el registro de mods en el guardado (CA-36).
3. Regla 12: «días de juego vividos» era ambiguo con el primer día parcial → fijado con la recomendada y marcado `[PREGUNTA]`.

Pendiente menor (no bloquea):
- La comida «hasta el final del día 30» (F1, regla 7) supone consumo por día completo; con el primer día parcial (0,75) el hambre puede empezar a primera hora del día 31, no al inicio. Confirmar con necesidades al calibrar CA-15 en el soak.
- Las cifras de CA-20 (≥ 828 kg) vienen de recolección tabla (d); revisar si recolección cambia.
- Aclaración a ciclo de vida (caso 8: muertes antes que nacimientos, sin crear el hijo) ya propuesta; la sesión admin debe confirmarla al propagar.
- Sin ficheros `data/` aún: los 4 parámetros propios tendrán su esquema al implementar.

## Cambio admin (2026-11-30): propuestas de panel, pantallas, extensión y opciones

Aplicadas las propuestas de `pantallas.md` (1 a 5) y de `opciones-y-mods` (7), sin cambiar `estado`:
1. Regla 12: «nacidos» no cuenta a los fundadores; «fallecidos» sí (fundadores + nacidos − fallecidos = 0). Prueba nueva CA-38.
2. Caso 13: la confirmación se extiende a «Nueva partida» (una sola vez, al pulsar «Crear») y a «Salir al menú» desde Terminada, salvo partida guardada. Prueba nueva CA-37 y requisito de interfaz ajustado.
3. Regla 11 y CA-28: «seguir observando» deja el tiempo En pausa hasta que el jugador lo reanude.
4. Regla 11: en modo observando no hay herramientas que modifiquen el mundo.
5. «Requisitos de interfaz» apunta a `pantallas.md`; «repetirla» = sortear otra semilla (regla 2).
6. `pantallas.md` (aprobado, misma carpeta): la línea de aplazados ya no ofrece mods en la creación; se gestionan en el menú principal (opciones-y-mods, regla 16). El resto de `pantallas.md` ya no ofrecía mods.

## Cambio admin (2026-11-30): propagación de ADR-0002/0005 y C3
Sesión admin sin ventana. Las dos `[PREGUNTA: aplicada la recomendada …]` de la pila de leña y madera (70 m²) y de la pila de comida (6 celdas) pasan a «decisión del usuario, 2026-11-30» (el usuario aceptó todas las recomendadas de esa revisión). Sin cambio de `estado`.
