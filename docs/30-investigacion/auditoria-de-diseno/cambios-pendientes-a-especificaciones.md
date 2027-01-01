---
titulo: Cambios pendientes a las especificaciones (auditoría de diseño)
sistema: investigacion
estado: borrador
fecha: 2027-01-01
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/README.md
  - docs/30-investigacion/sequia-por-especie.md
  - docs/10-sistemas/arco-de-la-partida.md
  - production/informes/cambios-de-diseno/impacto-2026-12-30-comida-y-nopal.md
---
# Cambios pendientes a las especificaciones

Lo que el usuario ya ha decidido y todavía no dicen las especificaciones aprobadas, comprobado en su texto el 2027-01-01. **No cambia nada:** cada tanda iría por `/propagate-design-change`, con su permiso. No incluye las respuestas de `preguntas-abiertas.md` que no tienen un documento de paso (carácter del valle, microclima y personas, organizador).

## Ya aplicado o sin cambio
- **Todo el paso 2** (la comida se estropea, secado, despensa, nopal a 5 m, 1.200 nopales, fruta que dispersa, desbroce, plaga): en 11 especificaciones desde el 2026-12-30. Faltan datos, código y la especificación mínima de `produccion/cocina` (`production/epics/comida-y-nopal.md`, CN1 a CN12).
- **Números del primer año:** trocear madera ya existe (procesos, regla 14). «La supervivencia se endurece algo» no tiene cifra: se ajusta al equilibrar.
- **El arco de la partida:** su frase ya está en la visión desde el 2026-12-30.
- **El alcance de la raíz a los lados crece con el tamaño:** ya es así (vegetación, regla 6 y F1). Falta solo la hondura, fila 7.
- **Acequia sin origen ni salida:** ya se admite (obras hidráulicas, caso límite 2).
- **Aplazados que siguen igual:** depósito cubierto, fondo que se ciega con barro y medias lunas. Que ninguna obra de ladera dé verde en agosto tampoco pide cambios.

## Lo que falta
«ADR» dice si choca con uno aprobado. Las especificaciones están en `docs/10-sistemas/`.

