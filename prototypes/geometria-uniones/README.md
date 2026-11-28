<!-- PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN. Nada de esto entra en src/. Base v1.1 (BASE-VERSION.txt), partes banco y godot. -->
# Prototipo: geometría y aspecto de las uniones de caminos

Sesión en paralelo `proto-uniones`, 2026-11-28. Estado: **en construcción** (se completa con los resultados al terminar).

## Pregunta de diseño

¿Se puede conseguir que las uniones de caminos de tierra (T, X, Y, de 3 a 5 ramas, de distinto ancho y ángulo) se vean limpias y «crecidas con el valle», sin huecos, solapes ni saltos de altura, y qué enfoque da mejor resultado?

Origen: `docs/10-sistemas/logistica/caminos/especificacion.md`, regla 1 (pregunta abierta sobre ángulo mínimo, máximo de ramas, distancia entre uniones y ramas de distinto ancho) y «Requisitos visuales y sonoros → Continuidad». Parámetros de la especificación que se usan como datos de entrada: `separacion_nodos_min_m` = 2, `radio_curva_min_m` = 3, `ancho_min_m`/`ancho_max_m` = 1,5/4, `ajuste_terreno_max_m` = 0,5.

## Reparto de tareas (no negociable, de los documentos aprobados)

- La **forma** de la unión la define la simulación, de forma determinista: qué celdas ocupa, su coste y su huella. El **shader solo pinta**.
- Aquí: `sim/Uniones/` es C# puro (sin Godot) y calcula forma, celdas, alturas y métricas. `godot/` solo lee ese resultado y lo dibuja.
- Solo caminos de tierra. Superficie horizontal de lado. Bordes que se funden con terreno y vegetación. Sendero = desgaste (no se prototipa aquí; se anota).

## Enfoques (mismo terreno, mismos casos)

| | Forma (sim) | Aspecto |
|---|---|---|
| **A** | Polígono por unión: contorno por rama, esquinas redondeadas con radio, triangulación (núcleo por ear-clipping + tiras por rama con anillos de vértices) | Malla propia sobre el terreno, borde duro |
| **B** | Campo de distancias a la red (cápsulas por tramo con unión suave `smin`); las celdas ocupadas son las de campo ≤ 0 | Terreno con shader que pinta desde una textura del campo, borde irregular de vista |
| **C** | Contorno de A rasterizado a campo de distancias con signo | Mismo shader que B |

En los tres, el terreno se aplana bajo la huella con la misma regla (altura de la rasante, margen de 1 celda y talud), para comparar solo la forma y el aspecto.

## Hipótesis

**H1.** El enfoque C (forma de A, aspecto de B) cumple todos los criterios en los 8 casos; A cumple los geométricos, pero su borde duro se lee como banda artificial; B cumple el aspecto pero ensancha o engorda las uniones agudas y las de ramas de distinto ancho (la unión suave añade material fuera del contorno exacto) y no tiene huella exacta bajo control.

**Falsable si:** C falla algún criterio objetivo en algún caso mínimo, o si B queda dentro de los umbrales de huella y entonces el coste extra de A/C no se justifica.

## Criterios objetivos de «se ve bien» (propuestos, a validar por el usuario)

Medidos sobre la forma de la simulación y la malla, por caso y enfoque. Los umbrales son propuestas, no reglas.

| # | Criterio | Medida | Umbral propuesto |
|---|---|---|---|
| K1 | Sin huecos | Área de huella ideal (unión de franjas del ancho de cada rama) que queda fuera de la huella real, a 0,1 m de muestreo | ≤ 0,05 m² por unión |
| K2 | Sin solapes | Área cubierta por ≥ 2 triángulos de la malla (solo A) | 0 m² |
| K3 | Sin saltos de altura | Mayor escalón de altura de la superficie visible entre muestras vecinas a 0,1 m, en el interior de la huella y en su borde (camino frente a terreno) | ≤ 2 cm por 10 cm en el interior; ≤ 3 cm en el borde |
| K4 | Continuidad de bordes | Componentes conexos de la huella (esperados: 1) y huecos interiores (esperados: 0, o 1 con anillo) | exactos |
| K5 | Fidelidad de ancho | Huella extra respecto a la ideal (relleno de esquinas incluido) y ancho medido a 4 m de la unión frente al ancho nominal | ancho dentro de ±5 %; extra < 25 % del área de la unión |
| K6 | Coste por fotograma | Tiempo de construcción de la forma (CPU, mediana) y de render (orientativo: otra sesión usa la CPU a la vez) | construcción ≤ 5 ms por unión; render sin diferencia apreciable con el terreno sin camino |
| K7 | Determinismo | Hash de las celdas ocupadas (0,5 m) y de los vértices (A), dos construcciones en el mismo proceso | idéntico |
| K8 | Aspecto (**del usuario**) | Capturas con el mismo encuadre por caso y enfoque | no automatizable |

Los criterios K1–K7 son una propuesta mía por ausencia de usuario; el usuario debe confirmarlos o cambiarlos. K8 es siempre suyo.

## Casos mínimos

1. `t90`: T a 90°, tres ramas de 3 m. 2. `t30`: T a 30° (la rama forma 30° con el camino principal). 3. `x_obl`: X oblicua (cruce a 60°). 4. `y3`: Y de tres ramas a 120°. 5. `anchos`: T de 4 m con rama de 2 m. 6. `star5`: 5 ramas de 2 y 4 m, ángulos irregulares. 7. `lateral`: camino que se une por el lateral de otro (dos uniones a 8 m). 8. `anillo`: anillo de 8 nodos con un ramal de 2 m. 9. `ladera10`: X a 90° sobre ladera de 10°.

Además, barridos solo numéricos (sin captura) para proponer límites: ángulo (15° a 90°), número de ramas (3 a 6), distancia entre uniones (2 a 14 m) y razón de anchos.

## Cómo se ejecuta

(Se completa al construir.)

## Resultados

(Se completan al terminar.)
