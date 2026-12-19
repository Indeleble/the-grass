# Revisión independiente: ciclo de vida, recursos y materiales, registro de contenido

Sesión de solo lectura `r397-revision-ciclovida-recursos`, 2026-12-19. Revisión retroactiva por módulos, con la regla 1 de «Revisión independiente y agentes especialistas» (`.claude/rules/sesiones.md`) y la decisión del usuario del 2026-12-19. Cubre tres épicas: `ciclo-de-vida` (21 historias hechas), `recursos-y-materiales` (13 hechas) y `registro-de-contenido` (34 hechas).

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Ruta` sobre `src/Simulation/Settlers/Lifecycle`, `src/Simulation/Resources` y `src/Content`: sin hallazgos en ninguna de las tres.
- Última batería: `production/informes/baterias/2026-12-19-bateria-b.md` (cc04f63f, PASS, 1878 + 9474). No he compilado ni pasado tests, porque había otra sesión compilando.
- No repito lo que ya está registrado. En deuda técnica:
  - ciclo de vida: TD-191, TD-233, TD-252, TD-268, TD-274, TD-283, TD-284, TD-381 a TD-385 y TD-433;
  - recursos: TD-178, TD-179, TD-374 a TD-379, TD-405 a TD-407, TD-430 a TD-432, TD-506 y TD-507;
  - contenido: TD-017 a TD-020, TD-028 a TD-121, TD-238 a TD-241 y TD-455.
- Tampoco repito lo de las revisiones `codigo-raiz`, `codigo-montaje` y `cableado` del 2026-12-12. En `hallazgos-abiertos.md` no había nada de estos módulos.

## Qué he leído
- **Ciclo de vida:** `LifecycleBinding` y los datos con sus esquemas (`lifecycle`, `names`); `LifecycleDefinition`/`Parts`, `DeathRisk`, `AgeTable`, `RatioMath`, `SettlerAge`, `SettlerTraitsRoller` y `LifeStageResolver`; `LifecycleDailyChain`/`Process`, `PartnerFormation`, `PartnerCandidates`, `ConceptionStep`/`Roll`/`Chance` y `BirthEmitter`; `DieCommand`/`Handler`, `GiveBirthHandler`, `SettlerTable` y `PregnancyTable`; `LifecycleSavableState`, `LifecycleStateCodec` y `SettlerPublication`; el montaje en `Session/SessionProcesses.cs` y `SessionStates.cs`.
- **Recursos:** `ResourceCatalogBinding`, `ResourceCrossValidator`, los datos y el esquema; `ResourceDefinition`, `ResourceUnit`, `ResourceMass`, `ResourceAttributeDefinition`, `Lot`, `ResourceSites`, `ResourceState`, `ResourceCommands`, `TransferHandlers`, `ResourceOwnership` y `ConservationAudit`; el montaje en `SessionCommands.cs`.
- **Contenido:** `BaseGameContent`, `EntryListValidator`, `ReferenceValidator` y `ValidationPipeline.CheckReferences`. También he cruzado los 26 archivos de `data/` con los bindings y he comparado los objetos de los esquemas con sus `additionalProperties`.
- **Tests, por muestreo:** `SettlerPublicationTests`, `LifecycleDefinitionTests`, `ResourceCatalogValidationTests`, `MvpResourcesDataTests` y `SchemaConventionsTests`.

Comprobado y bien:
- **Sorteos.** Van por clave sin estado (colono, día, propósito); las tiradas comparan enteros sin redondeo. Se recorre por id ascendente; no hay `Dictionary`/`HashSet` donde el orden cuenta.
- **Paso diario montado de verdad.** `SessionProcesses.cs:115-142` monta muertes → parejas → concepciones → nacimientos y `needs.shelter`, así que TD-266, TD-269 y la C4 de `cableado` ya no aplican.
- **Guardado de nombres.** Va como texto con «nombres conservados» (`LifecycleSavableState.cs:20-27, 109-129`): cargar con otras listas no renombra a nadie. La sección se valida entera antes de aplicarse.
- **Recursos, sin pérdidas.** Traspasos y salidas conservan: `Lot.Split` deja el resto de Σq·a en lo que queda y `Apportion.Split` reparte los montones con resto explícito. La masa es exacta, con resto en `ResourceMass`. La carga rechaza reservas mayores que el lote, montones vacíos y dos montones en una celda.
- **Contenido.** Un ID repetido da error con la línea (`EntryListValidator.cs:41-44`). Las `x-ref` se comprueban también en los archivos de parámetros. Todos los objetos de los 26 esquemas están cerrados con `additionalProperties`. Ningún archivo de `data/` queda sin binding: `BaseGameContent` lo exige.

## Hallazgos

### 1. Medio — La cadencia de publicación del ciclo de vida está en los datos pero no la lee nadie, y su vocabulario no casa con el del código
- **Dónde:** `data/settlers/lifecycle/lifecycle.jsonc:94-101` y su esquema (`lifecycle.schema.json:35, 142-155`) declaran `publication_cadence` con los valores `"step"`/`"daily"`.
- **Qué falla:**
  - `LifecycleBinding.TypedParameters` (`src/Content/LifecycleBinding.cs:51-83`) no lo lee, y `SettlerPublication.Publish` (`SettlerPublication.cs:89-110`) tiene la forma fija en el código.
  - El tipo que debería consumirlo, `PublicationCadences.Parse` (`src/Simulation/Publication/PublicationCadence.cs:23-30`, publicación-a-la-vista 008 «cadencia declarada en datos»), solo acepta `"daily"` y `"per_step"`.
  - El único test (`SettlerPublicationTests.cs:193-207`) lee el JSON del archivo, no el comportamiento.
- **Escenario:**
  - Un diseñador o un mod pone `"age": "daily"`: la carga lo acepta y no cambia nada (dato inerte).
  - Si alguien lo conecta pasando el dato base por `Parse`, la carga lanza `FormatException` por `"step"`.
- **Arreglo (≤ 4 archivos):** cambiar el enum del esquema y los datos a `per_step` (o que `Parse` lo traduzca). Leerlo en `LifecycleBinding` a un registro tipado, pasárselo a `SettlerPublication` y publicar cada dato con `writer.Publish(cadence, …)`. Test: una cadencia distinta de la base cambia la forma publicada.
- `[PREGUNTA: aplicada la recomendada — conectarlo]`. Si el usuario no quiere que sea ajustable (data.md: «solo lo que un modder querría cambiar»), la alternativa es quitar el campo de `data/` y del esquema (2 archivos más el test).

### 2. Medio — `funerary_species` no se valida contra el catálogo de especies, que ya existe
- **Dónde:** `lifecycle.schema.json:135-141` no lleva `x-ref`. `BaseGameContent.cs:122` llama a `LifecycleBinding.Parameters()` sin especies, de modo que `FuneraryTreesExist` (`LifecycleBinding.cs:227-237`) no comprueba nada.
- **Comentarios obsoletos:** `LifecycleBinding.cs:37-39` y `lifecycle.jsonc:88` dicen que vegetación aún no tiene catálogo, pero existe `data/ecology/vegetation/species.jsonc`, cargado como tabla `species` (`SpeciesBinding.cs:13`).
- **Escenario:** una errata (`"popler"`), o un mod que retira `poplar` de `species`, pasa la carga sin error. Fallará tarde, al plantar el árbol del difunto (historias 018-019). Va contra data.md: «una referencia a un ID de otra tabla se declara con `x-ref`».
- **Arreglo (≤ 3 archivos):** añadir `"x-ref": "species"` a los `items` (el `ReferenceValidator` ya cubre los archivos de parámetros), retirar el parámetro `vegetationSpecies` y `FuneraryTreesExist`, y corregir los comentarios. Test: una especie inexistente da error con su línea.

### 3. Medio — Los rangos de los atributos continuos se guardan en `double` y se escalan a milésimas sin comprobación exacta
- **Dónde:** `ResourceCatalogBinding.cs:73-81` lee `min`/`max` con `TryReal` y `ContinuousAttributeDefinition` los guarda en `double` (`ResourceAttributeDefinition.cs:41-48`). `Lot.RejectOutOfRange` (`Lot.cs:269-278`) compara con `Math.Ceiling(min * 1000)` y `Math.Floor(max * 1000)`.
- **Escenario:**
  - Un mod declara `"max": 1.005`. En coma flotante, `1.005 * 1000 = 1004.9999999999999`, así que el máximo efectivo es 1004. Un lote con el valor exacto del máximo (1005 milésimas) se rechaza: `Lot.Create` lanza `ArgumentException` y el comando da `MalformedLot`.
  - `"min": 0.0005` estrecha el rango en silencio: nada rechaza más de tres decimales.
  - Contradice ADR-0004 (números exactos). Los datos base (0, 12, 3,5, 10) no lo destapan, y los tests solo usan enteros y 3,5.
- **Arreglo (≤ 4 archivos):** leer `min`/`max` como milésimas enteras (`long`) con `QuantityConverter`, con un error de diagnóstico si no son múltiplo de 0,001, y comparar en enteros. El hash del contenido pasa a escribir enteros. Test con `1.005` y `0.0005`.

### 4. Menor — Riesgo de desbordamiento de `checked` en la probabilidad diaria de muerte (misma familia que TD-268)
- **Dónde:** `DeathRisk.YearlyRisk`/`DailyChance` (`DeathRisk.cs:45-60`) encadena interpolación × factor de salud × factor de carencias + riesgo extra × años del día, todo en `Ratio` exacto. `RatioMath.Reduced` (`RatioMath.cs:28-37`) lanza si el resultado reducido no cabe en `long`.
- **Margen:** con los datos base el denominador estimado ronda 10^14 (cabe). Con tasas de 4-6 decimales de un mod y una Salud efectiva no entera (atributos reales), puede pasar de 9,2·10^18.
- **Escenario:** `OverflowException` en `lifecycle.daily`: la partida se rompe al cerrar el día. TD-268 solo cubre la concepción, y no hay ningún test de cota.
- **Arreglo (≤ 3 archivos):** reducir la probabilidad diaria a un denominador fijo (la «`Chance` en enteros» que cita la épica para ADR-0004) antes del sorteo, en muerte, pareja y concepción, con un test de peores denominadores. Cambia el hash, así que hace falta un soak corto.

### 5. Menor — La carga del ciclo de vida no comprueba la coherencia entre fichas
- **Dónde:** `LifecycleStateCodec.ReadSheet`/`Read` (`LifecycleStateCodec.cs:83-85, 112-132`) valida rangos de id, pero no estas relaciones:
  - que la pareja sea recíproca y no uno mismo;
  - que la madre de una gestación sea mujer y esté viva;
  - que el padre sea hombre.
- **Escenario:** un archivo dañado o un fallo futuro carga una pareja A→B con B→C. `ConceptionStep.Run` (`ConceptionRoll.cs:56`) recorre por «id menor» suponiendo reciprocidad: la pareja se procesa a medias y la partida sigue con estados huérfanos en vez de rechazar la carga.
- **Arreglo (1-2 archivos):** comprobación cruzada al final de `Read`, con `InvalidDataException`.

### 6. Menor — La auditoría F4 copia todos los sitios en cada paso de la partida real, y no cuenta Σq·a ni el tipo de flujo
- **Dónde:** `ConservationAudit.Check` (`ConservationAudit.cs:83-88`) hace `sites.Copy()` y agrupa cada paso; está montada siempre (`SessionProcesses.cs:24`, exigida por ADR-0029). TR-recur-006 pide «por recurso, variante y tipo … sin coste en partida».
- **Qué falta:** el coste no se ha medido (TD-375 solo cubre el hash) y crece con los sitios de obra que nunca se borran (TD-374). Además, la auditoría solo comprueba cantidades: una pérdida de Σq·a en un traspaso no la detectaría.
- **Arreglo (≤ 3 archivos):**
  - medir con SimCli;
  - si cuesta, recorrer los sitios sin copiarlos;
  - añadir Σq·a al balance (Entered y Left con sumas).
- `[PREGUNTA: aplicada la recomendada — medir antes de cambiar]`.

### 7. Menor — Nada obliga a cerrar los objetos de un esquema nuevo
- Hoy los 26 esquemas cierran todos sus objetos, pero solo por disciplina: `SchemaConventions` no lo exige y ningún test lo comprueba.
- **Escenario:** un esquema nuevo olvida `"additionalProperties": false`. Un campo mal escrito (`"mass_per_unit_kgs"`) pasa sin error y el binding usa el campo requerido de otra entrada o falla tarde.
- **Arreglo (1 archivo de test, o 2 si va a `SchemaConventions`):** comprobar que todo subesquema con `"type": "object"` de `data/` declara `additionalProperties` o `unevaluatedProperties`.

### 8. Menor — Dos clases pasan el umbral de unas 300 líneas de `codigo.md`
- `ResourceSites.cs` (unas 435 líneas, con `Site` anidada) y `SchemaLinker.cs` (363).
- **Arreglo:** refactor en un commit aparte. Por ejemplo, sacar de `ResourceSites` la aritmética de lo apartado (reservar, comprometer, `Unset`/`Reset`) a una clase propia.

## Observaciones sin hallazgo
- `ExtinctionState` no tiene consumidor: lo cubre `estado-de-la-partida` 007 (bloqueada).
- `LifeStageResolver.WorkCapacityAt` y `stages[].work_capacity` esperan a la épica de trabajo, que está ausente (neutral `AbsentWorkAssign`). Conviene que su historia de reparto los cite.
- Ningún sistema con código declara todavía tipos de entrada o salida de recursos (`SessionCommands.cs:47-49`, reconocido en un comentario). Hasta entonces todo `resources.enter` se rechaza con `UnknownType`. No es un defecto de este módulo, pero la primera historia que dé existencias reales tiene que declarar su flujo con `ResourceOwnership.Declare`.

## Veredicto por módulo
- **Ciclo de vida:** CON DEFECTOS (hallazgos 1 y 2, medios; 4 y 5, menores).
- **Recursos y materiales:** CON DEFECTOS (hallazgo 3, medio; 6 y 8, menores).
- **Registro de contenido:** CON SUGERENCIAS (7 y 8, menores). La carga y la validación son sólidas en IDs repetidos, referencias, campos desconocidos y archivos sin binding.

## Lo que no he revisado
- Tampoco a fondo, por tamaño, las partes que ya tienen mucha deuda triada (TD-028 a TD-121): el cargador por dentro (`ContentLoader`, `SchemaValidator`, `SchemaLinker`, `LayerComposer`, `QuantityConverter`, `JsoncReader`, `Mods/`, `Saves/` y `Locale/`).
- De recursos: `ReservationCommands`, `StockQueries`, `StorageSites` y los códecs (TD-430 y TD-431 ya los cubren).
- `ConceptionConditions`, `WidowhoodRule` y `KinshipCheck`, más allá de cómo los usan.
- No he medido nada ni he ejecutado tests: todo escenario es de lectura. Los números de los hallazgos 3 y 4 son cálculo de coma flotante y estimación de denominadores, sin ejecutar.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 8
