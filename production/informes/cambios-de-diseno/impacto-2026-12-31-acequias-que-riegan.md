---
titulo: Impacto del cambio — acequias que riegan y excepción de la toma
sistema: agua/obras-hidraulicas
estado: borrador
fecha: 2026-12-31
relacionados:
  - production/informes/cambios-pendientes-2026-12-31.md
  - production/epics/acequias-que-riegan.md
  - docs/10-sistemas/agua/obras-hidraulicas/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md
  - docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md
  - docs/40-decisiones/adr-0013-humedad-y-acuifero.md
---

# Impacto del cambio de diseño

Sesión `r1232-aplicar-acequias` (admin, sin subagentes: la revisión de `technical-director` queda **NOT ASSESSED**). El usuario aprobó el 2026-12-31 los bloques A y B de `cambios-pendientes-2026-12-31.md` y las recomendadas de sus preguntas 1 a 7. Los bloques C, D y E y los textos del caudal no se han tocado.

## Aplicado
Todos los textos de A y B se encontraron por su contenido; ninguno había cambiado.

| Documento | Qué cambia |
|---|---|
| Obras hidráulicas | Reglas 1, 3, 4, 6 y 13; estados; F1; casos 20 y 25; tres filas de parámetros |
| `pruebas.md` de obras | CA-08, CA-11, CA-43 y CA-61; nuevos CA-62 a CA-67 |
| Extensión de trazado | Reglas 28, 32 y 33; tabla de causas; pregunta 1 cerrada |
| `pruebas-extension.md` | CE-27; nuevo CE-102 (015e) |
| Hidrología, riego, terraformación, cultivos, atributos | Muro que filtra a 0, factor del lecho, riego a manta, muro sobre acequia, surcos, técnica de la piedra |
| ADR-0020 y ADR-0013 | Una nota posterior en cada uno |

Las columnas «qué se rompe» de los parámetros nuevos y las cifras de CA-62 a CA-67 las ha redactado esta sesión a partir de los textos aprobados.

La respuesta a la pregunta 2 (acolchar) es del bloque E: queda anotada en el informe de cambios y no se ha llevado a atributos.

## Contradicciones que el informe de cambios no vio
**C1 a C6 y C8, aplicadas** el 2026-12-31 (sesión `r1233-contradicciones`, admin) con estas propuestas, aprobadas por el usuario. **C7 y C9 siguen abiertas**, citadas en AR6 y AR10 de la épica `acequias-que-riegan`.

| Id | Qué choca | Propuesta |
|---|---|---|
| C1 | La tabla de causas de la extensión rechaza una «compuerta sobre una cara sin canal», y CE-32 lo prueba. La regla 33 ya admite la de borde, que va justo ahí | Rechazar solo lejos de una acequia o donde ya hay compuerta; ampliar CE-32 |
| C2 | Regla 4 de obras: «sin pared, las acequias no necesitan material». Regla 1: la de piedra cuesta piedra y trabajo. Tampoco hay parámetro para esa piedra | «Sin pared, las de tierra no necesitan material», y un dato de piedra por tipo |
| C3 | Un muro ya se puede levantar sobre una acequia, pero la ocupación (obras, regla 3), el caso 5, CA-06, CA-33 y, en terraformación, CA-29e y CA-97 siguen rechazando todo cambio de columna, sin excepción para el muro | Añadir «salvo un muro (caso 25)» en esos sitios |
| C4 | «Para ir más alta, la acequia corre sobre la coronación de un muro», y la pregunta 1 de la extensión lo confirma. Pero seguir un muro a lo largo son varias celdas de muro, y la tabla de causas y ADR-0020 D5 solo admiten cruzar una | Decir que el límite de una celda vale al atravesar el muro, no al correr por encima |
| C5 | CE-27 pide «conducto bajo el muro» con el fondo 0,2 m bajo la coronación. Con cualquier hondo permitido (0,2 m o más), el borde llega a la coronación y el muro se abre. La fila de la tabla de causas del conducto también se solapa con la nueva | Conducto solo si el **borde** queda bajo la coronación; en CE-27, fondo 1 m por debajo con hondo 0,5 |
| C6 | La nota del 2026-12-29 de ADR-0020 (D1) dice «el juego trae un solo tipo, `earth`» | Nota posterior: dos tipos, `earth` y uno de piedra (id por fijar) |
| C7 | «La celda con pared queda ocupada»: una cara tiene dos celdas y hoy (N1) solo se ocupa la baja. No se dice cuál lleva la pared ni si una pasarela la cruza | Decidirlo antes de escribir AR6 |
| C8 | La tabla de acciones de la regla 28 de la extensión no tiene la opción «Pared» | Añadir la fila; `camara-y-controles` necesitará su tecla o botón |
| C9 | Cultivos ya tiene tres tareas, pero la prioridad (regla 5), la capacidad (regla 3) y F7 solo cuentan sembrar y cosechar | Resolverlo al diseñar los surcos, después del MVP |

