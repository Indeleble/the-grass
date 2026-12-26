# Revisión previa: r863-herr-079 (`main...sesion/r863-herr-079`, `9e5467f4`)

> **Fecha**: 2026-12-26 · **Sesión**: r868 (solo lectura, sin compilar ni subagentes) · **Pasadas**: 1.ª completa (`05ae099d`), 2.ª sobre los arreglos (`9e5467f4`)
> **Historias**: herramientas 079b-5 (el trozo que sale de una unión no se reutiliza) y ficha de la 079 (recuento y bloqueo)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 1

H1, H2 y H3 están arreglados. Quedan H4 (etiqueta de la ficha, bloquea `integrar.ps1`) y H5, que es la deuda: ya pasa en `main`, pero es el defecto que esta historia quiere quitar y se arregla en el archivo que crea.

## Filtro sin modelo (worktree de la rama)
- `comprobar-premisas.ps1`, sin hallazgos; `validar-docs.ps1`, 0 errores y 0 avisos; `comprobar-historia.ps1 -Rama`, **1 problema** (H4).
- `comprobar-deuda.ps1`: EXACTAS TD-467 (historia 075) y TD-497 (historia 090), ambas M y con historia.
- El test va antes que el arreglo (`c91cf407`, `6d7715ba`) y el refactor en su commit (`1ac9a913`).
- He pasado los tests ya compilados de `CurveNodeBesideACrossingTests`: 108 pasan, 0 fallan, 5 omitidos (esperan a la 079). El resto de la batería, según la ficha.

## Hallazgos abiertos

### H4 · menor · abierto: la ficha de la 079b-5 no pasa `comprobar-historia.ps1`
`historia-079b-5-…md`, «Evidencias»: las etiquetas son «**Verde final de los arreglos**» y «**Verde final de la primera entrega**», y el script busca `Verde final**`. Dice «Evidencias sin "Verde final" rellenado», y con eso `integrar.ps1` para. Arreglo: una etiqueta `**Verde final**` exacta, con lo demás detrás.

De paso, en la ficha de la 079, CA-7b cita `RoadPlanJunctions.AddCurveCuts`, `:235-257`; hoy está en `:316`. Mejor sin líneas.

### H5 · medio · abierto: se reutiliza el tramo junto al camino y lo que sigue se construye suelto, sin aviso
`src/Simulation/Roads/RoadReuse.cs:128-139` (`IsABranch`). La cadena de trozos seguidos termina donde el siguiente se aparta del camino. Si alguna de sus cuerdas va a lo largo, se reutiliza entera, y el trozo que se aparta empieza en un nodo nuevo que no toca nada.

Ejecutado con los ensamblados compilados. Camino R recto y trazo de 1,5 m desde X, en mitad de R: recto, arco de 3 m de radio hasta quedar a pocos grados de R, y 15 m rectos. Un tramo por primitiva, como los mandará la 079:

| Trazo | Resultado en la rama y en `main` | El mismo en un solo tramo |
|---|---|---|
| 3 m a 25°, arco hasta 5°, 15 m | se aplica; camino nuevo suelto, empieza a 1,54 m de R | `NotBuildable`, `overlap` |
| 2,2 m a 35°, arco hasta 10°, 15 m | se aplica; suelto, a 1,76 m | `NotBuildable`, `overlap` |
| 1,5 m a 45°, arco hasta 5°, 15 m | se aplica; suelto, a 1,93 m | `NotBuildable`, `overlap` |

- Las clases son `Adjusted: reused_road`, `Adjusted: reused_road` y `Buildable`: el jugador ve un trazo válido y obtiene un camino sin unir al cruce.
- No es una regresión: la rama lo reduce. En los 124 planos partidos comunes de los barridos A y B, `main` deja 21 sueltos y la rama 11, todos ya sueltos en `main`.
- Hoy la herramienta manda el trazo entero y sale en rojo. Al integrar la 079 pasaría a aceptarse mal, y la 075, que parte la reutilización, va después. Ninguno de sus criterios cubre este caso.

**Arreglo propuesto** (sin ejecutar), en `RoadReuse.cs` y con test antes: una cadena no se reutiliza si uno de sus extremos es un nodo nuevo fuera del camino en el que sigue otro trozo del plano que se aparta. Los tres casos deberían dar `overlap`, como el trazo entero, o ser construibles si no tocan R. La misma regla vale para la cadena sin ningún extremo en R (un trazo que se arrima, va paralelo y se aparta). Tests: las tres filas, en los dos sentidos, y ese último caso; CA-3 y CA-6 siguen en verde.

## Hallazgos cerrados
- **H1 (medio), arreglado.** `HasAChordAlong` aplica el criterio de CA-H075-0 y `RunBeside` decide la cadena como una. Las cinco filas de la 1.ª pasada salen `reused_road` y se aplican, también escritas al revés.
- **H2 (menor), arreglado.** CA-H079b5-4 compara la clase y el conjunto exacto de motivos de los tres tramos.
- **H3 (menor), arreglado.** CA-7b usa `Propose`, `OnThePlan` y `PlanEndGroups`; la lista antigua de archivos ya no está y el hash es el vigente.

## Comprobado en el código nuevo
- **Frente a `main`**: ningún trazo de un solo tramo cambia (64 comparados). Los 10 planos partidos que `main` aceptaba y la rama rechaza dejaban un camino suelto en `main`: es una mejora.
- **Recorrido de la cadena**: termina siempre, también en un anillo o en un trozo que se cierra sobre sí mismo. Se corta en los nodos con más de dos trozos y en el cambio a pasarela. Los diccionarios no se recorren, así que el orden no influye.
- **Refactor**: `FindReused`, `WaysAlong` y `Probes` pasan a `RoadReuse` sin cambio de comportamiento.

## Recuento de la 079: 7 archivos hoy y 5 con la 041, correcto
Corrige mi 1.ª pasada, que daba 6 y 4. `PlanEndGroups.cs` sí hace falta: sin sitio en la red ni pie, `Candidates` ordena los puntos dibujados solo por si llevan `JoinedEnd`, y un nodo del plano puede acabar en el extremo libre que lo alcanza. Hacer antes la 041 sigue siendo lo correcto. Si CA-10 pide `RoadPlanTopology.cs`, pasa a su propia historia, como dice la ficha.

## Para la principal
- Orden: H4 y H5 en la rama, repaso, integrar la 079b-5, después la 041 y después la 079.
- Tabla de la épica al integrar: 079b-5 `Implementada`; 079 `Bloqueada (041)`, con la 041 y la 079b-5 en sus dependencias.
- La 075 debe recontarse: su ficha cita `FindReused` en `RoadPlanTopology.cs:300-313`, que ahora es `RoadReuse.Of`.
