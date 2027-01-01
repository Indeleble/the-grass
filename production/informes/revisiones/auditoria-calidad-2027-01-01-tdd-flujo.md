---
titulo: Auditoría de calidad — TDD, tests y flujo
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/informes/revisiones/hallazgos-abiertos.md
  - production/informes/revisiones/tiempos-2026-12-26.md
---
# Auditoría de calidad: TDD, tests y flujo (2027-01-01)
Sesión `r1308-auditoria-tdd`, solo lectura, sobre `7d17a9a70`. **No se ha compilado ni pasado ningún test**: todo sale de git, de las fichas, de los informes y de leer código.

## Resumen

| Apartado | Nota | En una línea |
|---|---|---|
| a1. Test antes que implementación | **Cumple** | 540 de 553 historias; un solo incumplimiento real en lógica, declarado en su ficha |
| a2. El test podía fallar por lo que dice la ficha | **En parte** | Bien en lo reciente; en lo antiguo, 243 fichas solo muestran `NotImplementedException` o «no compila» |
| a3. Refactors aparte y excepciones | **Cumple** | 320 commits `refactor`; las excepciones no son un coladero |
| b. Calidad de los tests | **En parte** | Aserciones fuertes y casos límite; fallan la cobertura sin medir, `Game` sin tests, los omitidos y los de tiempo |
| c1. Especificación y ADR antes | **Cumple** | 0 ADR citados sin aprobar |
| c2. Revisión independiente | **En parte** | Ninguna rama sin revisión, pero la de la principal anota hallazgos en 3 ramas de 21 y la independiente, en 183 de 204 |
| c3. Tope de 20 sin cerrar | **No** | Superado 7 días seguidos, otros 2 después y hoy (55) |
| c4. Revisión por módulo cada 8-10 | **No** | Ninguna desde el 2026-12-20; `obras-hidraulicas` lleva 61 historias |
| c5. Baterías y soaks | **En parte** | 29 baterías; un hueco de 4 días con 60 ramas de código y un PASS escrito a mano con 2 fallos |
| c6. Más de 6 archivos sin consultar | **En parte** | 34 de 280 historias pasan de 6; en varias se aplicó «la recomendada» |

**Lo más importante:** el TDD es real. El riesgo está en lo que no vigila ningún script: quién revisa, el tope, la revisión por módulo, los tests omitidos y el código sin cubrir.

## Muestra
- **Historial:** las 1.081 fusiones en `main` del 2026-12-11 al 2027-01-01, con todos sus commits; 458 tocan `src/`. Por historia, las 553 con número en el commit y `feat` o `fix` en `src/`.
- **Fichas:** las 871 `Hecha` o `Implementada`, con script; unas 15 leídas a mano, más los commits de las excepciones.
- **Revisiones:** los 341 `previa-*`. La comparación usa las 225 ramas con código en `src/` desde el 2026-12-20.
- **Tests:** 943 archivos y 9.190 métodos de `Simulation.Tests` y `Presentation.Tests`, con script; a mano, los sospechosos.
- **Límite:** los recuentos salen de expresiones regulares sobre textos sin formato fijo. Valen como orden de magnitud, sobre todo el número de hallazgos.

## a. TDD
### a1. Orden: cumple
De 553 historias, 540 tienen un `test(...)` antes del primer `feat` o `fix`. Miradas las otras 13:
- **Incumplimiento real: caminos 033.** `caea4258c` (57 líneas en `RoadPlanRamps.cs`) va antes que `e24e5faf9`. La ficha lo declara y demuestra el fallo a posteriori.
- **Parcial: herramientas 141.** `a7d9aa49a` metió en `src/Game` el cálculo de las piezas como si fuera dibujo; la revisión lo detectó y pasó a Presentation con test (`41a343393`).
- **Exentas o falsa alarma:** dibujo puro (017h, render 023b-2, 142c) y tests con el número de la historia vecina (caminos 036, obras 015f).
- **Arreglos sin test nuevo:** como mucho 30 de 309 `fix` y 5 de 627 `feat` en código con tests. Es un techo: cuenta también dos arreglos seguidos tras un mismo test. Ejemplo: `0a0ce213e` (montaje 046, 26 líneas).

