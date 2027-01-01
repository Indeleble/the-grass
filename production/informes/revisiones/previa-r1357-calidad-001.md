# Revisión previa: sesion/r1357-calidad-001 (calidad-de-codigo 001, test de tamaños con línea base)

> **Fecha**: 2027-01-01 · **Revisor**: sesión r1359-revision-001 (independiente, Opus) · **Diff**: `main...sesion/r1357-calidad-001`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0
Commit revisado: 5d708d50763e928a2f224f605a22ebdafad563ba

## Repaso de los arreglos (sesión r1361-repaso-001, independiente, 2027-01-01)
Leído `3b435c21c..5d708d507`: los cuatro commits propios; el resto es `main`, que entró sin conflictos. Los seis hallazgos están cerrados:
1. **Cerrado**: toda cifra distinta de la apuntada falla, y al bajar el fallo da la línea nueva. Probado con `WorkOrders` apuntado a 2000 y a 1000.
2. **Cerrado**: se miden las lambdas de un inicializador (campo, evento, propiedad, argumentos del constructor base) y los parámetros de toda lambda; las líneas no se cuentan dos veces.
3. **Cerrado**: todos los fallos nombran el archivo, y los dos de un cambio de nombre dicen que se cambie la clave y se conserve la cifra.
4. **Cerrado**: `checked`, `@archivo.cs` y `#2` separan las claves.
5. **Cerrado**: `delegate`, indexador y sentencias de nivel superior se miden.
6. **Cerrado**: una línea fuera de orden falla.

**Pruebas**: con una sonda desechable (retirada), 14 textos de C# dan la clave y la medida esperadas, salvo la primera excepción de abajo; volver a medir los 1093 archivos da las 391 líneas exactas. Los 60 tests de la historia pasan. Rápidas de la solución: 4226 y 12744 pasan, 1 omitida, 0 fallan, sin avisos. Premisas, historia y `git diff --check`, limpios. Tests aflojados: solo `size-baseline.txt`, ya explicado abajo. Deuda: TD-479 y TD-524, por carpeta. El commit de tests va antes que el del escáner.

**Descartado, con motivo** (no hay ningún caso en `src/` ni `tools/`, y arreglarlo complicaría el escáner sin ganar nada):
- Si un programa sin clase empieza por una función local con atributo, la línea del atributo cuenta en la medida del programa (43 en vez de 42). La de la función es correcta.
- Dos tipos `file` iguales en archivos del mismo nombre y distinta carpeta seguirían sumando: separarlos obligaría a poner la ruta en la clave, contra CA-H001-4.

---
Lo que sigue es la primera revisión, sobre `3b435c21c`, con 6 hallazgos entonces abiertos.

La deuda eran los seis hallazgos; no había otra. Ninguno es serio, y los huecos del escáner no esconden hoy ningún caso real de `src/` ni `tools/`. Los números de línea son de `tests/Simulation.Tests/Architecture/CodeSizeScanner.cs`, salvo que se diga otra cosa.

## Hallazgos
1. **[MEDIO] Lo que encoge puede volver a crecer** (281; `CodeSizeTests.cs:181` lo da por bueno).
   - Si `WorkOrders` baja de 1226 a 900 y nadie toca su línea, el test pasa; después puede volver a 1226 y también pasa.
   - Cumple la letra de CA-H001-3 y está en «Decisiones propias», pero la épica cuenta con cifras que bajan (019 a 022 y su criterio de cierre) y nada lo vigila.
   - Arreglo: que falle también con una medida menor que la apuntada y diga la cifra nueva. Invertir `Baseline_ShrunkButStillOver_Passes`.
2. **[MEDIO] Las lambdas fuera de un método no se miden** (`HasBody`, 91; `SignatureOf`, 102).
   - `Action F = () => { … }` con 60 líneas en un campo, o en el inicializador de una propiedad, no da ningún aviso. Basta pasar un método a campo para librarse del límite. Dentro de un método sí cuentan en las líneas de este.
   - Una lambda de 5 parámetros tampoco avisa, ni dentro de un método.
   - Arreglo: medir la lambda de un inicializador con la clave del campo o propiedad, y los parámetros de toda lambda. Hoy no hay ningún caso: la línea base no cambia.
