# Revisión previa: r1362-calidad-002 (calidad-de-codigo 002)

> **Fecha**: 2027-01-01 · **Revisor**: sesión independiente `r1364-revision-002`, solo lectura
> **Repaso**: 2027-01-01, sesión independiente `r1368-repaso-002`, solo los arreglos (`7062eb207`, `a88338a24`, `f3ecd10ec`)
> **Alcance**: `git diff main...sesion/r1362-calidad-002` (4 commits; solo tests y la ficha)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0
Commit revisado: f3ecd10ec5288ef1ee39b630c5eef5617f84f61a

## Repaso de los arreglos
Los cuatro hallazgos están cerrados y los arreglos no traen defectos nuevos.
1. **Usos sin nombre de tipo: cerrado.** `Of` cuenta `new()` y `Named` el tipo que declara cada miembro; seis casos de test. La lista recoge `Publication -> Resources 1`. Los cruces totales son ya 180, 12 y 14, los mismos que dio la sonda de la primera ronda. Lo que queda fuera (tipos que solo pasan por una expresión, indexadores, operadores y conversiones) está en la ficha; lo primero lo fijan dos casos de test.
2. **Mensajes: cerrado.** Explican qué hacer si un archivo cambió de carpeta y que, al cerrarse un círculo, sobra el uso recién añadido. Un test para cada texto.
3. **Tipo parcial: cerrado.** Comentario corregido y test que fija la regla.
4. **Límite de `Game`: cerrado.** Escrito en `FolderCyclesTests` y en la ficha.

**Comprobado en el repaso:**
- **Con `main` fusionada (`62d72c61c`, con calidad 059), sin commit y deshecha después:** `FolderCyclesTests`, 44 pasan; todo `Architecture`, 620 pasan; 0 fallan, en Debug y con las lentas. La 059 no cambia ninguna cifra.
- **Fallo inicial:** los tests de `7062eb207` sobre el código anterior dan los 9 fallos por aserción que dice la ficha.
- **Sonda fuera del repositorio:** enlazar `Game` con `GodotSharp` 4.7.2 da los mismos cruces y archivos, así que hoy el límite del punto 4 no pierde nada.
- **Filtros:** `comprobar-historia` y `validar-docs`, sin problemas; `comprobar-deuda`, solo TD-479 por carpeta, sin relación. `comprobar-tests-aflojados` avisa de la lista nueva (137 líneas): las 15 cifras que suben y la línea que entra salen de medir mejor, porque la rama no toca `src/`.
- No he repetido la batería rápida entera.

Lo que sigue es la primera ronda, sobre `e3c24dabd`.

## Filtro y pruebas
- Con los tests de la rama sobre el código de `main` (`69df125b8`): `Simulation.Tests`, `FullyQualifiedName~Architecture`, en Debug y con las lentas: 608 pasan, 0 fallan. No he repetido la batería rápida entera.
- `comprobar-historia`: sin problemas. `comprobar-premisas` (sobre `main`; la rama no toca `src/`): sin hallazgos. `comprobar-deuda`: solo TD-479, por carpeta; su archivo no se toca.
- El test va antes que la implementación, con fallo por aserción, y el refactor de `BaselineLines` va aparte y no cambia el comportamiento.
- **Sonda temporal (borrada):** el mismo grafo, añadiendo `new()` sin tipo, el tipo que declara cada miembro usado y el tipo de cada expresión. `Game` se enlazó además con `GodotSharp` 4.7.2.

| Ensamblado | Cruces de la rama | Cruces de la sonda | Usos (cruce y archivo) que pierde | Usos inventados |
|---|---|---|---|---|
| Simulation | 178 | 180 | 61 | 0 |
| Presentation | 12 | 12 | 1 | 0 |
| Game | 14 | 14 | 1 | 0 |

Los círculos salen iguales en los tres. Es un máximo: la sonda cuenta también tipos que solo pasan por una expresión.

