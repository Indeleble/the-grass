---
titulo: Registro de revisiones — Almacenamiento
sistema: logistica/almacenamiento
estado: borrador
fecha: 2026-11-27
relacionados: [./especificacion.md, ./pruebas.md]
---

# Registro de revisiones — Almacenamiento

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
