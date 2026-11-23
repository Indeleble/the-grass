# Impacto del cambio de diseño: cámara y controles

Origen: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (commit `28a365b`, alineación con terraformación y caminos) · Fecha: 2026-11-23 · Modo: propuesta sobre un documento aprobado (`docs/10-sistemas/interfaz/camara-y-controles/especificacion.md`, `estado: aprobado`, sin cambios desde `9d7ad72`)

## Resumen del cambio
Herramientas de trazado crea tres acciones que cámara no conoce y cambia dos:
- subherramienta **Pasarela** (cuarta de la herramienta de caminos; regla 10 de herramientas);
- **Reunir con…** (Editar, con un nodo suelto seleccionado; regla 15);
- **Consultar un sitio** (sin herramienta; regla 16);
- **V** recorre tres tipos (camino, vado, pasarela) y en Editar cambia el tipo del tramo seleccionado;
- **Material de los muros**: opción de Trazar, solo como botón en pantalla.

## Alcance revisado
No existen `docs/20-arquitectura/`, ADRs, requisitos técnicos, `data/` ni historias que dependan de cámara. Afectados: la propia especificación de cámara, su `pruebas.md` y herramientas de trazado. No se consultó al technical-director porque no hay ADRs afectados.

## Sin efecto
- F1–F6 de cámara y sus parámetros.
- "Elegir la subherramienta n": F4 ya es la cuarta de la herramienta de caminos.
- Regla 16: una acción necesita una tecla o un botón en pantalla; todas tienen botón (herramientas, regla 2).

## Revisar (4)
1. Cámara, regla 15 (niveles y perfiles): no incluye el contexto Pasarela.
2. Cámara, regla 19 (asignación): faltan la fila de Pasarela, I y Alt en Pasarela, la selección de Editar con vados y pasarelas, V con tres tipos y las dos teclas nuevas.
3. Cámara, `pruebas.md`: CA-47, CA-29b y CA-31 no cubren el perfil nuevo; falta un criterio del contexto Pasarela.
4. Herramientas (borrador): "alternar imán" y "suspender imán" solo en Trazar; la condición de altura no nombra la regla 13. **Corregido** en esta sesión.

## Probablemente obsoleto
Ninguno.

## Cambios propuestos en documentos aprobados (para aplicar en modo admin)

Decisiones del usuario (2026-11-23): **J** para "Reunir con…", **Mayús+clic** para "Consultar un sitio"; "Material de los muros" solo como botón. Tras aplicarlo, `/indexar-docs` y una nueva `/design-review` de cámara o una comprobación acotada.

### `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md`

**Regla 15, tabla de niveles, nivel 4**
- Antes: `La subherramienta activa: Trazar, Editar o Sendero; nivelar, excavar, rellenar, plano inclinado, terraza o muro`
- Después: `La subherramienta activa: Trazar, Editar, Sendero o Pasarela; nivelar, excavar, rellenar, plano inclinado, terraza o muro`

**Regla 19, línea posterior a la tabla**
- Antes: `"Elegir la subherramienta n" es una sola acción con un número: F1 es Trazar con la herramienta de caminos y nivelar con la de terreno.`
- Después: `"Elegir la subherramienta n" es una sola acción con un número: con la herramienta de caminos, F1 es Trazar, F2 Editar, F3 Sendero y F4 Pasarela; con la de terreno, F1 es nivelar.`

**Regla 19, tabla, fila Selección (3)** (añadir al final)
- Después: `… · Mayús+clic: consultar el sitio bajo el cursor (abre su ficha sin pasar por el recorrido de la regla 12)`

**Regla 19, tabla, fila Trazar (4)**
- Antes: `V: cambiar el tipo del cruce bajo el cursor`
- Después: `V: cambiar el tipo del cruce bajo el cursor (camino, vado, pasarela)`

**Regla 19, tabla, fila Editar (4)**
- Antes: `clic: clic en Editar (selecciona, por orden: nodo, segmento del camino seleccionado, otro camino, cruce; en vacío, suelta)`
- Después: `clic: clic en Editar (selecciona, por orden: nodo, segmento del camino seleccionado, otro camino, vado, pasarela o cruce marcado; en vacío, suelta)`
- Antes: `V: cambiar el tipo del cruce seleccionado`
- Después: `V: cambiar el tipo del tramo seleccionado (camino, vado, pasarela) · J: reunir con… (nodo suelto seleccionado; el clic siguiente sobre otro nodo suelto lo elige)`

**Regla 19, tabla, fila nueva tras Sendero (4)**
- Después: `| Pasarela (4) | clic: marcar un extremo (el primero arma el segundo) · I: alternar imán · Alt (mantener): suspender imán · clic (gesto armado): completarlo · Esc o clic derecho: volver (cancelar el gesto armado, soltar lo seleccionado) |`

**Regla 15, perfiles**
- Antes: `herramienta de caminos (Global, Cámara, Herramientas, una subherramienta de caminos)`
- Sin cambio de texto: "una subherramienta de caminos" ya incluye Pasarela. Los perfiles de `data/` listan los cuatro contextos.

**Regla 20 (distribuciones)**
- Añadir J a las letras que se asignan por su letra: `C, T, L, G, I, P, N, M, X, H, K, O, U, V, B, J`.

### `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md`
- CA-47: añadir el perfil de la herramienta de caminos con Pasarela y la fila de "consultar un sitio" a la comprobación de que la ayuda lista las acciones del perfil.
- CA-29b y CA-31: la validación de conflictos incluye el contexto Pasarela (I y Alt no chocan con otra acción del nivel 4 del mismo perfil).
- CA nuevo: GIVEN la herramienta de caminos WHEN se pulsa F4 THEN elige Pasarela; el primer clic marca un extremo y arma el segundo; I alterna el imán y Alt lo suspende; Esc cancela el gesto armado.
- CA nuevo: GIVEN Editar con un nodo suelto seleccionado WHEN se pulsa J THEN se arma "reunir con…"; con un nodo no suelto seleccionado, J no actúa.
- CA nuevo: GIVEN ninguna herramienta WHEN se hace Mayús+clic sobre el suelo THEN se abre la ficha del sitio sin pasar por el recorrido de clics; con una herramienta activa, no actúa.

## Resolución por caso
| Caso | Resolución |
|---|---|
| Cámara, especificación aprobada | Cambio redactado arriba, para aplicarlo en modo admin |
| Cámara, `pruebas.md` | Redactado arriba; se aplica con la especificación |
| Herramientas (borrador) | Corregido en esta sesión (tabla de la regla 2) |
| ADRs, requisitos, `data/`, historias | No existen |

## Siguiente paso
- Aplicar el cambio en modo admin y ejecutar `/indexar-docs`.
- `/design-review` de terraformación, caminos y herramientas, cada una en una sesión nueva.

Verdict: **COMPLETE**
