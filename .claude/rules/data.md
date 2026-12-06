---
paths:
  - "data/**/*"
---
# Reglas: datos

- Formato de texto legible, con comentarios y esquema (TOML o JSON con esquema: lo decide un ADR). Cada valor lleva la unidad en su nombre (`_m`, `_s`, `_kg`).
- Todo contenido y todo parámetro de diseño va aquí, con un ID de texto estable. El código no define valores de diseño.
- Cada archivo lleva su versión de esquema. Un cambio de esquema exige una migración y se anota en el informe de la historia.
- Los datos no contienen lógica: las fórmulas se parametrizan (coeficientes, puntos de una curva). Un lenguaje de expresiones solo entra con un ADR.
- Un test valida todos los archivos de esta carpeta contra su esquema. Excepción: los PO de `data/locale/` no llevan JSON Schema; los validan el lector de `Content` y el validador de `Presentation` por código (ADR-0027 D9 y N10).
- Una referencia a un ID de otra tabla se declara en el esquema del campo con `x-ref: "<tabla>"`, y la carga comprueba que el ID existe.
- Un campo numérico cuyo nombre acaba en una unidad de tiempo (`_s`, `_h`, `_day`, `_days`, también antes de `_world`) declara en su esquema `x-flow`: `true` si es una tasa, `false` si es una duración. No se deduce del nombre. La marca va en el campo, en sus `items` o en la definición que trae por `$ref`; puesta solo bajo una condición no basta.
- Un cambio de un valor de balance se anota en el informe de la historia y no se hace sin la revisión del economy-designer o del systems-designer. Si el valor sale de una especificación aprobada, primero `/propagate-design-change`.
- Solo se saca a datos lo que un diseñador o un modder querría cambiar razonablemente.
