# Revisión previa de `sesion/r758-mvp-caminos` (caminos 033 y ficha 036)

Fecha: 2026-12-24 · Revisor: sesión `r762-previa-r758` (solo lectura, sin `dotnet`) · Diff: `main...462642d6`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 1

Los cuatro hallazgos son menores. El defecto de origen (el borde interior medido con la distancia del eje) está corregido.

## Hallazgos
Los números de 1 y 2 salen de una réplica en Python de `IsSteeper`, no del juego. «Límite» es la pendiente máxima del tipo.
1. **Menor · `RoadPlanRamps.cs:165-197` (`TurnsOf`, `ShorteningsOf`). Una rampa entera en recta se rechaza por la curva que viene después.** El acortamiento del vértice se reparte por toda la cuerda recta, y además el extremo copia el giro del vecino.
   Escenario: recta de 9 m y arco de 3 m de radio, camino de 4 m, corte a 1 m, rampa de 8 m que sube 21 300 décimas. Está al 99,4 % del límite y ahora da 100,4 %: no construible. Con un quiebro suave de 9° y 20 800 décimas pasa del 97,0 % al 100,5 %.
   La ficha lo da por límite conocido porque «el eje solo no dice si el arco sigue». Sí se puede saber: `PlanEdge.Stroke` dice qué es línea y qué es arco, y `RoadPlanRamps` ya recibe los `PlanEdge`.
   Arreglo: no acortar las cuerdas que son línea. Test antes, con la rampa entera en la recta.
2. **Menor · `RoadPlanRamps.cs:155-158` y `:255` (`Beside`). La altura del borde se lee en un punto que no corresponde a la distancia con la que se divide.** El punto sale en perpendicular a cada cuerda y salta en cada vértice; la distancia ya es la del borde acortado. Con la plataforma inclinada, ese salto pesa ahora hasta 3 veces más.
   Escenario: recta de 2 m, arco de 135° y radio 3 m, recta de 8 m; corte a 3 359 mm; plataforma y perfil en un mismo plano al 18,5 % (rumbo 0,28 rad). Da el 112 % del límite; con la normal girando a lo largo de la cuerda, como en `BranchAxis.EdgeAt`, da el 97,5 %. En unos 20 000 casos al azar hay 120 rechazos y 118 aceptaciones en falso por esto.
   Es la parte de TD-530 («se acepta o se rechaza en falso») que la ficha da por pagada.
   Arreglo: leer el borde con la normal interpolada. Test antes, con plataforma inclinada en curva: los tests nuevos solo usan la plataforma llana.
3. **Menor · ficha 033, «Verde final». Falta la batería rápida de la solución.** La ficha la deja a la principal, pero `sesiones.md` («Pruebas rápidas y lentas») la pide a la sesión, una vez, antes del informe.
   Arreglo: pasarla tras los demás arreglos y anotarla.
4. **Menor · ficha 036, CA-H036-1. No dice qué radio vale cuando las dos ramas del nodo son de tipos distintos.** `AddCurveCuts` decide un solo corte para las dos, y solo exige que tengan el mismo ancho. «Cada uno usa el suyo» no se puede comprobar ahí.
   Arreglo: fijarlo (recomendado: el mayor de los dos, el más estricto) y darle su test.

## Deuda solucionable pendiente
1. **TD-532 (CA-H033-2) se aparta a la 036 y cabe en esta rama.** Es de esfuerzo S y solo añade `RoadPlanTopology.cs`: 3 archivos de producción en total. Nadie ha reclamado ese archivo, y `RoadPlanJunctions.cs` lo tiene la propia r758. La ficha 033 permitía partirla, pero «Antes de integrar, todo lo solucionable» (regla 3) pide hacerla en la rama.
   Arreglo: reclamar `RoadPlanTopology.cs` y hacer la 036 aquí.

## Necesita al usuario
- **Orden de TDD incumplido:** `caea4258` (fix) va antes que `e24e5faf` (test). `comprobar-historia.ps1 -Rama` falla y parará `integrar.ps1`. No se arregla sin reescribir el historial, que está prohibido en la rama. La ficha lo declara y anota el fallo inicial con su aserción. Hará falta su permiso para `-SinEvidencias`.

## Comprobado sin defectos
- **Filtro:** `comprobar-premisas.ps1` sobre `Roads` y `git diff --check`, limpios. Fusión de prueba con `main`, sin conflictos. Verde tomado de la ficha.
- **Fórmula:** el signo del giro coincide con el lado de `Beside`, y `tan(giro/2)` a cada lado del vértice es el inglete correcto. El tope por cuerda evita distancias negativas.
- **Determinismo:** `DetMath.Sqrt` y redondeo a entero por cuerda. Sin valores de diseño en el código.
- **Deudas:** TD-494 (EXACTA) la pagó la 072; falta cerrarla en el registro. TD-530 se cierra con el hallazgo 2.
- **Pendiente de la principal:** soak por tanda y fila de la 036 en la tabla de la épica.
