---
titulo: Registro de revisiones — Almacenamiento
sistema: logistica/almacenamiento
estado: borrador
fecha: 2026-11-27
relacionados: [./especificacion.md, ./pruebas.md]
---

## Cambio admin (2026-11-30): restos de la revisión cruzada
Sesión adm-rc-restos. **D-A5 no aplicado:** el informe recomendaba subir el límite por defecto de `residuos_vegetales`, pero el usuario decidió el 2026-11-30 (procesos, pregunta 11; regla 5 y CA-67 de este sistema) que el límite por defecto sigue en 0 y lo sube el jugador. No hay base numérica de recolección que justifique otro valor y no se pisa una decisión del usuario; se deja para la principal (ver informe de sesión). Sin cambios en la especificación. `estado` sin cambios.

## Cambio admin (2026-11-30): revisión cruzada
Fuente: `docs/10-sistemas/revision-cruzada-2026-11-30.md`. `estado` sin cambios.
- **C-B5:** regla 12 aclara que hueco 0 = nada entra y el exceso de un almacenamiento En retirada sí sale.
- **C-A6:** regla 3 ya no es «provisional»: confirmada por transporte (regla 5, demanda 2).
- **C-A10:** regla 13 aclara que «más cercano» es línea recta como criterio de elección; el coste de camino lo paga el transporte. Sin criterio nuevo; no se cambia el criterio de la regla 4 (coste de camino ya vigente en `logistica/transporte`). «Portador» y «transportista» siguen como sinónimos de uso; unificar términos en el glosario queda para la principal.
- Pruebas: CA-14 amplía la comprobación de salida del exceso.

## Cambio admin (2026-11-30): pila del campamento = dos pila_exterior
Decisión del usuario. Nota de escala corregida: leña y madera del campamento (~104 m³ aparentes, ~70 m²) van en una `pila_exterior`, y la comida en otra `pila_exterior`; la `pila_de_material` es solo para piedra y tierra. `estado` sin cambios.

# Registro de revisiones — Almacenamiento

## Cambio admin (2026-11-30): propagación de procesos y subproductos
Fuente: `produccion/procesos-y-subproductos`, propuesta 2. `estado: aprobado` se mantiene. Regla 2: `pila_exterior` admite `serrin` y `compost`. Regla 5: aviso del límite 0 de `residuos_vegetales` (lo sube el jugador; decisión del usuario). Tabla de flujos de la Economía y «Contenido en `data/`» al día; sin cambio de código. Parámetros nuevos: factor de apilado de `serrin` (1,3) y `compost` (1,2). `[PREGUNTA: aplicada la recomendada — factores de apilado propuestos por esta sesión, porque la validación los exige]`. Pruebas: CA-66 y CA-67.

## Cambio admin (2026-11-30): propagación de cultivos/transporte
Fuente: `logistica/transporte` (regla 1 y revisiones, aprobada). `estado: aprobado` se mantiene. La frontera con transporte deja de ser propuesta: confirmada con los 8 ajustes (listados tras la tabla de frontera); desaparecen los «provisional» sobre tierra y piedra sueltas y sobre «En tránsito → Suelta». Sin cambio de reglas propias.

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
Fuente: `partida/tiempo/propuesta-tiempo-observable.md`. `estado: aprobado` se mantiene. Sin cambio de reglas ni de capacidades (geometría): nota de escala en Parámetros (carga por viaje × k, sitio apartado y montones de entrega × k, preparación a ritmo k, y lo que ocupan las existencias de arranque × k: comida 8,2 m³ aparentes, campamento ~104 m³ aparentes, pila de ~70 m²).

## Cambio aprobado por el usuario (2026-11-27): modelo de zonas urbanas, explotación y trabajadores
Aplicado por la sesión auxiliar de la principal (modo admin); `estado: aprobado` se mantiene. **Regla 4:** local o general se mide en la **zona urbana** y las zonas de explotación que la solapan no cuentan; lo que producen los trabajadores de una zona urbana nace donde se produce y su destino es un local de esa zona urbana (una zona de explotación no tiene almacén). Sin cambios en `pruebas.md`: sus criterios hablan de zona urbana sin decirlo y los nuevos de zonas (CA-52, CA-66) cubren el caso.