| N.º | Decisión | Documento y sección | ¿Medir antes? | ADR | Tanda |
|---|---|---|---|---|---|
| 1 | La zanja de ladera sigue la curva de nivel | `interfaz/herramientas-de-trazado/extension.md`, regla 32. El botón «a nivel» iguala el fondo, pero no guía el trazo | No | No | 1 |
| 2 | La tierra desnuda se sella: admite 10 mm por tormenta; cubierta, 40 | `agua/hidrologia`, regla 5 y F2 | **Sí, condición del usuario:** coste del agua y las dos cifras | 0013 D4: otra fórmula. 0001: más coste, sin cambiar el método | 1 |
| 3 | El suelo rico guarda más agua (7 mm por punto, tope 4 %) y se sella menos (25 mm) | `mundo/suelo`, regla 11 y pregunta 3; `agua/hidrologia`, regla 7, F2, F3 e interacción con suelo; `ecologia/vegetacion`, F2 (comprobar) | Sí, con la 2 | **0013 D9:** la retención solo se recalcula al editar el terreno; ahora cambiaría cada día | 1 |
| 4 | Hierba seca, ramas y restos protegen el suelo como la planta viva | `ecologia/vegetacion`, regla 19 y F7; `agua/hidrologia`, F2; `mundo/suelo`, F3 | Sí: memoria | 0008 D9: ramas y restos piden una capa nueva; la hierba seca ya se guarda | 1 |
| 5 | La lluvia lava la ladera desnuda; lo fértil se posa abajo, tras una presa o en una charca, y el resto sale por el río. Se nota en unos 3 años | `mundo/suelo`, reglas 7 y 12, F3 y pregunta 4; `agua/hidrologia`, regla 18; `agua/obras-hidraulicas`, reglas 11 y 12 | Sí, después de la 2; ritmo en `data/` | Sin ADR que diga cómo viaja lo lavado: falta decidirlo | 2 |
| 6 | Balsa sellada con arcilla apisonada, con herramienta que detecta la hondonada y enseña zona, horas y material | `mundo/terraformacion`, reglas 1 y 6 y F3; `mundo/suelo`, regla 2; `mundo/generacion-del-mapa`, regla 6 (catálogo de sustratos); `interfaz/herramientas-de-trazado`, regla 17 | No; comprobar la pérdida de 1 mm al día | 0008 D3, según cómo se guarde la arcilla apisonada | 2 |
| 7 | Los árboles de ribera beben del agua subterránea que recargan las presas | `ecologia/vegetacion`, regla 6, F1 y esquema de especie; `agua/hidrologia`, reglas 10 y 12, F3 y F5; `agua/obras-hidraulicas`, regla 7 | Sí: cuánto baja el río | 0013 D6 y D9: salida nueva del acuífero | 3 |
| 8 | Línea de ramas donde llegó la crecida; se borra en unos 2 años | `agua/hidrologia`, requisitos visuales y lo que necesita la vista | Sí: memoria | 0008 D9, si es un dato por celda | 2 |
| 9 | Cada especie aguanta la sequía a su manera | `ecologia/vegetacion`, regla 9, F5, esquema y catálogo | Entra como provisional; se calibra en `spike-ecologia-viva.md` | No | 3 |
| 10 | El árbol muerto de sed que rebrota queda como cepa viva | `ecologia/vegetacion`, reglas 13 y 14, estados, F5, F10 y F11 | No | No | 3 |
| 11 | El arbusto cría al arbolito: recién nacido, a pleno sol, sufre más la sed | `ecologia/vegetacion`, regla 9 y F5 | Sí: lograr 2 de 10 al sol y 5 de 10 al abrigo | No | 3 |
| 12 | La hoja amarillea un poco en cuanto falta agua (y cuelga, si se puede); la copa rala es el daño acumulado | `ecologia/vegetacion`, requisitos visuales | Sí: coste del dibujo | **0018 D2:** los cuatro datos por planta están ocupados | 3 |
| 13 | Helada y calor dejan hojas pardas | `ecologia/vegetacion`, requisitos visuales | Con la 12 | 0018 D2, igual | 3 |
| 14 | Dos verdes de lejos: pradera clara, arboleda oscura | `ecologia/vegetacion`, regla 19, F7 y datos de la vista | Sí: coste; las imágenes, cuando se dibujen plantas | **0018 D2 y 0017 D3:** el color solo lleva hierba | 3 |
| 15 | La ficha dice una frase, una causa, desde cuándo y el dato; lo demás, plegado | `interfaz/herramientas-de-trazado`, regla 16; `ecologia/vegetacion`, estado de la planta y requisitos de interfaz | No; prueba en papel con una persona | No | 3 |
| 16 | Árboles viejos escondidos, 4 o 5 especies por valle, distintas en cada partida | `mundo/generacion-del-mapa`, regla 8 y validaciones; `ecologia/vegetacion`, regla 2 y catálogo (9 especies sin datos) | Sí: que sobrevivan solos, sobre todo el aliso | No | 4 |
| 17 | Semillas, vivero y siembra directa, que prende menos | **`ecologia/reforestacion`, por escribir**; `ecologia/vegetacion`, reglas 17 y 29; `produccion/recursos-y-materiales`, regla 12; `produccion/recoleccion`, regla 2; `produccion/zonas`, regla 14; `colonos/trabajo` | No | No | 4 |
| 18 | Una especie se puede perder; la devuelven las aves o una ruina | `ecologia/vegetacion`, regla 5 y pregunta 9; `ecologia/reforestacion` | No | No | 4 |
| 19 | Acolchar es un ajuste de la zona de plantación | `ecologia/reforestacion`; `produccion/zonas`, regla 14; `produccion/procesos-y-subproductos` (restos al suelo sin compost) | No | No (la capa es la de la fila 4) | 4 |

## Orden propuesto
Nada de esto frena lo que viene ahora según `production/estado.md` (calidad, agua 046b, guardar y cargar, montaje, acequias).

