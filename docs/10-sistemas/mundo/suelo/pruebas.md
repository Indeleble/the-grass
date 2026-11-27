---
titulo: Pruebas — Suelo
sistema: mundo/suelo
estado: borrador
fecha: 2026-11-27
relacionados:
  - ./especificacion.md
  - docs/10-sistemas/agua/hidrologia/pruebas.md
  - docs/10-sistemas/mundo/terraformacion/pruebas.md
---

# Pruebas — Suelo

Los nombres entre comillas invertidas son parámetros de `data/` (ver la especificación). Los valores de los ejemplos son los iniciales propuestos. Las 13 preguntas de la especificación están resueltas (usuario, 2026-11-27, opción recomendada); los criterios que citan «pregunta abierta» se leen como «decidida». Tolerancia numérica: 1e-6 salvo que se diga otra. Cuando se habla de «un día de juego», `factor_calendario` es 1 salvo que se indique.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak |
|----|--------------------------------|--------------------------------------|-----------------------------------|
| CA-01a | GIVEN un sitio con 1 m de limo con suelo (MO 0,8; pH 7,5) y `espesor_capa_m` 1 WHEN se calcula la salud THEN S = 20 | Regla 6; F2 | automático |
| CA-01b | GIVEN MO 3 y pH 8,5 WHEN se calcula la salud THEN S = 50 | F2 (pH sobre la franja) | automático |
| CA-01c | GIVEN MO = 0, o MO ≥ `mo_optima_pct` con pH en la franja WHEN se calcula la salud THEN S = 0 en el primero y S = 100 en el segundo; ni `mo_optima_pct` ni más MO la suben por encima de 100 | F2; casos límite (MO = 0 y MO alta) | automático |
| CA-01d | GIVEN un pH igual a `ph_limite_min`, `ph_limite_max`, `ph_optimo_min` y `ph_optimo_max` WHEN se calcula f_ph THEN 0, 0, 1 y 1 | F2 (fronteras) | automático |
| CA-02a | GIVEN un sitio con 1 m de tierra con suelo sobre grava sin suelo y `espesor_capa_m` 1 WHEN se calcula la capa fértil THEN es verdadera | Regla 5; F1 | automático |
| CA-02b | GIVEN el mismo sitio tras excavar 0,3 m WHEN se recalcula (paso diario siguiente) THEN no tiene capa fértil, S = 0, y los 0,3 m excavados llevan sus `mo_pct` y `ph` al acopio | Reglas 5 y 9; casos límite (excavar la capa fértil) | automático |
| CA-02c | GIVEN un sitio con 0,7 m de suelo y 0,3 m de relleno sin suelo encima WHEN se recalcula THEN no tiene capa fértil y sus estratos conservan MO y pH | Regla 5; casos límite (relleno sin suelo la entierra) | automático |
| CA-02d | GIVEN un sitio con 0,7 m de tierra con suelo WHEN se rellena 0,3 m más con tierra con suelo THEN tiene capa fértil en el paso diario siguiente | Regla 5 | automático |
| CA-02e | GIVEN un sitio de roca (el sustrato de `tipo` = `roca`) WHEN se calcula cualquier cosa de suelo THEN no hay `MO` ni `pH`, S = 0 y se rechaza una enmienda sin cambios | Regla 1; casos límite (roca) | automático |
| CA-03a | GIVEN la capa activa de 1 m con 0,6 m (MO 2; pH 7,5) y 0,4 m (MO 1; pH 8) con suelo WHEN se leen `MO` y `pH` THEN MO = 1,6 y pH = 7,7 | Regla 4; F1 | automático |
| CA-04a | GIVEN un sitio con MO 2, cob 0,5, H 50, aporte 0,0015, `mo_max_pct` 12 y `factor_calendario` 1 WHEN pasa un día THEN MO' = 2,00065 | F3 (típico) | automático |
| CA-04b | GIVEN el mismo sitio con cob 0 y aporte 0 WHEN pasa un día THEN MO' = 1,9992 (solo mineralización con `k_desnudo`) | F3; Parámetros (`k_desnudo`) | automático |
| CA-04c | GIVEN H = 0 y aporte 0 WHEN pasa un día THEN MO no baja | F3; casos límite (H = 0) | automático |
| CA-04d | GIVEN MO = `mo_max_pct` y aporte > 0 WHEN pasa un día THEN MO nunca supera `mo_max_pct` | F3; casos límite (tope) | automático |
| CA-04e | GIVEN MO = 0 y aporte negativo WHEN pasa un día THEN MO' = 0 (`clamp`) | F3; casos límite (aporte negativo) | automático |
| CA-04f | GIVEN el mismo sitio con `factor_calendario` 6,0875 WHEN pasa un día de juego THEN MO' difiere del balance continuo (referencia convergida, mitad de subpaso) menos de `tolerancia_balance_frac` × máx(|total de referencia|, piso absoluto), con el piso que fije el ADR | F3; regla 7 (tasa lenta); invariante de `partida/tiempo`, regla 4 | automático |
| CA-04g | GIVEN dos sitios iguales con aporte 0,0015 % por día natural (el primero con cob 1 y el segundo con cob 0 y aporte 0) y 40 años de juego con H = 40 WHEN termina THEN el primero ronda el equilibrio de F3 (≈ 5,3 %) y el segundo tiende a 0 | F3 (equilibrio); pilar 1 | soak |
| CA-04h | GIVEN el mismo estado y orden de comandos WHEN se repite la simulación con la misma semilla a velocidad ×1 y ×8 THEN el hash de MO, pH y salud es idéntico | Regla 14 | automático |
| CA-04i | GIVEN vegetación publica 0,5 kg por día natural en una celda de 16 m², `espesor_capa_m` 1 y `densidad_suelo_kg_m3` 1300 WHEN suelo convierte el aporte THEN aporte = 0,0024038 % por día natural; con el mismo aporte en kg y celda de 32 m², la mitad; con aporte −0,5 kg, el mismo valor negativo | Regla 7; F3 (conversión); contrato S2 (regla 15) | automático |
| CA-04j | GIVEN un aporte de vegetación en un sitio sin tierra con suelo en su capa activa, o con agua visible WHEN corre el paso de suelo THEN MO no cambia, no hay deuda y no se crea capa fértil | Regla 7; casos límite (aporte sin suelo o con agua) | automático |
| CA-04k | GIVEN dos aportes iguales en kg (uno de hojarasca y otro de una fijadora con `factor_aporte_fijadora` 2) WHEN corre el paso THEN el segundo sube MO el doble; suelo no lee ninguna presencia de fijadoras | Regla 7 (fijadoras); contrato S3; pregunta 2 | automático |
| CA-04l | GIVEN un sitio de ladera desnuda con pendiente alta y lluvia fuerte WHEN pasan 10 años de juego THEN su MO solo baja por mineralización (F3): ningún término de erosión lo cambia, y MO total del valle no se redistribuye por la lluvia | Regla 12 (sin erosión en el MVP); pregunta 4 | automático |
| CA-04m | GIVEN la misma partida con temperatura local alta y baja en el mismo sitio, con la misma H y cobertura WHEN pasan 365 días THEN MO es idéntica (la mineralización no lee temperatura) | Regla 12; pregunta 8 | automático |
| CA-05a | GIVEN un sitio con agua visible (Con agua o Inundado) WHEN pasan varios días THEN MO y pH no cambian y, al dejar de haber agua, MO sigue desde su valor (no hay deuda) | Regla 7; casos límite (agua visible) | automático |
| CA-05b | GIVEN un sitio con agua visible WHEN llega un comando de enmienda THEN se rechaza sin consumir nada | Regla 8; casos límite | automático |
| CA-06a | GIVEN compost (`efecto_mo_pct` 0,6, `dosis_ref` 0,25) en 10 m² con MO 1 WHEN se aplican 1,25 unidades THEN `cantidad_aplicada` = 1,25, MO' = 1,275 y salud 31,875 | F4 (típico) | automático |
| CA-06b | GIVEN el mismo sitio y `dosis_max_frac` 2 WHEN se piden 20 unidades THEN se aplican 5 y las otras 15 no se consumen: siguen en el almacén o en la carga | F4; regla 8; pilar 3 | automático |
| CA-06c | GIVEN MO = `mo_max_pct` WHEN se aplica compost THEN MO no sube y la `cantidad_aplicada` informada es la del tope de dosis (no se rechaza el comando) | F4; casos límite (MO en el tope) | automático |
| CA-06d | GIVEN ceniza (`efecto_ph` +0,3) sobre un suelo con pH 7,9 WHEN se aplican dosis repetidas hasta pH 9,5 THEN S llega a 0 y no se emite ningún aviso | F4; F2; casos límite (exceso de ceniza); regla 13 | automático |
| CA-06e | GIVEN dos enmiendas y un cambio de columna en el mismo sitio y paso WHEN llegan en cualquier orden THEN el resultado es el mismo (clave canónica: columna antes que enmiendas) | Casos límite (eventos simultáneos); regla 8 | automático |
| CA-06f | GIVEN una enmienda con `efecto_mo_pct` = 0,6 WHEN se aplica en un suelo con 2 capas con suelo THEN el cambio de MO es el mismo en puntos en cada estrato con suelo de la capa activa | F4 (reparto) | automático |
| CA-07a | GIVEN ceniza que dejó pH 8,1 sobre `ph_base` 7,8 y `k_retorno_ph` 0,002 WHEN pasan 100 días naturales THEN pH = 8,05 | F5 | automático |
| CA-07b | GIVEN `k_retorno_ph` = 0 WHEN pasan 1.000 días THEN el pH no cambia | F5 (extremo) | automático |
| CA-07c | GIVEN `factor_calendario` 1 y 9,13 WHEN pasan 365 días naturales THEN el pH acaba igual (solución exacta, sin oscilar) | F5; regla 10 | automático |
| CA-08a | GIVEN 30 m³ de tierra con suelo (MO 2; pH 7,5) y 10 m³ (MO 1; pH 8) en el mismo almacén WHEN se juntan THEN el lote es de 40 m³ con MO 1,75 y pH 7,625 | Regla 3; recursos, F1 | automático |
| CA-08b | GIVEN una excavación y un relleno con la misma tierra con suelo WHEN termina THEN la suma de volumen × `mo_pct` es la misma antes y después (conservación; tolerancia 1e-6) | Regla 9; pilar 3 | automático |
| CA-08c | GIVEN la llanura excavada hasta el fondo y rellenada con tierra sin suelo WHEN se mide THEN el sitio sin suelo no tiene capa fértil, y el sitio de donde salió la tierra con suelo quedó más pobre (su capa fértil depende de lo que queda) | Regla 9; casos límite | automático |
| CA-09a | GIVEN un mod con un sustrato de `tipo` = `tierra` sin `ph_base` WHEN arranca THEN la validación lo rechaza con un mensaje que nombra el sustrato y la propiedad | Casos límite (mod sin propiedades); Parámetros | automático |
| CA-09b | GIVEN `ph_optimo_min` > `ph_optimo_max`, o `mo_optima_pct` > `mo_max_pct` o `dosis_ref` ≤ 0 WHEN arranca THEN se rechaza con el nombre del parámetro | Parámetros (validación) | automático |
| CA-09c | GIVEN un recurso con etiqueta `enmienda` sin ficha WHEN arranca THEN la validación avisa de la etiqueta sin ficha y el recurso no es aplicable | Casos límite (mod sin ficha) | automático |
| CA-09d | GIVEN un sustrato de `tipo` = `roca` solo con propiedades hidráulicas WHEN arranca THEN la validación lo acepta | Regla 2; Parámetros | automático |
| CA-10a | GIVEN las propiedades hidráulicas de suelo y la hidrología con los valores adoptados WHEN se compara con los de la tabla de Parámetros de hidrología THEN son idénticas para los cinco sustratos | Regla 2; regla 11; interacción con hidrología | automático |
| CA-10b | GIVEN un sitio con humedad H cerrada por hidrología en la fase 3 WHEN corre el paso de suelo THEN usa esa H (la del cierre de hoy) y el aporte de vegetación del cierre de ayer | Estados (orden del paso); regla 7 | automático |
| CA-10c | GIVEN la vegetación publica un aporte distinto cada día WHEN corre el paso de suelo del día d THEN usa el del día d − 1 y la vegetación lee la salud del día d (no hay ciclo dentro del paso) | Estados (orden del paso) | automático |
| CA-10d | GIVEN el ciclo hidrología → suelo → vegetación → cultivos WHEN se ejecuta el paso diario THEN el orden de la fase 3 coincide con el declarado en `partida/tiempo` y suelo lee la H de hidrología del mismo paso | Estados; pregunta 9 (decidida; declarar en `partida/tiempo` es propagación) | automático |
| CA-10e | GIVEN suelo publica la salud 0–100 de hoy WHEN corre el paso de vegetación del mismo día THEN lee esa salud como su fertilidad (el valor de hoy, no el de ayer); y lee `MO` y `pH` en bruto sin tolerancias de pH por especie | Regla 15 (S1, S5, S6) | automático |
| CA-10f | GIVEN vegetación entrega entera la herbácea de una celda terraformada (S4) WHEN corre el paso de suelo del día siguiente THEN el aporte entra en esa celda si conserva tierra con suelo, y no viaja con la tierra | Regla 15 (S4) | automático |
| CA-10g | GIVEN las propiedades hidráulicas por sustrato, con `humedad_campo_pct` 50 en los cinco WHEN hidrología F3 las lee por sustrato THEN el resultado es idéntico al de la versión con valor global | Regla 2; pregunta 12 | automático |
| CA-10h | GIVEN un montón de ceniza sin recoger sobre tierra con suelo WHEN `procesos-y-subproductos` aún no fija la tasa THEN el suelo bajo él no cambia (provisional); con una tasa de prueba, aplica la ficha `ceniza` de forma lenta y su efecto sobre MO y pH coincide con F4 a esa tasa | Regla 8 (montón pasivo; pregunta 7); contrato provisional con procesos | automático |
| CA-10i | GIVEN dos lotes de tierra con suelo con pH 7,0 y 8,0 a partes iguales WHEN se mezclan THEN el pH es 7,5 (media aritmética aceptada, pregunta 5) y la tierra lleva exactamente dos atributos continuos, `mo_pct` y `ph` | Regla 3; F1; pregunta 5 | automático |
| CA-11a | GIVEN un erial inicial de limo (MO 0,8), sin vegetación ni enmiendas WHEN pasan 10 años de juego THEN su salud nunca supera 20 (el erial no se repara solo) | F3; pilar 1; pregunta 11 (calibración decidida; los valores se fijan con este soak) | soak |
| CA-11b | GIVEN el mismo sitio con cob 0,5 sostenida, el aporte de vegetación del soak y compost (recurso provisional de `procesos-y-subproductos`; en el MVP solo hay ceniza) cada 2 años WHEN pasan 10 años de juego THEN su salud supera 70 | F3, F4; pilar 1; pregunta 11 (decidida) | soak |
| CA-11c | GIVEN un valle entero simulado con semilla fija WHEN corre el soak de 20 años de juego THEN no hay NaN, MO queda en [0, `mo_max_pct`] y pH en [`ph_min`, `ph_max`] en todos los sitios, sin deriva del coste por paso | Casos límite (rangos); regla 14 | soak |
| CA-12a | GIVEN un sitio con la señal de MO baja, media y alta WHEN se toma una captura THEN las tres se distinguen por el tono y por la textura (polvo frente a grumos) sin depender solo del color | Requisitos visuales | captura |
| CA-12b | GIVEN un sitio sin capa fértil WHEN se toma una captura THEN se ve el sustrato de debajo sin mezcla de tierra oscura | Requisitos visuales | captura |
| CA-12c | GIVEN la capa de suelo activa WHEN el cursor pasa sobre un sitio THEN se ven MO, pH, salud, humedad, capa fértil y sustrato como valores, no solo en color | Requisitos de interfaz | captura |
| CA-12d | GIVEN cualquier estado del suelo WHEN se juega THEN no se emite ningún aviso de suelo (ni de agotamiento ni de lo que podría pasar) | Regla 13; principio transversal | automático |
