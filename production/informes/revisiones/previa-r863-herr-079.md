# Revisión previa: r863-herr-079 (`main...sesion/r863-herr-079`, `6c313448`)

> **Fecha**: 2026-12-26 · **Sesión**: r868 (solo lectura, sin compilar ni subagentes) · **Pasadas**: 1.ª completa (`05ae099d`), 2.ª (`9e5467f4`) y 3.ª (`6c313448`) sobre los arreglos
> **Historias**: herramientas 079b-5 (el trozo que sale de una unión no se reutiliza) y ficha de la 079 (recuento y bloqueo)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

H4 y H5 están arreglados y la 3.ª pasada no encuentra defectos nuevos.

## Filtro sin modelo (worktree de la rama)
- `comprobar-premisas.ps1`, sin hallazgos; `validar-docs.ps1`, 0 errores y 0 avisos; `comprobar-historia.ps1 -Rama`, 2 historias sin problemas.
- Los tests van antes que el arreglo (`7619c0b9` y `30f0a611`, después `7295a9cb`).
- He pasado los tests ya compilados de `CurveNodeBesideACrossingTests`, con los dos barridos: 120 pasan, 0 fallan, 5 omitidos (esperan a la 079). El resto de la batería y SimCli, según la ficha.

## Hallazgos cerrados
- **H1 (medio), H2 y H3 (menores)**: cerrados en la 2.ª pasada.
- **H4 (menor), arreglado.** La ficha tiene su «**Verde final**» y la 079 ya no cita líneas.
- **H5 (medio), arreglado.** Si de un nodo nuevo de un trozo reutilizado sale otro que se construye y no llega a la red junto al camino, el reutilizado también se construye y deciden las reglas de siempre (`RoadReuse.BuildWhatHoldsALooseRest`). Las tres filas de la 2.ª pasada y el trazo que solo pasa junto a R tienen test en los dos sentidos.

## Corrección de mi 2.ª pasada
Dije que ningún trazo de un solo tramo cambiaba frente a `main`. No era cierto: el barrido de la rama encontró 94 planos, algunos de un solo tramo, que `main` unía y la rama rechazaba, por quedar movidos a un nodo de R. Está arreglado: cuentan también las cuerdas dibujadas (`HasAChordAlong`).

## Comprobado en la 3.ª pasada
Ejecutado con ensamblados ya compilados; como `main`, un `TheGrass.Simulation.dll` cuyo `Roads`, `Geometry` y `data/` son idénticos a los de `main`.

| Barrido | `main` | Rama |
|---|---|---|
| El de la rama, 4.480 planos | 1.612 unidos, 692 sueltos, 2.176 rechazados | 0 sueltos; los 1.612 siguen unidos |
| Otro mío, 384 planos con ángulos, separaciones y finales distintos | 82 unidos, 12 sueltos, 290 rechazados | 85 unidos, 0 sueltos, 299 rechazados; ninguno empeora |

- **La tabla del test es fiel**: `JoinedBefore` coincide con `main` en los 4.480 planos.
- **Termina y no depende del orden**: cada vuelta quita al menos una reutilización y ninguna se repone; las de una vuelta se buscan todas antes de cambiar nada. Los diccionarios no se recorren.
- **Coste** de la vista previa (Debug, mediana de 15): con 15 trozos seguidos junto a R y uno que se aparta, 9,6 ms frente a 6,1 en `main`; con 4 y 8 trozos, 2,5 y 4,3 ms frente a 2,9 y 3,4. No es un problema.
- **Trazo paralelo a R sin tocarlo que después se aparta** (a 1,8 m, 1,5 m de ancho): partido en tramos sale Construible como camino propio, de extremo a extremo de lo dibujado. Es lo previsto en H5 para lo que no toca R.
- **`RoadReuse.cs`, 316 líneas**: una sola responsabilidad; no pide partirse.

## Lo que queda apuntado, con destino
- Un trazo que va junto a R y después se aparta se rechaza (`overlap` o `junction_angle`) si toca R, en vez de reutilizar la parte común: **historia 075** (TD-467, `Lista`).
- `RoadPlanEvaluator.cs` pasa de 400 líneas (TD-497): **historia 090**.
- CA-H079b5-5 y los 5 tests omitidos: **historia 079** (CA-H079-7d).
- Dos decisiones `[PREGUNTA: aplicada la recomendada]` en la ficha (qué es una rama; lo que sigue no queda suelto): para el usuario al cerrar la historia.

## Recuento de la 079: 7 archivos hoy y 5 con la 041, correcto
`PlanEndGroups.cs` sí hace falta: un nodo del plano puede acabar en el extremo libre que lo alcanza. Si CA-10 pide `RoadPlanTopology.cs`, pasa a su propia historia, como dice la ficha.

## Para la principal
- Orden: integrar este informe, la 079b-5, después la 041 y después la 079.
- Tabla de la épica al integrar: 079b-5 `Implementada`; 079 `Bloqueada (041)`, con la 041 y la 079b-5 en sus dependencias.
- La 075 debe recontarse: su ficha cita `FindReused` en `RoadPlanTopology.cs:300-313`, que ahora es `RoadReuse.Of`, y debe contar con `BuildWhatHoldsALooseRest`.