### a2. Fallo inicial: en parte

| | Hasta el 2026-12-23 o sin fecha (536) | Desde el 2026-12-24 o sin cerrar (335) |
|---|---|---|
| Con aserción que falla | 114 (21 %) | 242 (72 %) |
| Solo `NotImplementedException` | 204 (38 %) | 13 (4 %) |
| Solo «no compila» | 39 (7 %) | **0** |

- El «no compila» ha desaparecido, y es justo lo que comprueba `comprobar-historia.ps1`. `NotImplementedException` no, y sigue pasando: obras 043 (43 de 44 tests fallan solo por eso), hidrología 052, vegetación 030.
- **Consecuencia:** ese fallo no prueba que la aserción distinga lo correcto de lo incorrecto. Un test flojo pasaría igual.
- **Buenos ejemplos:** herramientas 088d2b (6 aserciones y el test de guarda declarado como tal), hidrología 032a, vegetación 029.
- **Commits `test` con producción:** 528 de 1.264 tocan `src/`. En `03df413ec` son solo firmas vacías, como pide la norma. En `57513af72` (obras 052) el comando ya cambia a la versión 2 con código que funciona: el rojo cubre solo lo que falta.

### a3. Refactors y excepciones: cumple
- 49 de 320 `refactor` tocan también tests, lo normal al renombrar. No se ha mirado si alguno cambia comportamiento.
- `Visual` y `Datos` son 84 de 816 hechas, y solo 4 carecen de fallo inicial. No se usan para escapar del TDD.
- **Hueco:** `src/Game` (79 archivos, 11.031 líneas) no tiene proyecto de tests. La exención depende de que nadie deje ahí lógica, como pasó en la 141.

## b. Calidad de los tests: en parte

- 9.190 métodos, con unas 10.200 `Assert.Equal`. Solo 67 (0,7 %) se quedan en `NotNull`, `NotEmpty` o `IsType`.
- Sin librerías de dobles: 139 dobles escritos a mano en 943 archivos. Lo habitual es montar la partida o un mundo pequeño.
- Casos límite de verdad: `SoilStepTests.cs:210-262` prueba negativos, rangos y rejilla ajena, y que no se mueve agua.
- Los criterios se siguen hasta el test: 1.622 menciones a `CA-H…`.
- De los 24 métodos sin aserción visible, los leídos la delegan en un ayudante o son medidas `Explicit`, que no corren en la batería.

**Mal**
1. **Nadie mide qué código queda sin probar.** No hay cobertura ni mutación en ningún proyecto. 184 de 989 archivos de `Simulation`, `Presentation`, `Content` y `ModApi` no aparecen por su nombre en los tests; entre ellos `PlanHistory.cs` (476 líneas), `CurveBranches.cs` (502) y `WaterSaving.cs` (420). Puede que se prueben indirectamente: no se sabe.
2. **Omitidos que nadie vigila.** Hay 5 `Skip`. El de `CurveNodeCrossTests.Network.cs:188` espera a herramientas 083, que figura `Bloqueada` por `r863`, integrada el 2026-12-26 (`f3625e1a0`). Los 4 de `ChannelNarrowTests.cs` son límites conocidos, con su motivo.
3. **Tests de tiempo inestables.** Las 4 baterías FAIL (26, 27-c, 27-d y 29-e) cayeron solo por ellos: `PlanTriangulationSpeedTests` y `HerbaceousPublisherCostTests`. `DitchFieldTimeTests` falló también en r1284. Un rojo que se repite sin motivo enseña a no mirar los rojos.
4. **Tests de cruce escasos.** La regla 5 pide una historia por módulo con estado compartido; solo 6 fichas hablan de ellos y 2 están dedicadas a acequias (obras 031 y 032).
5. **Lentos sin etiqueta: no se puede saber.** No se guarda la duración por test (ya lo decía `tiempos-2026-12-26.md`).