## Cambio aprobado por el usuario (2026-11-29): tipo `pila_de_material`
Aplicado por la sesión auxiliar de la principal (modo admin) a propuesta de `produccion/mineria` (aprobada ese día). Regla 2: segundo tipo del MVP, `pila_de_material` (exterior; admite `piedra` y `tierra`, límites por recurso y sustrato); regla 3: lo extraído nace como montón y transporte lo lleva a la pila con hueco; Parámetros: `volumen_apilado_m3_por_unidad` de `piedra` (1,5) y `tierra` (1,2) y `altura_pila_m` del tipo nuevo. Sin cambios en `pruebas.md` (anotado en el informe de propagación).

## Redacción — 2026-11-27 — sin revisión todavía
Sesión: almacenamiento (rama `sesion/almacenamiento`) · Skill: /design-system logistica/almacenamiento · Redacta: economy-designer · Estado de la especificación: borrador.
Resumen: primera redacción. Define el almacenamiento como sitio de recursos (pila exterior en el MVP: madera, leña y residuo vegetal), su capacidad en volumen aparente con el factor de apilado, el límite por recurso (0 = filtro), la prioridad con una regla de flujo de menos a más, el exceso, el sitio apartado para lo que llega, el estado con agua, la retirada y el destino de lo que dejan las plantas retiradas por una obra. Propone la frontera con `logistica/transporte` y un contrato provisional con `produccion/zonas`. Deja 7 preguntas abiertas.

Decisiones previas que aplica (no se reabren):
- Usuario, 2026-11-26 (segunda revisión de recursos): en el MVP, almacenamiento guarda madera, leña y residuo vegetal, para que la leña llegue al calor mínimo de `colonos/necesidades`.
- Usuario, 2026-11-26 (tercera revisión de recursos, decisiones 5, 9 y 11): prioridad o filtro por recurso para que el residuo vegetal no desplace a la leña; el factor de apilado de la leña y la madera es de este subsistema; el destino de un deterioro en tránsito es de `logistica/transporte`.
- `produccion/recursos-y-materiales` y `mundo/terraformacion` (aprobadas): el acopio solo guarda materiales de obra; lo que se manda en tránsito a un almacenamiento llega a uno; un montón suelto no se reserva; lo que deja una planta retirada va «adonde decida `logistica/almacenamiento`».
- `logistica/transporte` y `colonos/transporte` son subsistemas distintos (usuario, 2026-11-26).

Propuestas principales (P), para mirar en la revisión:
- Un solo mecanismo de filtro: límite 0 (regla 5). Prioridad por almacenamiento, no por recurso (regla 6).
- Regla de flujo estrictamente ascendente; el exceso va a cualquier prioridad (reglas 6 y 9).
- Sitio apartado al salir una carga; bajar un límite no lo cancela; retirar sí (regla 10).
- Lo que guarda un almacenamiento En retirada sigue siendo reservable (regla 12).
- Local y general: misma mecánica; solo cambian dónde nace lo de su zona y la prioridad por defecto (regla 4).
- Factores de apilado y altura de pila: estimaciones sin fuente (Parámetros).
- Sin avisos propios (Requisitos de interfaz).

Preguntas abiertas (ver la especificación):
1. Residuo vegetal por defecto: límite 0 (recomendada), admitido sin límite o con un límite por defecto.
2. ¿Corta el paso un almacenamiento? No, como un montón (recomendada), o sí, como un acopio.
3. Destino de lo que dejan las plantas retiradas y los montones de una huella: el más cercano entre celda libre y almacenamiento con hueco (recomendada), siempre celda libre, o siempre almacenamiento.
4. Obra que pisa un almacenamiento: construible con tramo de vaciado (recomendada) o no construible.
5. Prioridad por defecto: local baja y general normal (recomendada) o todas normal.
6. Preparación: obra por m² sin material (recomendada) o gratis.
7. Tierra y piedra sueltas: al acopio por transporte (recomendada) o la pila exterior admite piedra.

