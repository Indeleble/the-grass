## Informe de sesión: r14-diag-generacion
Rama: sesion/r14-diag-generacion · Commits: 0 · Árbol limpio: sí (he borrado los tests temporales y las salidas)

**Hecho:** he lanzado una sola vez un barrido de diagnóstico sobre las 100 semillas con los datos base (Release, 11 min). Después, sondas cortas: tres semillas con roca, 8 semillas con pendiente 0,005, y valle-13 y valle-57 generados de las dos formas. No he tocado `src/` ni `data/`.

Fallan 16 semillas por CA-05d (17 celdas; la nota de la 019 dice 17 semillas), además de valle-13, valle-29, valle-57 y valle-68. Las cuatro garantías tienen causa conocida: **dos son del generador y tres son de la propia comprobación** (CA-12d tiene una de cada).

### Causas raíz

| Garantía | Causa (archivo:línea) | Historia | Corrección | Versión y hashes |
|---|---|---|---|---|
| **CA-05d**, escarpe blando (16 semillas) | **Generador.** `DryStreams.cs:35` y `:99-104` calculan la pared de la rambla a 20° (`pendiente_natural_max`) sin contar la caída de su propio lecho. Donde la rambla baja un escarpe, la pared combina 14° de caída y 20° de pared: √(tan²14°+tan²20°) = 0,44, unos 24°. He medido entre 0,41 y 0,63 frente al máximo de 0,364. `RockMarking` marca esas celdas como roca y las anota en el registro de correcciones. CA-05d excluye a los vecinos anotados, así que el escarpe de al lado se queda sin su vecino empinado. 15 de las 16 semillas siguen este patrón. valle-15 es el mismo cruce sin roca, al límite: 0,211 frente a 0,2126. | 010 (la 019 ya parcheó un caso con `onScarp`) | Pared con tan = √(tan²max_natural − tan²escarpe_objetivo), con algo de margen por redondeo. Probarlo sobre un escarpe sintético y luego en las 100 semillas. Si valle-15 sigue fallando, se ajusta el borde de la junta. | Cambia el relieve base: `GeneratorVersion` 2→3 y hashes de referencia nuevos. |
| **CA-12d** con pendiente 0,005 (unas 50 semillas; 5 de 8 en mi sonda) | **Generador.** `DryStreams.cs:24`: `MouthSlopeShare = 0,9` reserva un 10 % de la pendiente de cruce para la caída del valle. Con 0,005 y la sinuosidad, el eje cae unos 0,009 m/m y no cabe: la boca de la rambla y la celda de lecho seco vecina dan 0,088, frente al máximo de tan 5° = 0,0875. | 010 (umbral de boca de la 015) | Calcular el margen con la caída real del eje: share = min(0,9; 1 − caída por celda / (2 m·tan cruce)). | Datos base sin cambios. Subir la versión de todos modos, porque cambia la salida con datos válidos; si va junto con la corrección anterior, es una sola subida. |
| **CA-12d** en valle-57 | **Comprobación.** `ValleyGuarantees.River.cs:194` mira la boca de la conexión a `edge + BankFlat − 0,25` m, y la 015 la mira a `+0` (`StaticWaterMapTests.cs:226` suma otro `WalkM/2` en `Touches`). Entre el cauce y la conexión queda una celda de lecho seco; ese cuarto de metro cae a un lado u otro del borde de celda. | 019 (test) | Excluir la orilla si hay alguna celda de conexión entre `edge` y `edge + separacion_nodos_min_m`, porque eso es la boca según la regla 2. | Ninguno. |
| **CA-12c** en valle-13 (6 m) | **Comprobación.** El generador cumple: el cauce ocupa como mucho media anchura más media diagonal a cada lado (5,83 m). Pero `Run` avanza a pasos de 0,5 m y sobrestima hasta +0,5 m, por encima de la tolerancia. | 019 (test). El criterio es de la 015. | Medir el borde exacto del rayo con la celda, o sumar `WalkM` a la tolerancia. | Ninguno. |
| **CA-05b** en valle-29 y valle-68 | **Comprobación.** `ValleyGuarantees.Valley.cs:23` comprueba 5 perpendiculares por las dos orillas, pero el criterio habla solo de la perpendicular del inicio, en su orilla. En estas dos semillas la perpendicular cae dentro de una rambla, que también corre perpendicular al eje. | 019 (test) | La perpendicular del criterio más perpendiculares que se aparten de las ramblas. | Ninguno. |