## c. Flujo
### c1. Especificación y ADR: cumple
Ninguna de las 871 fichas cita en su cabecera un ADR sin aprobar. Los 4 ADR con commits en `src/` que los nombran se aprobaron el mismo día o antes. 28 fichas recientes no nombran especificación en la cabecera; no se ha mirado si les hacía falta.

### c2. Revisiones: en parte
Desde el 2026-12-20, ninguna rama con código entró sin `previa-*` ni con código posterior a su última revisión. La diferencia está en quién revisa:

| Ramas con código en `src/` | Ramas | Con algún hallazgo | Con serio o medio | Líneas de `src/` tocadas |
|---|---|---|---|---|
| Independiente, simulación | 134 | 119 (89 %) | 75 (56 %) | 56.630 |
| Independiente, solo presentación | 70 | 64 (91 %) | 37 (53 %) | 23.882 |
| **Principal, solo presentación** | 18 | **2** (r1085, r1132) | sin gravedad anotada | 6.262 |
| **Principal, con `src/Content`** | 3 | **1** (r1123) | sin gravedad anotada | 234 |

- Con el mismo tipo de código, 91 % frente a 11 %, y de las 3 con algo, dos se deben al especialista de sombreadores. Las ramas no son iguales y puede que la principal arregle sin anotarlo, pero entonces no queda rastro.
- **No es solo dibujo:** r1278 (016b) y r1287 (016c) cambian `DitchToolFeed`, `DitchPlanController` y `ToolPlan`. En esa misma zona, las independientes hallan defectos: r1264 (016a), 2 medios; r1281 (015i), 2 medios.
- **Hallazgo apuntado y no contado:** `previa-r1301-043.md` deja para la 045 «llevar el 0,3 del pie a `data/`» con «Deuda solucionable pendiente: 0». El valor entra como parámetro, así que es leve, pero el cero no dice lo que hay.
- **Regla ambigua:** r1123, r1217 y r1088 tocan `src/Content` (28, 4 y 4 líneas), que exige revisión independiente «sea cual sea su tamaño»; pero son enlaces de datos de presentación, que la misma regla 7 deja a la principal.
- **A favor de la principal:** prueba en el juego y escribe lo que no ha probado. Complementa a la lectura independiente, no la sustituye.
- **Lo que evita la independiente:** r1196 (obras 052), una lista sin inicializar que paraba la cola de comandos de la partida, con sus tests en verde.
- 91 fichas `Hecha` no tienen sección de revisión; las que llevan fecha son anteriores a la norma.

### c3. Tope de 20 sin cerrar: no
Sin cerrar al final del día: 24 (19-dic), 35, 52, 64, 78, 87 (24-dic), 74; 1 tras el lote del 26; 51 y 77 (28 y 29); 27, 44 y **55 hoy** (41 de `obras-hidraulicas`). Se siguió integrando código todos esos días. `contar-historias.ps1 -Tope 20` avisa, pero nada lo llama.
**Consecuencia:** cierres enormes (125 historias el 26, 75 el 30) donde el usuario no puede mirar cada una; `estado.md` dice que las visibles se cerraron «sin verlas».

### c4. Revisión por módulo cada 8-10: no
Hay diez informes el 2026-12-19 y dos retrospectivas el 20. Después, ninguna, con unas 280 historias más. `obras-hidraulicas` suma 20 hechas y 41 implementadas sin ninguna.
**Consecuencia:** cada revisión ve su diff y nadie mira el conjunto.

### c5. Baterías y soaks: en parte
- **Hueco** del 2026-12-19 (`cc04f63f`) al 23 (`8c3fa3f8`): 236 fusiones, 60 con código o datos. Ahora van 17 desde la última.
- **PASS a mano:** `2026-12-27-bateria-e.md` dice PASS con 3.169 de 3.171 en verde y Simulation (en verde) heredada de la batería d, que fue FAIL por Presentation. Lo decidió el usuario y está explicado, pero `cerrar-lote.ps1` solo busca la palabra PASS, y con ella se cerraron 20 historias.
- **Omitidos ocultos:** la del 31 apunta «864/869, 0 con error» y PASS, sin decir que 5 no corrieron.
- **Soaks:** 6 informes; no se ha cruzado cada uno con las historias que lo exigían.