Propagaciones que haría falta pedir a la sesión principal (documentos aprobados), según se decidan las preguntas:
- `produccion/recursos-y-materiales`, regla 9: la celda libre excluye también las celdas de almacenamiento; la excepción de las plantas retiradas pasa a citar la regla 13 de aquí.
- `mundo/terraformacion`, reglas 3, 5 y 13: obra que pisa un almacenamiento (tramo de vaciado) si se elige 4a; destino de las plantas retiradas y de los montones de la huella según la pregunta 3; el acopio no se coloca sobre un almacenamiento.
- `logistica/caminos`, regla 8 y trazado: solo si se elige 2b; obra de camino que pisa un almacenamiento si se elige 4a.

Huellas: no se calcularon (la redacción se hizo sin shell); las tomará la primera /design-review.

## Primera /design-review (lean) — 2026-11-27 — APPROVED
Sesión: almacenamiento-rev1 (rama `sesion/almacenamiento-rev1`) · Skill: /design-review `--review lean`, sin ventana, sin especialistas lanzados (la lectura la hizo la propia sesión: síntesis de creative-director y lente de systems-designer/qa-tester) · Estado de la especificación: borrador (sin cambio; lo decide el usuario).
**Veredicto: APPROVED.** Sin bloqueos de diseño. Quedan 4 decisiones menores para el usuario (abajo), que conviene cerrar antes de crear historias.

Comprobado:
- Fórmulas con los valores de los ejemplos: F1 (150 y 60), F2 (90 y 110), F3 (30, 10, 40, 26,7, 20), F4 (20 y 5 ofrecidos, exc_cap 30 = 15 m³ de leña o 20 de madera) y Parámetros (75/100/37,5 m³; 16,7 y 214 m³; 5 h por 100 m²) son correctos. CA-03 a CA-05, CA-11 y CA-13 cuadran con ellas.
- Encaje con lo aprobado: recursos (reglas 6c, 7, 8, 9, 10, 11), terraformación (reglas 3.1, 5, 13, 14; `histeresis_bajo_agua_m`, `horas_preparar_acopio` = 8 h) y caminos (regla 8: la pila no corta el paso; obras que pisan) ya recogen lo de aquí. Las tres propagaciones están aplicadas.
- Preguntas: ninguna `[PREGUNTA]` abierta; las 7 constan como resueltas. Valores sin fuente marcados como provisionales (no bloquean).

Correcciones aplicadas (una sola lectura):
1. F1: A(s) excluía solo las celdas en retirada, pero la regla 12 dice que las celdas añadidas por una ampliación suman capacidad al terminar su preparación. A(s) las excluye también; rango de A y de V_cap, de > 0 a ≥ 0.
2. F2 (rango) y CA-30: decían que V_ocup puede pasar de V_cap «con una llegada ya apartada»; el sitio apartado ya cuenta en V_ocup, así que su llegada no lo cambia. Solo pasa por una reducción.
3. Estados: faltaban Activo→Activo más grande (ampliación), y desde «Activo con celdas en retirada», pasar a En retirada (retirar o reducir hasta quitar todas las celdas) y a Con agua.
4. Referencias a propagaciones ya hechas (marcas de la cabecera, «¿Lo lista?» de Dependencias, bloque de propagaciones en Preguntas abiertas, notas de CA-24 y CA-41), actualizadas a «aplicadas».
5. Pruebas: añadidos CA-36 (ampliar), CA-37 (reducir hasta quitar todas las celdas) y CA-38 (delimitar sobre un montón con agua), que cubrían reglas y casos límite sin criterio.