### Dónde se han aplicado
La última columna son sitios que la tabla de arriba no nombraba y decían lo contrario de la misma regla.

| Id | Sitios previstos | Encontrados al buscar |
|---|---|---|
| C1 | Extensión, tabla de causas; CE-32 | Obras, regla 3 («Quién ocupa celda libre») |
| C2 | Obras, regla 4 y Parámetros; nuevo CA-68 | Obras, Dependencias; extensión, causa «Material insuficiente» |
| C3 | Obras, regla 3, caso 5, CA-06 y CA-33; terraformación, CA-29e y CA-97 | Obras, Interacción; terraformación, requisitos de interfaz; extensión, regla 36 e Interacción; base de trazado, causa `columna_bloqueada_acequia`, Dependencias y CA-39k; ADR-0008 (nota posterior) |
| C4 | Obras, reglas 3 y 13; extensión, tabla de causas; ADR-0020 (nota posterior) | CA-43; CE-27 |
| C5 | Extensión, tabla de causas; CE-27 | CA-26 |
| C6 | ADR-0020 (nota posterior) | Extensión, regla 32 (radio mínimo); cámara y controles, regla 19 («estrecha, ancha») |
| C8 | Extensión, regla 28; cámara y controles, regla 19 | CE-92; CA-60 de cámara |

Lo que ha concretado esta sesión:
- **C2:** el dato se llama `bed_stone_m3_per_m2`, por m² de fondo y paredes: 0 en la de tierra y por fijar en la de piedra.
- **C4:** «correr por encima» es tener el fondo a la altura de la coronación o más alto. Ahí tampoco hay límite de giros.
- **C8:** la pared tiene botón y todavía no tecla.

No se han tocado los registros históricos (`revisiones*.md`, investigación, texto original de los ADR).

## Revisar
- **Cámara y controles, regla 19:** no nombra las acciones de ancho, hondo y toma, que la regla 28 de la extensión tiene desde el 2026-12-29. No es de estas contradicciones; no tocada.
- **Historia 033 (obras):** le falta el criterio del factor por tipo; con 1, igual que hoy. No tocada.
- **Historia 053 (quitar una acequia):** propuesta en el informe y sin ficha. No viene del bloque A.
- **`requisitos-tecnicos.md`:** TR-ohid-001 (apertura de borde como estado) y TR-agua-019 (hueco abierto) necesitan una anotación.
- **`agua-nucleo.md` y manifiesto de control:** recogerán las notas del 2026-12-31 de ADR-0020 y ADR-0008 después de la prueba con agua (AR5).
- **Pregunta 8** (las otras dos épicas): sin responder; no se han creado.

## Sin efecto
- `data/`, código y tests: ninguno cambia hoy. Los valores nuevos entran con sus historias.
- Riego, regla 10: el riego automático por compuertas sigue fuera.

Verdict: **COMPLETE**, con dos contradicciones abiertas (C7 y C9).
