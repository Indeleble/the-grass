# Revisión previa: r885-tests-rapidos

Diff `main...sesion/r885-tests-rapidos` (hasta `e7dd1846`, 8 archivos, solo tests). Sesión `r887-previa-r885`, solo lectura, 2026-12-26. **No se ha compilado ni ejecutado ningún test.**

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0

Nada apuntado para más tarde: los dos hallazgos se arreglan en la rama.

## Hallazgos

### 1. Medio: las etiquetas `Slow` de `Architecture` han quedado mal
`ForbiddenClockAndRandomTests.cs` (líneas 27, 62, 89, 113, 131, 144, 166, 201, 212, 245), `ForbiddenNumericApiTests.cs` (26, 56, 76, 116, 174, 189, 207, 219, 229, 249, 268, 293, 325, 340, 356) y `ForbiddenTextHashTests.cs` (17, 55, 68, 81, 90, 110).

Las 31 etiquetas existían porque cada caso escaneaba el ensamblado. Ahora se escanea una vez por lista de excepciones y, según `b0b4963f`, la carpeta entera (469 casos) baja de 303 s a 9 s. Ningún test llega a los «más de unos 10 s entre todos sus casos» de `sesiones.md`.

Escenario: un cambio en `ForbiddenApiScanner` que deje de ver `DateTime` o `float` pasa la batería rápida en verde, porque los casos que lo detectarían siguen excluidos con `Category!=Slow`.

Arreglo: quitar las 31 etiquetas.

### 2. Menor: el reparto en hilos queda escrito dos veces
`Geometry/CompoundJunctionTests.cs:573-595` (`Merge_AnyTwoJunctionsSharingAnAbsorbedRoad_NeverDisagree`) conserva su `Parallel.For`, su constante `Threads = 8` y el mismo comentario que ahora recoge `Geometry/Sweep.cs`. El código ya estaba; la rama añade el ayudante común y deja esta copia en un archivo que toca.

Arreglo: usar `Sweep.Check`, rellenando `fits[i]` dentro de la comprobación. El mensaje de fallo pasaría a ser el del primer caso, en vez del recuento y los cinco primeros; si se quiere conservar eso, se descarta con ese motivo.

## Comprobado y correcto
- **Casos y aserciones:** no se quita ningún `InlineData`, test ni aserción.
- **Sorteos:** en los cinco barridos convertidos, las llamadas a `Random` van en el mismo orden y ninguna queda dentro de los hilos. Las semillas y los filtros (`continue`) no cambian.
- **Recuentos:** `absorbed` y `fused` usan `Interlocked`. `cases.Count > 300` equivale al recuento anterior, porque cualquier fallo corta antes en `Sweep.Check`.
- **Fallo informado:** sigue siendo el del primer caso sorteado. Ahora se ejecutan todos los casos aunque uno falle. En el barrido de curva cerrada, `BuildOrReason` queda además dentro de `Record.Exception`.
- **Estado compartido:** no he visto estado mutable estático en `src/Simulation/Geometry` ni en `JunctionCatalog` (su diccionario solo se lee).
- **Caché de escaneos:** el resultado depende del ensamblado y del conjunto de excepciones, que es la clave. Nadie muta la lista devuelta. `ProductionAssembly_HasNoForbiddenUse` sigue llamando a `Scan` directamente sobre `Simulation` y `ModApi`.
- **Determinismo en SimCli:** `Run_SameSeedInTwoProcesses` compara la ejecución compartida con un proceso nuevo, y `Run_ThreeDays` no cambia. `--hash-each-step` sigue siendo un proceso aparte del que se compara. Ningún test altera las líneas compartidas.
- **`using`:** revisados leyendo, sin ninguno sobrante a la vista.
- **Deuda** (`comprobar-deuda.ps1`): solo CARPETA (TD-230, TD-368, TD-479); la rama no cumple sus disparadores.

## Sin verificar
- Que compile y las pruebas pasen: los commits no traen la salida de ninguna ejecución.
- La duración de los barridos de `Geometry` y de `SimCliProcessTests` tras el cambio: no hay medida, así que no juzgo sus etiquetas `Slow`.