Decisiones pendientes para el usuario (la sesión principal las presenta):
1. **Pila sobre un camino.** Caminos (caso límite, «se deja una pila sobre un camino») la da por posible; la regla 8 de aquí y CA-21 la prohíben. (a) Recomendada: permitirla, como un acopio o un montón (decisión 2026-11-25): se quita «un camino» de la regla 8 y de CA-21 y caminos no cambia. (b) Mantener la prohibición y corregir esa línea de caminos con `/propagate-design-change`.
2. **CA-01 y CA-31 frente a la validación.** La validación solo rechaza v_ap < 1 (y altura fuera de rango), pero CA-31 rechaza «justo fuera» de los rangos seguros de v_ap y de horas, y CA-01 acepta v_ap = 1,0, fuera del rango de la leña (1,4). (a) Recomendada: los rangos seguros son guía de balance; la validación rechaza solo los límites duros (altura 0,5–3,0, v_ap ≥ 1, horas ≥ 0) y CA-31 se reduce a esos. (b) Validar también los rangos seguros y cambiar CA-01.
3. **Contigüidad.** La regla 1 pide celdas contiguas, pero reducir y el vaciado de una obra pueden partir el almacenamiento. (a) Recomendada: la contigüidad se exige solo al delimitar o ampliar; después puede quedar en trozos que siguen siendo un solo almacenamiento. (b) Prohibir reducir o pisar si lo parte. (c) Que cada trozo sea un almacenamiento nuevo, con límites y prioridad heredados.
4. **Preparación con agua.** Terraformación dice que un acopio con agua no se prepara; aquí falta qué hace un almacenamiento En preparación cuando le llega el agua. (a) Recomendada: la preparación se pausa mientras está Con agua y el estado de antes es En preparación. (b) La preparación sigue, porque despejar a mano no depende del agua.

Propuestas para la principal (documentos aprobados, no tocados):
- `produccion/recursos-y-materiales`, regla 8 («En el MVP solo lo hace el acopio que pisa una obra»): añadir el almacenamiento pisado (su regla 14); regla 9 («No hay montón en una celda con acopio»): añadir las celdas de almacenamiento; el párrafo de plantas retiradas aún dice «Propuesta a terraformación», ya aplicada.
- Índices: la cuenta de criterios de pruebas.md pasa de 35 a 38 propios (CA-36 a CA-38). Sin cambios en mapa ni memoria salvo anotar el veredicto.

Huellas: no se calcularon.

## Decisiones del usuario aplicadas — 2026-11-27
Sesión: aplicar-sve (rama `sesion/aplicar-sve`) · Estado de la especificación: borrador (sin cambio).
Resumen: el usuario eligió la opción recomendada en las siete preguntas. Ninguna cambia una regla ya escrita (la redacción las tenía como propuesta); se quitan las marcas de pregunta y propuesta en el texto, y las preguntas pasan a «Resuelta (usuario, 2026-11-27)», con su número, porque otros documentos las citan.
- 1: residuo vegetal con límite por defecto 0 en `pila_exterior`.
- 2: el almacenamiento no corta el paso, ni vacío ni lleno; no se toca `logistica/caminos` por esto.
- 3: lo que dejan las plantas retiradas y los montones de la huella va al más cercano entre la celda libre y un almacenamiento con hueco; empate, el almacenamiento.
- 4: una obra que pisa un almacenamiento es construible, con tramo de vaciado.
- 5: prioridad por defecto, local baja y general normal.
- 6: preparar un almacenamiento es una obra por m² sin material.
- 7: la pila no admite tierra ni piedra sueltas; las lleva transporte al acopio (provisional: propuesta a transporte y terraformación).
Pruebas: se quitan las dependencias de pregunta de CA-07, CA-08, CA-22, CA-41, CA-42 y CA-47 y se añaden CA-32 (tierra y piedra), CA-33 (paso), CA-34 (residuo vegetal) y CA-35 (prioridades por defecto).
Sigue provisional: todo lo que depende de `produccion/zonas`, `logistica/transporte` y `construccion/obras` (sin especificación). Propagaciones para la principal: las de la lista anterior, ya sin condicional (recursos regla 9; terraformación reglas 3, 5, 13 y la de obras que pisan; caminos solo para obras que pisan). No cambia ningún `estado`.

