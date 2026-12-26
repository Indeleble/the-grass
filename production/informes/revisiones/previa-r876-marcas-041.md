# Revisión previa: r876-marcas-041 (herramientas 041 y 041c)

Fecha: 2026-12-26 · Revisor: `r879-previa-r876` (solo lectura) · Diff: `main...sesion/r876-marcas-041` (hasta `0778e190`; 2.ª pasada: `11a1bf3a..0778e190`)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

## Filtro sin modelo
- 1.ª pasada: `comprobar-premisas` sin hallazgos; `comprobar-deuda -Rama` sin deuda tocada. El código de `src/` no ha cambiado desde entonces.
- 2.ª pasada: `comprobar-historia -Rama`: 4 historias, sin problemas. Sin compilar: la batería es la anotada en la ficha, no verificada aquí.

## Hallazgo abierto

### M2 (medio): «Curva al radio mínimo» es falso en una parte «No construible»
- `data/locale/es/tools.po:165` («Curva al radio mínimo de este camino») y `en/tools.po:165` («Curve held to this road's minimum radius»).
- El evaluador solo emite `min_radius` como **No construible**: arco por debajo del mínimo (`src/Simulation/Roads/RoadPlanLimits.cs:51`) o quiebro entre dos rectas, sin curva (`:81`). «Ajustada» con ese motivo lo pone solo `PlanMarkBuilder.cs:94`.
- Escenario: modo recto, un quiebro con un lado más corto de lo que pide su curva (`pruebas.md`, CU-05: «No construible: `min_radius`»). La etiqueta dice «No construible» + «Curva al radio mínimo de este camino»: afirma que la curva cumple el mínimo cuando no hay curva o no llega, y no explica el rechazo. El texto anterior era correcto en este caso.
- El título de la 041c pide que sirva para las dos clases; la cadena que fija su criterio no lo cumple. No lo detecté al proponer la 041c en la 1.ª pasada.
- Arreglo (en la rama, 2 `tools.po`): un texto que valga para ambas, p. ej. «Limitada por el radio mínimo de este camino» / «Limited by this road's minimum radius». Cambiar también el criterio de la ficha 041c y el esperado de `TheMinimumRadiusText_DoesNotSayTheCurveIsStillTooTight` (test antes).

## Cerrados
- **M1** (texto «demasiado cerrada» en una parte «Ajustada»): corregido con la 041c, test antes del `feat`. Su efecto sobre «No construible» es M2.
- **m1** (rama de «consulta fallida» sin test): `AFailedAssemblyOfThePlan_SaysTheQueryFailed` provoca el fallo en el montaje con una respuesta correcta, así que solo lo cubre la segunda mitad de la condición (`PlanMarkModel.cs:267`).
- **«Con aviso» frente al ajuste de la herramienta**: destino en CA-H037-5.
- **068b**: destino en CA-H068b-8.

## Comprobado sin hallazgos (1.ª pasada)
Color «ajustada» en el tramo entero (conforme a la regla 3), índices trazo/tramo, camino sin reglas, fantasma, versiones de corte y respuesta, confirmación y resumen.

## Para la principal (fuera de la rama)
- La 068b sigue `Lista`, pero con CA-H068b-8 suma 6-7 archivos de producción: contar o partir antes de repartirla (su ficha ya lo dice).
- Con M2 corregido, el texto neutro vale también para los arcos de la 068b; CA-H068b-8 (sin `min_radius` en su etiqueta) sigue haciendo falta, pero su razón escrita («Curva al radio mínimo» sería falso) queda desfasada.

## Pendiente que no es hallazgo
Captura del usuario (con la 041b). La historia sigue `Implementada`.