## Hallazgos
1. **Medio. Se pierden los usos que no escriben el nombre del tipo** (`FolderGraph.cs:176-195`, `Of` y `Named`). Solo se miran nombres que se enlazan a un tipo, a un constructor o a un método de extensión. Quedan fuera `new(...)` sin tipo y los miembros de un tipo ajeno (`a.B.C`).
   - **Cruce ausente de la lista, y dentro del círculo:** `Publication -> Resources`. `Publication/PublishedEarthworks.cs:114` crea un `SiteId` (de `Resources/ResourceSites.cs:10`) con `new(stockpile.Site)`.
   - **Otro cruce ausente, hoy fuera del círculo:** `Settlers/Needs -> Time` (`NeedsStepProcess.cs:33`, `context.StartDate.SecondOfDay`).
   - **Escenario:** alguien añade un uso así entre dos carpetas del círculo y el test sigue verde. También puede declarar roto un círculo que sigue ahí. Incumple CA-H002-2 («uso real de tipos, también sin `using`»).
   - **Arreglo:** contar el tipo de `ImplicitObjectCreationExpressionSyntax` y el `ContainingType` de métodos, propiedades, campos y eventos; un caso de test para cada uno; regenerar la lista. Si el tipo de las demás expresiones se deja fuera, decirlo en la ficha.
2. **Medio. El fallo manda quitar el uso cuando lo correcto es otra cosa** (`FolderGraph.cs:110-124`, `Failure`).
   - **Mover un archivo:** las historias 023 a 035 mueven archivos de carpeta. La 024 lleva tres de `Geometry` a `World/Terrain`; los que usen geometría suben `World/Terrain -> Geometry` y el test dirá «Remove the new use». La 027 puede subir igual los cruces de `Session`. La lista de tamaños sí explica el cambio de nombre (`Renamed`); esta no.
   - **Cerrar un círculo nuevo:** con A→B y B→C ya existentes, añadir C→A da tres fallos iguales, todos con «Remove the use». No distingue el nuevo de los dos antiguos, que son legítimos.
   - **Arreglo:** añadir al mensaje qué hacer si un archivo ha cambiado de carpeta (pasar su cuenta de una línea a otra, sin usos nuevos) y avisar de que, si salen varios cruces sin línea, el que sobra es el que se acaba de añadir. Un test para cada texto.
3. **Menor. Tipo parcial en varias carpetas: comentario confuso y sin test** (`FolderGraph.cs:128-131`). Dice «unless one is its own», pero si una parte está en la carpeta propia se siguen contando las demás. Hoy no hay ningún tipo repartido así. Arreglo: corregir el comentario y añadir un caso de test que fije la regla.
4. **Menor. No se dice en el código por qué `Game` no está en `Sources_AreBoundWithoutErrors`** (`FolderCyclesTests.cs:40-51`). Un método de extensión sobre un objeto de Godot, o un `var` que venga de Godot, se perdería sin aviso. Hoy no pasa: con `GodotSharp` salen los mismos 14 cruces, y el único archivo que falta es del hallazgo 1. Arreglo: un comentario con el límite.

## Comprobado, sin defecto
- **`using`, nombres completos y parciales, alias, genéricos, arrays y `var`:** se enlazan con el compilador. Un `using` de espacio de nombres no cuenta; `using static` sí. Comentarios, `cref` y textos no cuentan.
- **Carpetas:** salen de la ruta del archivo, con dos niveles. `bin`, `obj` y el código generado quedan fuera.
- **Círculos:** son los grupos de carpetas que se alcanzan entre sí; correcto también con dos círculos unidos en un solo sentido.
- **Lista:** falla con un cruce nuevo, con más o menos archivos, con una línea que sobra y con líneas repetidas, mal escritas o desordenadas.
- **Límite aceptado por CA-H002-4:** se compara el número de archivos, no cuáles son. Cambiar un archivo por otro en el mismo cruce no falla.

## Aviso de `comprobar-tests-aflojados`
`folder-cycles-baseline.txt: linea base cambiada (-0 +136 lineas)`. No afloja nada: el archivo es nuevo y recoge los cruces que ya existían (Simulation 127, Presentation 5, Game 4). Antes no los vigilaba ningún test, y la rama suma 23 aserciones y 39 casos. El test no puede impedir que alguien suba una cifra a mano; en ese caso volverá a salir este aviso, y el revisor debe pedir el motivo. Al arreglar el hallazgo 1, la lista crecerá una vez por medir mejor, no por código nuevo.

## Para la principal
- Nada pendiente: el cruce con `r1363-calidad-059` ya está comprobado en el repaso.
