## Revisión independiente: hidrología 002, 003 y 004 (`sesion/r5-hidrologia`)

**Veredicto**
- **002 (estado y contratos): aprobada.** No he encontrado nada que la bloquee.
- **003 (planificador de subpasos): aprobada.** He recalculado a mano el vector dorado (31, 98 y 240 subpasos para láminas de 0,05, 0,5 y 3 m) y coincide con agua-nucleo §4.
- **004 (núcleo de superficie de la gemela): aprobada con cambios.** No hay errores de cálculo ni de conservación. Hay una regla de ADR-0004 incumplida, dos tests flojos y tres desviaciones de la especificación que debe decidir el usuario.

**Comprobaciones hechas**
- La ecuación de la cara coincide con la de los prototipos `IntWater.cs` (spike-agua-fotogramas-optimizacion) y `Solver.cs` (spike-remedio-agua), línea a línea:
  - inercia local de de Almeida–Bates, con la fricción h^(7/3) y el |q| viejo;
  - la difusión θ con los vecinos en la misma dirección (el propio caudal en el borde);
  - el tope de 1/4 del donante, también en unidades enteras;
  - el resto por cara.
- Signos y unidades correctos: 1 unidad son 0,025 mm de lámina, y el tope en caudal equivale exactamente a 1/4 del agua del donante.
- **Conservación:** es estructural. Cada cara mueve un único entero; una celda nunca baja de 0, porque cuatro cuartos truncados suman como mucho su agua y el resto nunca invierte el signo del movimiento.
- **Determinismo:** el orden de las celdas no cuenta (se lee la copia vieja y se escribe la nueva). `DetMath.Pow` queda dentro de su dominio porque la lámina está por encima de la mínima y la raíz cúbica se reduce por 8. No hay iteración de `Dictionary`.
- **Medido con un test temporal (ya borrado):**
  - Al trasponer el mapa (x↔z) el resultado es idéntico.
  - Una cuenca simétrica con dos labios iguales desborda en espejo exacto: 17 975 unidades a cada lado, celda a celda.
- **Tests:** los 173 tests del filtro Water pasan. El árbol queda limpio.

## Hallazgos

1. **Media: incumple ADR-0004 D10.**
   - Dónde: `src/Simulation/Water/SurfaceFlux.cs:89` (`(int)Math.Truncate(due)`) y `:95` (`(int)((due - units) * RemainderScale)`).
   - D10 exige pasar de `double` a entero solo con una función que compruebe el rango, y aquí hay conversiones directas. Ninguna entrada actual se sale de rango, porque el tope limita `due` a unos 5·10⁸, así que hoy no hay error. Pero la regla se incumple y el test de arquitectura no lo detecta.
   - Corrección: usar `DetMath.ToInt64Checked`, y añadir al escáner la prohibición de `conv.i4` sobre `double` si se quiere que lo vigile.
   - Cuándo: antes de la historia 005.
2. **Media: el test de CA-08b no prueba nada del método.**
   - Dónde: `tests/Simulation.Tests/Water/CpuWaterSolverFlowTests.cs:88-98`.
   - «Mismo resultado en dos ejecuciones» lo cumple cualquier implementación determinista, también una sesgada hacia un lado.
   - Corrección: comprobar el espejo exacto (izquierda == derecha invertida, celda a celda) y la trasposición en 2D. Las dos cosas se cumplen hoy.
   - Cuándo: junto con la decisión del punto (3).
3. **Baja: el test de guardar y cargar no compara el resto.**
   - Dónde: `CpuWaterSolverFlowTests.cs:265-276` (`AssertSameState`).
   - Compara agua y caudal, pero no el resto. Una exportación que perdiera el resto solo se detectaría de rebote, si llega a mover una unidad.
   - Corrección: comparar `RemainderAt`, que ya es accesible.
   - Cuándo: con el hallazgo 2.
4. **Baja: la tolerancia de CA-01b es frágil.**
   - Dónde: `CpuWaterSolverFlowTests.cs:20` y `:64`.
   - El test solo mira el paso 120. La onda medida no decae: 97, 112, **132** (paso 480), 30 y 54 unidades (paso 1920, unas 32 h). El máximo ya visto, 3,3 mm, se queda a 28 unidades del límite de 160.
   - Corrección: medir el máximo a lo largo de un horizonte largo y fijar la tolerancia en `pruebas.md`, no solo en el test.
   - Cuándo: con la decisión del punto (1).