### Por qué el barrido de la 015 pasa y el de garantías no
El relieve es idéntico: en valle-13 y valle-57, generar el mapa completo y parar tras el remate (`FinishedMaps`) da 0 celdas distintas en altura, forma y registro. La diferencia está en las comprobaciones:
1. **CA-12c:** la 015 muestrea a 20, 40, 60 m… y la 019 a 2, 22, 42 m…, así que la 015 no pasa por el punto de valle-13.
2. **CA-12d en valle-57:** la 015 mira la boca de la conexión medio paso más lejos (ver la tabla).
3. **Pendientes extremas:** el barrido de la 015 solo usa los datos base y nunca ve 0,005.

Hay además una diferencia latente: la 015 corta la búsqueda del borde a 10 m y la 019 a 20 m.

### D5 (CA-27, canal profundo): viable, pero no tal como está
- **El talud no puede tener cualquier pendiente.** CA-12d mide desde la primera celda fuera del cauce, así que un talud a 20° incumpliría CA-12d(1). Hay dos salidas:
  - **Recomendada:** pared en una celda hasta 2 m·tan(`pendiente_natural_max`)·margen (unos 0,65 m) y, desde ahí, talud hacia fuera con la pendiente de cruce (0,9·tan 5°, unos 0,157 m por celda). Para 1 m de hondo salen unas 3 celdas por lado. Con los datos base (0,5 m) no hay talud y el relieve no cambia, aunque la versión sube igual.
  - Alternativa: talud a 20° y redefinir dónde empieza la orilla en CA-12d. Es un cambio de especificación.
- **Más cosas que hacer:**
  - El mismo talud en las paredes de la conexión de la charca. Hoy son 1 m en vertical e incumplen CA-12f; CA-07b se sigue cumpliendo.
  - La boca de las ramblas tiene que seguir el talud: con 1 m, el umbral queda a 0,84 m, otro escalón por encima de 20°.
  - Ensanchar la banda protegida del lecho seco (`MapFinishing.Pieces`) al talud más la orilla llana. Las celdas del talud tienen forma de lecho seco (grava).
  - Escribir la sección en la regla 2 de la especificación, que está aprobada: modo admin y /propagate-design-change.
  - Revisar V19 (historia 003), que pierde su razón de ser, y avisar a hidrología de que cambia la sección.

### Historias de corrección, por orden
1. **C1 · Comprobaciones de CA-12c, CA-12d y CA-05b** (solo tests: `ValleyGuarantees.River.cs`, `ValleyGuarantees.Valley.cs`, `StaticWaterMapTests.cs` y un ayudante compartido). Unifica las dos implementaciones de CA-12c y CA-12d y prueba que la comprobación sigue detectando una orilla empinada sintética. Desbloquea la 015 con los datos base.
2. **C2 · Paredes de rambla sobre escarpe** (`DryStreams.cs` y su test; puede necesitar que `ValleyProfile` exponga la tangente del escarpe). Versión 2→3 y hashes nuevos.
3. **C3 · Umbral de boca con la caída del valle** (`DryStreams.cs` y su test). Conviene integrarla junto a C2 para que sea una sola subida de versión.
4. **C4 · Sección del canal profundo según D5**, después del cambio en admin (`ChunkRelief.cs`, `StartPond.cs`, `DryStreams.cs`, `MapFinishing.cs` y quizá `ValleyProfile.cs`: 5 archivos). Quita el `Skip` de CA-27.
5. **C5 · Batería** (solo tests; se puede fundir con C1).

### Para que la batería de 2 semillas no lo vuelva a ocultar
- Con una de cada seis semillas fallando por CA-05d, dos semillas lo dejan pasar un 70 % de las veces. Hay que añadir a la suite normal una lista de semillas difíciles: valle-13, 15, 21, 29, 57 y 68, y valle-2 con 0,005. Cuesta unos 6 s por semilla en Release.
- Las pendientes extremas, con 4 semillas en lugar de 1.
- Tests unitarios de cada causa, sin depender de semillas: pendiente de las paredes de una rambla sobre un escarpe, y umbral de boca con pendiente y sinuosidad máximas.
- `HundredSeeds_*` como Theory con un caso por semilla, para poder repetir solo las que fallan.
- Que una historia con «100 semillas» en sus criterios no se cierre sin ejecutar ese barrido, escrito en su definición de hecho.

**Para la principal:**
- Índices o agregados: ninguno.
- Propagaciones: regla 2 de generación, CA-27 y V19 para D5 (con /propagate-design-change).
- Memoria: que el barrido de la 015 y el de la 019 muestrean distinto; que CA-05d excluye los vecinos marcados como roca.
- Pendiente:
  - Mi reclamo de los dos archivos temporales sigue activo hasta que se integre esta rama.
  - Que C2 resuelve CA-05d es una predicción, no está verificado: no podía tocar `src/`.