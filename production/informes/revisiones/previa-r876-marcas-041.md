# Revisión previa: r876-marcas-041 (herramientas 041 y 041c)

Fecha: 2026-12-26 · Revisor: `r879-previa-r876` (solo lectura) · Diff: `main...sesion/r876-marcas-041` (hasta `8edcd9f5`; 2.ª pasada: `11a1bf3a..0778e190`; 3.ª: `0778e190..8edcd9f5`)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Filtro sin modelo
- 1.ª pasada: `comprobar-premisas` sin hallazgos; `comprobar-deuda -Rama` sin deuda tocada. El código de `src/` no ha cambiado desde entonces.
- 2.ª y 3.ª pasada: `comprobar-historia -Rama`: 4 historias, sin problemas. Sin compilar: la batería es la anotada en las fichas, no verificada aquí.

## Cerrados
- **M2** («Curva al radio mínimo» falso en una parte «No construible»): ahora «Limitada por el radio mínimo de este camino» / «Limited by this road's minimum radius», cierto para el arco abierto al mínimo, el arco por debajo y el quiebro sin curva. Test (`758feea4`) antes del `feat` (`8edcd9f5`); criterio de la 041c y razón escrita de CA-H068b-8 actualizados. El texto anterior solo queda en el «Fallo inicial» de la ficha, como registro.
- **M1** (texto «demasiado cerrada» en una parte «Ajustada»): corregido con la 041c, test antes del `feat`.
- **m1** (rama de «consulta fallida» sin test): `AFailedAssemblyOfThePlan_SaysTheQueryFailed` provoca el fallo en el montaje con una respuesta correcta, así que solo lo cubre la segunda mitad de la condición (`PlanMarkModel.cs:267`).
- **«Con aviso» frente al ajuste de la herramienta**: destino en CA-H037-5.
- **068b**: destino en CA-H068b-8.

## Comprobado sin hallazgos (1.ª pasada)
Color «ajustada» en el tramo entero (conforme a la regla 3), índices trazo/tramo, camino sin reglas, fantasma, versiones de corte y respuesta, confirmación y resumen.

## Para la principal (fuera de la rama)
- La 068b sigue `Lista`, pero con CA-H068b-8 suma 6-7 archivos de producción: contar o partir antes de repartirla (su ficha ya lo dice).

## Pendiente que no es hallazgo
Captura del usuario (con la 041b). La historia sigue `Implementada`.