5. **Baja: el ε_h de `pruebas.md` es inalcanzable.**
   - El ε_h = 1e-6 m de CA-01b es menor que la unidad mínima de lámina (2,5e-5 m), así que no se cumple ni sin resto.
   - Corrección: que la principal lo cambie con /propagate-design-change.
   - Cuándo: ya.
6. **Menores, apuntar como deuda:**
   - `RequestSheet` de un paso ya pasado se ignora sin avisar.
   - `Load` a mitad de paso descarta los subpasos pendientes sin avisar.
   - Los resúmenes se acumulan si nadie los recoge (ya anotado; disparador: historia 008).

## Los tres puntos para el usuario

**(1) Conservar el resto por cara, con onda y tolerancia de 4 mm. Recomiendo conservarlo.**
- Es el método con el que se midió la fidelidad en los prototipos (IoU, picos) y el que usa el núcleo de GPU (`GpuIntWaterFused.cs`). Quitarlo invalida esas medidas y deja una zona muerta: truncar cada subpaso a unidades enteras corta el flujo lento de láminas de pocos milímetros en pendientes suaves.
- Lo que ha medido la sesión no es ruido de redondeo. Es un seiche: una oscilación lenta de toda la lámina, en diagonal, de unos 0,75 a 3,3 mm, que no se amortigua en 32 h de juego. La fricción cuadrática se anula con caudales pequeños y θ solo amortigua las ondas cortas. Sin resto desaparece porque la zona muerta lo frena, no porque sea más fiel.
- Que se decida conscientemente, y por escrito: «en llano el agua queda horizontal a ±2 mm, no quieta». Esa tolerancia va en `pruebas.md` (punto 4).
- Si en algún momento molesta (para dormir trozos o en el render), que se busque un amortiguador con un spike, no quitando el resto.

**(2) El resto como estado nuevo que hay que guardar y meter en el hash.**
- Si el resto se mantiene entre pasos, tiene que guardarse y entrar en el hash, porque D16 lo exige. Eso supone:
  - actualizar agua-nucleo §2 y el formato de guardado;
  - añadir a la memoria de GPU unos 32 MB a 4 km (unos 128 MB a 8 km), que el presupuesto no cuenta;
  - convertir entre las dos representaciones: la GPU lo guarda en `float` y la gemela en coma fija de 2⁻³⁰.
- **Alternativa recomendada, sin medir:** poner el resto a 0 al empezar cada paso del mundo. Exportar y cargar solo ocurre entre pasos, así que no habría estado nuevo ni cambio de guardado ni de hash. Se perdería como mucho una fracción de unidad por cara cada 60 s, una zona muerta de unos 8·10⁻⁷ m²/s, despreciable.
- Antes de decidir hay que medirlo: es un test de una tarde (CA-01a, CA-01b y las cuencas con y sin el reinicio). Si la fidelidad no cambia, mejor eso. Si cambia, guardar y meter en el hash.

**(3) CA-08b, desborde con dos labios iguales. Recomiendo cambiar `pruebas.md`.**
- «Sale por el primer labio en el orden de celdas» es físicamente falso, y un solver 2D explícito e independiente del orden no puede cumplirlo.
- Hoy el solver es exactamente simétrico, así que el criterio correcto es: «con dos labios iguales y terreno simétrico, el desborde es un espejo exacto y es determinista». Se prueba con el hallazgo 2.

## Qué no he revisado
- Rendimiento a 4 km.
- La fidelidad frente a la 2D de referencia.
- El retardo R = 8 con resúmenes reales.
- La batería completa de tests (solo el filtro Water).
- `dotnet format`.
- Los documentos de las historias, más allá de lo citado.
- ADR-0008, salvo el uso de `GridShape`.

## ¿Es Sonnet suficiente para el núcleo del agua?
No he encontrado errores de cálculo, de conservación ni de determinismo que indiquen que Sonnet no da la talla. La física, las unidades y la simetría son correctas, y el código es fiel al prototipo.

Los fallos son de criterio, no de cálculo:
- decidió sola tres desviaciones de la especificación aprobada: la tolerancia relajada de CA-01b, CA-08b y el estado nuevo;
- escribió un test de CA-08b que no puede fallar;
- llamó «onda del resto» a lo que es un seiche sin amortiguar.

Recomiendo seguir con Sonnet para implementar. Para las historias que traigan física nueva (canales, fuentes, humedad), que la revisión aparte la haga Opus, y que ninguna desviación de `pruebas.md` se aplique sin el usuario.