## Decisiones del usuario aplicadas — 2026-11-27 (tras la primera revisión)
Sesión: aplicar-rev1 (rama `sesion/aplicar-rev1`) · Estado de la especificación: borrador (sin cambio).
Resumen: el usuario eligió la opción recomendada en las cuatro decisiones pendientes de la primera `/design-review`. Se numeran 8 a 11 en «Preguntas abiertas» como «Resuelta (usuario, 2026-11-27, tras la primera revisión)».
- 8: pila sobre un camino permitida, como un acopio o un montón. Se quita «un camino» de la regla 8 y de CA-21; caminos no cambia.
- 9: los rangos seguros son guía de balance; la validación rechaza solo los límites duros (altura 0,5–3,0, v_ap ≥ 1, horas ≥ 0). Se ajustan CA-01 y CA-31 y el párrafo de validación de Parámetros.
- 10: la contigüidad se exige solo al delimitar o ampliar (regla 1 y casos límite). Nuevo CA-39.
- 11: la preparación se pausa mientras está Con agua (regla 11, Estados y casos límite). Nuevo CA-38b.
Propagaciones para la principal (documentos aprobados, no tocados): las tres de `produccion/recursos-y-materiales` anotadas en la primera revisión (regla 8, regla 9 y el párrafo «Propuesta a terraformación»). La cuenta de criterios propios pasa de 38 a 40 (CA-38b y CA-39). Nada más en índices.
Huellas: no se calcularon.

## Aprobación del usuario — 2026-11-27 (tras la primera revisión)
- La revisión ligera dio APPROVED y sus cuatro decisiones están aplicadas. El usuario aprueba la especificación (estado: aprobado). Su `pruebas.md` sigue en borrador, como en las demás aprobadas.
- Siguen provisionales: el contrato con `produccion/zonas` y la frontera con `logistica/transporte`, que confirmarán sus especificaciones; los factores de apilado y la altura de pila (estimaciones sin fuente); el residuo vegetal guardado sigue sin sumidero en el MVP. La ficha y la edición de límites y prioridad son del ux-designer.
- Desde aquí, cualquier cambio pasa por `/propagate-design-change` y se aplica en modo admin.

## Cambio aprobado por el usuario (2026-11-27)
Sesión principal en modo admin, consecuencia de las decisiones del usuario («recomendadas en todas») sobre los borradores de `produccion/zonas`, `construccion/obras` y `colonos/necesidades`. Sin /design-review; el estado sigue siendo aprobado.
- El contrato con `produccion/zonas` deja de ser provisional: zonas lo confirma. Cuenta todo lo colocado para local o general (un edificio desde que se coloca, aunque esté en obra). «Mientras no exista zonas» queda solo como modo de validación.
- El enlace a `construccion/obras` sustituye a «sin especificación» (tablas de interacción y dependencias).
- `pila_exterior` admite `comida` (decisión N4 de `colonos/necesidades`, límite sin tope por defecto), para que la comida se pueda guardar y reservar en el MVP.
- Por qué: las tres especificaciones nuevas confirmaban o necesitaban estos puntos.
- Sigue provisional: la frontera con `logistica/transporte`.

## Cambio aprobado por el usuario (2026-11-27), pruebas de la propagación de zonas, obras y necesidades
Sesión principal en modo admin, decisión del usuario del 2026-11-27. La especificación no cambia.
- pruebas.md: CA-64 (la comida entra y se reserva en `pila_exterior`; la ceniza no se guarda).

## Cambio aprobado por el usuario (2026-11-27), contigüidad y enlaces
Sesión principal en modo admin, decisión del usuario («recomendadas en todas»). Sin /design-review; el estado sigue siendo aprobado.
- Regla 1: contigüidad de 4 vecinos (celdas que comparten lado), como `produccion/zonas` D4.
- «Contrato provisional con `produccion/zonas`» pasa a «contrato confirmado» donde seguía (regla 1, regla 8, marcas).
- `colonos/necesidades` pasa de «sin especificación» a enlace (tabla de interacción).

## Cambio aprobado por el usuario (2026-11-29): marca de local del campamento
Sesión auxiliar de la principal en modo admin (M30 de minería). El estado sigue siendo aprobado.
- **Regla 4:** una pila de material (o cualquier almacenamiento terminado) puede marcarse como local del campamento; no cambia admisión, límites ni prioridad.
- pruebas.md: CA-65.