3. **[MEDIO] El fallo no dice del todo qué hacer** (284, 290, 307).
   - Ningún mensaje nombra `tests/Simulation.Tests/Architecture/size-baseline.txt`: «Delete the line» no dice de qué archivo.
   - Renombrar un método apuntado, cambiarle un parámetro o moverlo de espacio de nombres da dos fallos: «Make it smaller» para el nombre nuevo y «Delete the line» para el viejo. Nadie dice que, si es el mismo código, se cambia la clave y se conserva la cifra. Les pasará a las historias que mueven código (019 a 027).
   - Arreglo: nombrar el archivo y explicar el caso del cambio de nombre, con test del texto.
4. **[MENOR] Dos declaraciones con la misma clave se mezclan** (54-63, 181, 218).
   - Dos funciones locales con el mismo nombre en bloques distintos de un método, o `operator +` y `operator checked +`: solo cuenta la mayor (40 y 50 líneas dan un aviso, el de 50).
   - Dos clases `file` con el mismo nombre en archivos distintos se suman: dos de unas 200 líneas dan 404, un **falso positivo**. Hoy no hay tipos no parciales con nombre repetido.
   - Arreglo: añadir `checked` a la clave, separar los tipos `file` por archivo y numerar las funciones locales repetidas.
5. **[MENOR] Otras firmas y cuerpos sin medir** (91-109): un `delegate` o un indexador de 5 parámetros, y las sentencias de nivel superior de un programa (100 líneas, sin aviso). Hoy no hay ninguno. Medirlos, o escribir en la ficha que quedan fuera.
6. **[MENOR] Nada comprueba el orden de `size-baseline.txt`** (CA-H001-3, «en orden estable»). `SizeBaseline.Format` (260) solo lo usa su propio test. Una línea fuera de sitio pasa y complica los choques entre ramas.
   - Arreglo: comprobar el orden del archivo. Si en vez de eso se compara el archivo con `Format(Scan(...))`, se cierran a la vez este y el 1, y el fallo puede dar las líneas exactas.

## Comprobado y correcto
Con una sonda desechable sobre el escáner de la rama (retirada, no está en ningún commit):
- **Parciales**: suman entre archivos, con las clases anidadas incluidas en la que las contiene. `WorkOrders` suma sus 7 archivos.
- **Anidadas y genéricas**: clave propia (`O`1.I`). **Sobrecargas**: una clave cada una, por los tipos de los parámetros.
- Constructores, estáticos, finalizadores, miembros explícitos de interfaz, accesores de propiedad y de evento: se miden.
- **Línea base**: las 391 líneas coinciden exactamente, en cifras y orden, con volver a medir los 1093 archivos. Crecer, una línea que sobra, repetida o mal escrita fallan.
- **Lectura**: ningún archivo da error de sintaxis con Roslyn 4.13. Código a mano saltado por el filtro de generados: ninguno. El código tras `#if TOOLS` y `#if DEBUG` se mide.
- **Paquete**: solo en `Simulation.Tests.csproj`, con la aprobación citada.

## Filtro sin modelo y pruebas
- `comprobar-premisas`, `comprobar-historia -Rama` y `git diff --check`: limpios. Deuda: TD-479 y TD-524, solo por carpeta.
- `comprobar-tests-aflojados`: un aviso, `size-baseline.txt` (+391). **Explicado**: el archivo es nuevo y recoge lo que ya había; no afloja nada.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: 4226 y 12718 pasan, 1 omitida, 0 fallan. Lentas y hash: no aplican, solo cambian tests.
- TDD: `c5d026b1e` lleva los tests con el escáner vacío, antes de `8fd0d4aab`; el fallo inicial es por aserción.

## Para la principal
- La línea base está al día con el `main` actual. Si `r1355` entra antes, hay que volver a medir, como dice la ficha.
