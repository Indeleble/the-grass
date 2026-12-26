# Revisión previa: r876-marcas-041 (herramientas 041)

Fecha: 2026-12-26 · Revisor: `r879-previa-r876` (solo lectura) · Diff: `main...sesion/r876-marcas-041` (hasta `11a1bf3a`)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 2

## Filtro sin modelo
- `comprobar-premisas` (en el worktree de r876): sin hallazgos.
- `comprobar-deuda -Rama`: la rama no toca deuda abierta. `comprobar-historia -Rama`: sin problemas.
- Sin compilar (encargo): la batería verde es la anotada en la ficha, no verificada aquí.
- El historial tiene cada `test(...)` antes de su `feat(...)`.

## Hallazgos

### M1 (medio): la etiqueta dice «Ajustado» y a la vez que la curva es demasiado cerrada
- `src/Presentation/Tools/PlanMarkBuilder.cs:56-58` añade `tools.reason.min_radius` a todo trazo que la herramienta abrió.
- `data/locale/es/tools.po:165` dice «La curva es demasiado cerrada para este camino» (`en/tools.po:165`: «The curve is too tight for this road»).
- Escenario: un quiebro de 90° que el evaluador da construible. Etiqueta «Ajustado» + «La curva es demasiado cerrada», con las piezas en color de ajustada. La curva dibujada ya está al radio mínimo: el texto dice que sigue siendo demasiado cerrada. Antes de la rama ese trazo no llevaba motivo.
- Arreglo: la historia **041c** (`Lista`, 2 archivos `tools.po`, sin dependencias, «puede ir en la misma rama que la 041»). Comprobar que nadie más tiene `tools.po` reclamado (hoy, nadie).

### m1 (menor): la rama nueva de «consulta fallida» no tiene test
- `src/Presentation/Tools/PlanMarkModel.cs:265-266`: `evaluation is not null && isCut && _cut.Sections.IsDefault && _cut.Failure is not null`.
- Es una de las decisiones propias de la ficha («si ni se monta, dicen consulta fallida»). `AFailedCutOfThePieces…` solo cubre el fallo posterior al montaje, y `PlanMarkModelTests.cs:129` solo el fallo de la respuesta.
- Escenario: si se quita esa mitad de la condición (o `PieceCutter.cs:80` se mueve), las marcas quedan en «calculando» para siempre y ningún test falla.
- Arreglo: un test con unas reglas que hagan fallar `Assemble`. Si no se puede provocar desde fuera, escribir el motivo aquí y descartarlo.

## Lo pedido en especial

### Color «ajustada» en el tramo entero (decisión fuera de criterios): correcto
- La especificación (regla 3) da un estado por parte, y la parte de camino es el tramo. Marca y pieza salen de la misma fuente (`SectionSource` + `ClassOf`), así que dicen lo mismo.
- `evaluated < Adjusted` conserva «no construible». El orden del enum (`PlanMarkClass.cs:7-10`) lo permite.
- Marca por trazo, piezas por tramo: en un trazo partido, el tramo sin ajustar sale construible bajo una etiqueta «Ajustado». Es el «peor de sus tramos» que pide el criterio; no es contradicción.
- Una unión toma la clase de su rama peor (regla que ya existía). Puede verse ajustada junto a otro trazo cuya etiqueta es construible; es coherente con la 040.
- Con la 079 sin integrar, un lado redondeado largo se pinta entero. Con la 079 se acotará solo, sin cambios aquí.

### Comprobado sin hallazgos
- Índices trazo/tramo: `SectionStrokes` cuenta solo trazos con camino, igual que `marks.Count`; el trazo en curso va el último en los dos lados.
- Sin reglas (`SectionPerStroke`), el comportamiento es el de antes.
- Fantasma: las secciones conservadas coinciden en índice con la respuesta; las nuevas salen `Unknown`.
- Las versiones de corte y respuesta no se cruzan: sin el corte de la versión actual, las marcas no toman clase.
- Confirmación, «siguiente problema» y resumen leen la evaluación, no las marcas: no cambian.

## Fuera de la rama (no cuenta como pendiente solucionable; la principal le pone destino)
1. **«Con aviso» frente a ajuste de la herramienta.** Una parte construible con aviso que además se abrió sale ahora «Ajustado» (con sus dos motivos), y la regla 3 ordena «con aviso» > «ajustada». No hay clase «con aviso» en `PlanMarkClass`, así que no se arregla aquí. La 037 (bloqueada) solo cubre el ajuste del evaluador: añadirle, o a la historia que dé aspecto a los avisos, el criterio del ajuste puesto por la herramienta (`PlanMarkBuilder.MarkOfParts`, `PlanCut.ClassOfSection`).
2. **068b (`Lista`).** Sus arcos quedan bajo el radio mínimo y saldrán con `IsAdjusted`, así que la marca les pondrá `min_radius`. CA-H068b-2 y `pruebas.md` (CU-05, dos quiebros seguidos) piden «Ajustada, sin `min_radius`», y el texto de la 041c («Curva al radio mínimo») sería falso para ellos. Añadir a la 068b un criterio sobre la etiqueta y `PlanMarkBuilder.cs` a sus archivos (serían 6: contar o partir).

## Pendiente que no es hallazgo
Captura del usuario (con la 041b). La historia sigue `Implementada`.