1. **Acequias y agua del suelo (1 a 4).** La 1 acompaña a las acequias. La 2, la 3 y la 4 conviene decidirlas antes de programar la humedad en el agua (hidrología 033c, 035 y 039a a 039e): cambian esas mismas cuentas. Primero, una medida corta.
2. **Ladera, balsas y crecida (5, 6 y 8).** No necesitan plantas dibujadas ni colonos. La 5 espera a la 2.
3. **Vida de las plantas (7 y 9 a 15).** Antes de retomar las historias aplazadas de vegetación (001, 005, 020, 022, 024, 025). La 10 y la 15 van juntas: las dos guardan la causa de la muerte. De la 7, decidir ya si el acuífero tendrá esa salida, porque la 033c escribe su cierre del día.
4. **Reforestación (16 a 19).** Con árboles y colonos. Empieza por su especificación, con `/design-system`.

**Qué medir en la tanda 1.** El ADR-0001 ya da una pista: un paso de tormenta cuesta 32,5 ms si corre el 5 % de la lluvia, 79 con el 25 % y 126 con todo. La propuesta hace correr un 30 % de la lluvia del año en suelo desnudo.

## Contradicciones encontradas
1. **Más árboles, ¿menos recarga? Decidido (2027-01-01):** los árboles sí gastan el agua del subsuelo y **no hay tope artificial**: el límite es la propia simulación, aunque se la beban toda. La garantía de F3 cambia. El trabajo de ajuste es cuánto bebe cada árbol (en `data/`).
2. **El nivel del pozo.** El 2026-11-30 se descartó un nivel de agua subterránea por celda. La fila 7 usa una hondura por sitio, aunque salga del nivel único del tramo.
3. **La arcilla apisonada. Decidido (2027-01-01):** el sustrato no cambia; encima se anota «sellado», que se pierde al excavar ahí.
4. **Dos finales para una cepa sin vigor. Decidido (2027-01-01):** la cepa de un árbol muerto de sed aguanta un plazo sin agua y después muere del todo. El plazo (unos dos años de referencia) y la probabilidad de rebrotar dependen de la especie y del tamaño de la cepa: un árbol de menos de un año difícilmente rebrota. Las otras causas matan como hoy.
5. **La cuenta de la planta nodriza usa el daño antiguo.** «Muere en 50 días a pleno sol» sale de un daño de 0,01 al día. Con el nuevo del chopo (0,003) serían unos 167: no moriría el primer verano.
6. **Sequía: medir o aplicar.** El 2026-12-22 se dijo que esos valores no entraban en la especificación hasta medirlos; el 2027-01-01 se aceptaron como ajustables. Aquí manda lo último: entran como provisionales.
7. **Acolchar sin plantar.** Como ajuste de la zona de plantación, no se podría acolchar un llano pobre sin plantarlo, que es donde `paso-3-permacultura-del-valle.md` dice que más rinde.
8. **Quién ve la causa.** La idea de que solo la sepa un colono especializado choca con vegetación, que la enseña siempre. Está sin diseñar: la fila 15 no la incluye.
9. **La memoria no da para todo.** Quedan unos 8 MB del tope de 128 (ADR-0008 D9). Una capa de 2 bytes por celda los gasta: no caben a la vez la de restos (fila 4) y la de la crecida (fila 8).
10. **Textos atrasados.** Los tres documentos del paso 2 dicen que no se ha cambiado nada, o lo tratan como propuesta, y el arco dice que su frase está «sin aplicar». `paso-4-rastros-del-valle.md` sí da la plaga por escrita, y acierta.

## Preguntas abiertas
- [PREGUNTA] Contradicciones 1, 3, 4, 7 y 9: las decide el usuario al abrir su tanda. Las demás se resuelven al redactar.
- [PREGUNTA] Que el suelo cubierto pierda un 30 % menos de agua al aire está propuesto en `paso-3-permacultura-del-valle.md`, pero no se preguntó. ¿Entra con la fila 4 (hidrología, F4)?
