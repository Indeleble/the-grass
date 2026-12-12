## Informe de revisión: r6-rev-codigo (solo lectura)

No he modificado ningún archivo, no he hecho commits ni he ejecutado build ni tests.

**Nota de alcance:** `data/water/hydrology/` no existe. Los datos de la historia 001 están en `data/water/core/`. Los parámetros de hidrología son de la historia 011, que no está hecha.

### 1. Hidrología 001: BIEN

Confirmado leyendo:
- Los nueve parámetros coinciden con `agua-nucleo.md` §107 y ADR-0001 D14: R=8, α=0,85, factor 0,8, θ=0,9, 4 ms y 10 ms.
- Los reales se leen exactos como `Ratio`, que está normalizado, así que el hash no depende de cómo se escriba el número.
- Los rangos se rechazan por nombre y sin recortar, y los tests prueban el borde exacto.
- `WriteCanonical` escribe todos los campos en orden fijo.

Hallazgos:
- **Baja · `data/water/core/core.schema.json:68-80`.** Los rangos admiten un presupuesto de tormenta menor que el normal (por ejemplo, normal 16 y tormenta 1). También admiten `min_substeps` mayor que `activation_period_substeps`. La carga lo acepta sin error.
  - Corrección: añadir un `ICrossValidator`, como ya propone la autorrevisión.
  - Cuándo: en la historia 003.

### 2. Base de los caminos (006, 008-014, datos y bindings): CON DEFECTOS menores

No he encontrado ningún error que rompa una invariante en lo que he leído. Las deudas abiertas siguen presentes en el código, tal como las describe el registro.

**Bien, confirmado leyendo:**
- **Supercubierta y huella (008):** franjas cerradas y semiabiertas correctas, sentido canónico más inversión, y productos en `Int128`.
- **`ShapeCells`:** regla par-impar, cada arista se queda solo su extremo norte, y redondeo hacia arriba correcto con negativos.
- **Caras de acequia (014):** `Leading` y `Trailing` en la línea, comparación de fracciones en `long`, ida y vuelta, reparto `L_k` y tope de `ushort`.
- **Huella del plano (013):** solo lo estructural, los motivos ordenados y `default` que nunca coincide.
- **Límites de unión:**
  - Mínimos inclusivos.
  - La curva de distancias no lanza excepción ante datos malos, porque el validador cruzado corre antes de convertir los datos.
  - Las fusiones no dependen del orden: los nodos se ordenan por id y los grupos se etiquetan por el menor.
- **Predicados:** usan `checked`.

**Hallazgos:**

1. **Media (hueco de tests) · `tests/Simulation.Tests/Geometry/JunctionElevationTests.cs:72-122`.** El perfil de rama de los tests es constante (`ProfileHeight`).
   - Un `HeightOnStrip` que pasara a `IBranchProfile` una distancia equivocada, o el id de otra rama, seguiría pasando.
   - `Of_AnyJunction_GivesOneHeightPerSharedVertex` se cumple por construcción: hay un array con una altura por vértice. Por eso no detecta TD-305.
   - Corrección: usar un perfil que varíe con la distancia y con el tramo, y comprobar que `HeightOnStrip` de cada tira coincide con `VertexHeights` en los vértices compartidos. Ese test fallará hoy por TD-305.
   - Cuándo: junto con TD-305, antes del evaluador o de la malla de caminos.

2. **Baja · `src/Simulation/Geometry/JunctionBuilder.cs:451-459`.** `DistanceAlong` mezcla dos medidas de longitud:
   - la longitud acumulada real de `AxisQueries`, sumada en `double`;
   - las longitudes por cuerda de `_lengths`, redondeadas hacia abajo, que son las que usan `cut` y la rampa.

   En una rama curva de n cuerdas la diferencia llega a unos n−1 mm. Esa distancia entra en las alturas de `JunctionElevation.cs:168`. El corrector de «±1 mm al final» no cubre la diferencia en medio de la rama. El efecto es de décimas de milímetro en la rampa.
   - Corrección: calcular la distancia con `_lengths[k]` más el pie del punto sobre la cuerda.
   - Cuándo: con TD-305.

3. **Baja · `src/Simulation/Geometry/AxisQueries.cs:108-109`.** El producto `dx * projection` en `double` pasa de 2^53 en cuerdas de unos 208 m o más.
   - El comentario dice que un pie a medio milímetro queda exacto, y deja de ser cierto: el pie puede redondearse al milímetro contiguo. Sigue siendo determinista.
   - Corrección: calcular el numerador en `Int128` con `Exact.Rounded`.
   - Cuándo: antes de que el imán o los pilares reciban ejes muestreados con cuerdas largas.