### c6. Más de 6 archivos: en parte
34 de 280 historias desde el 2026-12-20 pasan de 6 archivos entre `src/`, `data/` y `tools/`; 5 pasan de 10. Consultadas: obras 054 (con el usuario) y 014 (con la principal). Sin consultar: herramientas 089b lo reconoce («sin usuario delante para consultarlo») y caminos 040 aplicó «la recomendada» con 10. La regla pide parar, y una sesión sin ventana no puede preguntar.

## Qué se hace cumplir solo

| Regla | Quién la vigila | Hueco |
|---|---|---|
| Godot fuera de Simulation, documentos aprobados, reclamos | Hooks al editar | Solo ven `Edit` y `Write`; lo escrito desde la shell no. Godot tiene además un test |
| Test antes que implementación | `integrar.ps1` | Mira el primer `test` de la **rama**, no de cada historia (93 ramas llevan varias) |
| Fallo inicial con aserción | `comprobar-historia.ps1` | Acepta `NotImplementedException`; y «actual» en español cuenta como aserción |
| Revisión aprobada y 0 hallazgos | `integrar.ps1` | No mira quién revisa ni si hay simulación; si falta la línea «Hallazgos abiertos», pasa |
| Batería en verde para cerrar | `cerrar-lote.ps1` | Basta la palabra PASS |
| Tope de 20, revisión por módulo, 6 archivos | **Nadie** | Buena voluntad: son las que se incumplen |
| Omitidos, cobertura, duración de los tests | **Nadie** | No hay dato |

Patrón claro: **lo que para `integrar.ps1` se cumple casi al 100 %; lo que solo está escrito, no.**

## Medidas, por orden

**Scripts, sin gasto de tokens**
1. `integrar.ps1`: **parar** con 20 o más sin cerrar si la rama trae código (`contar-historias.ps1 -Tope 20`), con una opción para saltarlo tras preguntar.
2. `integrar.ps1`: si la previa dice «revisión de la principal», parar cuando la rama toque `src/Simulation`, `src/ModApi`, `src/WaterGpu` o SimCli; `src/Content`, cuando el usuario aclare la regla. Exigir también la línea «Hallazgos abiertos: 0».
3. `comprobar-historia.ps1`: rechazar el fallo que solo sea `NotImplementedException`, quitar «actual» suelto y mirar el orden **por historia** (el número del commit).
4. `integrar.ps1`: avisar con más de 6 archivos de producción si la ficha no dice quién lo aprobó.
5. `registrar-bateria.ps1`: escribir los omitidos y guardar el `.trx`. Con él salen los lentos sin etiqueta y las duraciones.
6. Script nuevo de omitidos: cada `Skip` cita una historia, y avisa si está hecha o si lo que la bloqueaba ya se integró.
7. `contar-historias.ps1`: avisar cuando un módulo sume 10 historias desde su última revisión.

**Cambios de trabajo**
8. Sacar los tests de tiempo de la batería a una tanda aparte, a solas y con la máquina libre.
9. Medir la cobertura una vez por semana junto a la batería. Es una dependencia nueva: la decide el usuario.

**Con gasto de tokens, por este orden**
10. Revisión independiente de `obras-hidraulicas`, antes de cerrar sus 41 historias. Incluye las ramas que aprobó la principal: r1278, r1284, r1287, r1290, r1292, r1297 y r1301.
11. Limitar la revisión de la principal a `src/Game`, textos y documentos; con lógica en `src/Presentation`, independiente. **Cambia una decisión del usuario del 2026-12-28.**
12. Desbloquear herramientas 083 y probar su test omitido.
