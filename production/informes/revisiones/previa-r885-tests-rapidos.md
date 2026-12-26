# Revisión previa: r885-tests-rapidos

Diff `main...sesion/r885-tests-rapidos` (hasta `c3e38c1a`, 8 archivos, solo tests). Sesión `r887-previa-r885`, solo lectura, 2026-12-26. Primera pasada hasta `e7dd1846`; repaso de `ae82a173` y `c3e38c1a`. **No se ha compilado ni ejecutado ningún test.**

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Nada apuntado para más tarde.

## Hallazgos (cerrados)

### 1. Medio: las etiquetas `Slow` de `Architecture` habían quedado mal. Arreglado en `ae82a173`
Con un escaneo por lista de excepciones, esas pruebas ya no llegan al umbral de `sesiones.md` y seguían fuera de la batería rápida. El commit quita las 31 etiquetas (10 en `ForbiddenClockAndRandomTests`, 15 en `ForbiddenNumericApiTests`, 6 en `ForbiddenTextHashTests`) y nada más. No queda ninguna `Slow` en `Architecture`.

### 2. Menor: el reparto en hilos estaba escrito dos veces. Arreglado en `c3e38c1a`
`Merge_AnyTwoJunctionsSharingAnAbsorbedRoad_NeverDisagree` usa `Sweep.Check`. Salen la constante `Threads`, el `Parallel.For` y `using System.Threading.Tasks`.
- Los casos se sortean igual y antes de los hilos; `fits[i]` se rellena dentro de la comprobación y el recuento por `LadderFit` no cambia.
- El fallo pasa a informar solo del primer caso sorteado, sin el total ni los cinco primeros. Es lo previsto en el arreglo propuesto y no afecta a qué falla.
- `System.Threading` sigue en uso (`Interlocked`); no queda otro `Parallel` en el archivo.

## Comprobado y correcto (primera pasada)
- **Casos y aserciones:** no se quita ningún `InlineData`, test ni aserción.
- **Sorteos:** en los barridos convertidos, las llamadas a `Random` van en el mismo orden y ninguna queda dentro de los hilos. Las semillas y los filtros (`continue`) no cambian.
- **Recuentos:** `absorbed` y `fused` usan `Interlocked`. `cases.Count > 300` equivale al recuento anterior, porque cualquier fallo corta antes en `Sweep.Check`.
- **Fallo informado:** sigue siendo el del primer caso sorteado. Ahora se ejecutan todos los casos aunque uno falle. En el barrido de curva cerrada, `BuildOrReason` queda además dentro de `Record.Exception`.
- **Estado compartido:** no he visto estado mutable estático en `src/Simulation/Geometry` ni en `JunctionCatalog` (su diccionario solo se lee).
- **Caché de escaneos:** el resultado depende del ensamblado y del conjunto de excepciones, que es la clave. Nadie muta la lista devuelta. `ProductionAssembly_HasNoForbiddenUse` sigue llamando a `Scan` directamente sobre `Simulation` y `ModApi`.
- **Determinismo en SimCli:** `Run_SameSeedInTwoProcesses` compara la ejecución compartida con un proceso nuevo, y `Run_ThreeDays` no cambia. `--hash-each-step` sigue siendo un proceso aparte del que se compara. Ningún test altera las líneas compartidas.
- **`using`:** revisados leyendo, sin ninguno sobrante a la vista.
- **Deuda** (`comprobar-deuda.ps1`): solo CARPETA (TD-230, TD-368, TD-479); la rama no cumple sus disparadores.

## Sin verificar
- Que compile y las pruebas pasen: los commits no traen la salida de ninguna ejecución.
- La duración de las pruebas de `Architecture` sin etiqueta (la cifra de 9 s es la de `b0b4963f`), la de los barridos de `Geometry` y la de `SimCliProcessTests`: no hay medida propia.