4. **Baja · `src/Simulation/Geometry/StrokeFitting.cs:271-287`.** Caso: una ida y vuelta al final del trazo, cuando al quitar el vértice se elimina el `i-1` repetido.
   - El bucle de limpieza no reinicia `Smooth` ni `Fillet` del vértice `i-2`, que ha cambiado de vecino.
   - `Rewind` vuelve a la pierna `i-2`, pero la pierna `i-3` ya añadió el redondeo antiguo de `i-2`.
   - Confirmado leyendo que ese estado se queda viejo. El efecto solo lo sospecho: probablemente se corrige solo por la vía de `MakeKink`, a costa de un ajuste peor.
   - Corrección: limpiar desde `min(i, repeated) - 1` y retroceder una pierna más en ese caso.
   - Cuándo: con TD-169 o TD-170, en la historia de la herramienta de caminos.

5. **Baja (regla que nunca decide) · `src/Simulation/Geometry/ChannelWalker.cs:99-108`.** Comprobado con la geometría:
   - Un segmento que pasa exactamente por una esquina deja los dos centros candidatos a la misma distancia, porque son simétricos respecto de la esquina.
   - En la práctica siempre decide la celda de menor índice, y los tests de «centro más cercano» pasan aunque esa regla no exista.
   - No es un resultado erróneo. Si ADR-0020 quería «el más cercano al trazo» (al arco o al vértice anterior) y no a la cuerda, entonces sí es un defecto.
   - Corrección: confirmarlo con el ADR y, o simplificar el código, o medir contra otra referencia.
   - Cuándo: en la historia de obras hidráulicas que haga el comando.

6. **Baja · `src/Content/RoadJunctionBinding.cs:51-52, 70-72`.**
   - `decimal.Round` redondea al par (1,0005 m da 1000 mm) y no como `GeoRound`.
   - El error de anchos que no crecen apunta al array, no al punto concreto.
   - Cuándo: al ampliar `junctions.jsonc` (TD-307).

**Deudas, confirmadas en el código y todavía abiertas:**

| Deuda | Qué se ve en el código | Cuándo arreglarla |
|---|---|---|
| TD-245 | `ShareBorder` estrecha la tira absorbida al final del tramo | Antes del evaluador o de la malla de caminos |
| TD-305 | `HeightsOf` le da a un vértice compartido la altura de la primera tira | Antes del evaluador o de la malla de caminos |
| TD-303 | `ShapeCells` cuesta filas × aristas por polígono | Antes del evaluador de caminos |
| TD-304 | Las alturas solo se calculan en los vértices | Con la malla de caminos |
| TD-306 | Cada unión hace su rampa sin mirar la del otro extremo | Con el evaluador |
| TD-307 | Falta `junction_ramp_m` | Al cargar las uniones en el evaluador |

**Para caminos 001 y 002 (información, no defecto):**
- `junctions.jsonc` solo tiene la curva de distancias. Faltan en `data/` el radio de esquina, la tangente máxima, la tolerancia, los ángulos mínimos, `union_ramas_max`, la rampa y la pendiente máxima de la plataforma. Hoy solo llegan como parámetros tipados.
- `Merge` no llama a `CheckNodeSpacing`. Además, `CheckNodeSpacing` no excluye los pares unidos por un camino (CU-07 dice «sin enganche») y compara todos los pares (O(n²)). El evaluador tiene que decidir qué nodos le pasa.

### Distinción y lo que no he revisado
- Todo lo anterior está confirmado leyendo, salvo lo que marco como sospecha: el efecto del hallazgo 4 y la intención del ADR en el hallazgo 5.
- **No revisado:**
  - `Biarc.cs`, `ArcFromTangent.cs`, `CurveModes.cs`, `JunctionPieces.cs` y `SharedVertexList.cs`.
  - La mayoría de los tests, aparte de los de agua y algunos de uniones y cotas.
  - El test de arquitectura de TD-204: sigo la descripción del registro.
  - Las especificaciones completas: he contrastado contra los resúmenes de ADR de cada historia y contra `agua-nucleo.md` §2.
  - Rendimiento: no he medido nada.

```
## Informe de sesión: r6-rev-codigo
Rama: sesion/r6-rev-codigo · Commits: 0 · Árbol limpio: sí
Hecho: revisión de solo lectura de hidrología 001 (BIEN) y de la base de los caminos 006 y 008-014 (CON DEFECTOS menores: 1 media de tests y 5 bajas).
Para la principal:
- Índices o agregados: ninguno.
- Propagaciones: ninguna.
- Memoria: nada.
- Pendiente: abrir TD para los hallazgos 1-6 (el 1 junto con TD-305); que caminos 001 y 002 sepan que faltan los datos de unión y lo de CheckNodeSpacing.
```