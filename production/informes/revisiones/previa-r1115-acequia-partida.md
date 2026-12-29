# Revisión previa: sesion/r1115-acequia-partida (obras-hidraulicas 006, la acequia montada en la partida)

> **Fecha**: 2026-12-29 · **Revisor**: sesión r1117-revision-partida (solo lectura, Opus, sin subagentes) · **Diff**: `main...sesion/r1115-acequia-partida` hasta `ba29231e3`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (via corta, solo tests): hallazgos 1 y 2 cerrados en `fa37281cd`, leido el diff; los 4 tests pasan en la sesion.

El código de producción está bien: sin hallazgos en `src/`. Los dos abiertos son menores, solo de tests, y se arreglan en pocas líneas.

## Hallazgos
1. **[MENOR] Ningún test sigue jugando tras cargar una partida con acequia.**
   - **Dónde**: `tests/Simulation.Tests/Session/SessionDitchesTests.cs:43` y `SessionDitchesValleyTests.cs:58`. Los dos comparan el hash justo al cargar y acaban ahí.
   - **Por qué importa**: CA-24 dice «WHEN se continúa THEN el hash es igual» (`pruebas.md:36`), y ADR-0002 D11 pide continuidad. Tras cargar, el primer paso reenvía toda la tabla de canales al agua. Un fallo de ese camino en la raíz no lo vería ningún test.
   - **Qué falta**: en el test pequeño, dar unos pasos a la partida original y a la cargada y comparar otra vez el total.
2. **[MENOR] El test del valle no prueba una acequia hecha con la partida en marcha.**
   - **Dónde**: `SessionDitchesValleyTests.cs:44-51`. La orden entra en el primer paso de una partida recién montada.
   - **Por qué importa**: la primera entrada del agua lleva siempre todos los canales (`_everyChannelPending = true`, `WaterProcesses.cs:55`). El test pasaría aunque el aviso de caras cambiadas no llegara al agua, que es el camino de cualquier acequia real. Ese camino solo se prueba en `ChannelEditsInputTests`, con un mundo de prueba y no con la raíz.
   - **Qué falta**: un paso de la partida antes de enviar la orden.

Por lectura, los dos caminos funcionan. Los tests nuevos deberían pasar a la primera; si alguno falla, es un defecto de código y hay que volver a revisar.

## Las tres cosas que se pedía juzgar
### El hash total cambia: inevitable con la regla actual
- ADR-0002 D11 manda que el total combine (identificador, hash) de **cada sistema**. `StateHasher.Combine` escribe además cuántos hay. Un sistema más cambia el total aunque esté vacío.
- La sección vacía no es superflua: guarda el siguiente id de acequia, que influye en el futuro y por tanto entra en el hash.
- Dejar fuera los estados vacíos cambiaría un ADR aprobado y escondería ese contador. Lo recomendado por la sesión es lo correcto.
- La ficha dice que los otros 15 sistemas dan el mismo hash en los dos puntos del día 1. Es la comprobación adecuada; no la he repetido.
- El criterio «Sin acequias, el hash no cambia» no se puede cumplir tal como está escrito. Está bien dejarlo sin marcar y explicado; la principal lo acepta o lo reescribe al cerrar.

### Un canal sin acequia es un guardado corrupto: correcto
- ADR-0020 D2: la cadena se comprueba contra la tabla de caras y «si no cuadran, el guardado es corrupto». La 004 miraba un sentido (acequia sin canal); esta historia añade el otro.
- Ninguna partida válida cae ahí: solo `BuildDitchHandler` coloca canales en `src/`, y registra la acequia en el mismo `Apply`. Nada los quita todavía.
- Aceptarlo dejaría una cara ocupada para siempre: bloquea dos columnas y no hay acequia que demoler.
- El fallo sale como `InvalidDataException`, `WorldLoader` lo convierte en `Damaged` y la partida a medio cargar se descarta.
- **Para el futuro**: quien haga la demolición o las obras por tramos debe cambiar canal y acequia en el mismo paso. Si no, sus propios guardados se rechazarían.

### El orden de carga: correcto
- `StateSectionSet.Restore` importa **todas** las secciones antes de reconstruir ninguna. `ditches` se reconstruye antes que `world.terrain`, pero solo lee las filas de canal, que ya están importadas.
- El bit de celda con canal sí se pone después, en `world.terrain`. He mirado las demás reconstrucciones montadas: ninguna lo lee. La vegetación lo consulta en sus procesos, con la carga terminada.
- El agua importa sus caudales de canal aparte, y el primer paso reenvía la tabla entera; `AddChannel` no toca una cara que ya lo tiene.
- `ditch_types` se registra antes de montar la partida. Sin ese registro, cargar daba `MissingContent`, y la ficha lo muestra.

## Filtro sin modelo
- `comprobar-premisas.ps1` (`Session` y `HydraulicWorks`), `comprobar-historia.ps1 -Rama`, `validar-docs.ps1` y `git diff --check`: sin hallazgos. Árbol de la rama limpio.
- `comprobar-deuda.ps1 -Rama`: exactas TD-437, 439, 440, 445, 447 y 525. Ningún disparador se cumple; 437 y 445 esperan al usuario.
- Sin `dotnet`: las cifras de pruebas y hash son las de la ficha.

## Lo comprobado sin hallazgo
- **Montaje**: tras los caminos, que la acequia necesita leer, y antes de la vegetación. Manejador, tipo y códec, registrados; las dos listas doradas, al día.
- **Determinismo**: el `HashSet` de caras solo se consulta; los canales se recorren por trozo.
- **TDD**: tests en `344636830` y `c68aebafb`, antes que `ef8a0d5af`. El fallo inicial incluye una aserción.
- **Cambio en `DitchesTests`**: legítimo. El test dejaba en la rejilla compartida un canal que no estaba en el guardado.
- **Tamaño**: 6 archivos de producción, dentro del tope de `CLAUDE.md`; la ficha lo explica.

## Lo que queda apuntado y por qué no se puede ahora
- **Camino de tierra sobre una acequia ya hecha**: desde esta rama es posible por comando. Destino: caminos 041, `Lista` y a la espera de esta historia, antes de la 016.
- **La GPU rechaza los canales**: hasta la 012. No hay todavía herramienta que envíe la orden en el juego.

## Para la principal, al integrar
- **Hash de referencia** (semilla 1, día 1), según la ficha: 12:00 `53c88b320adbd892` y 24:00 `0c6d60f624eafa2c`. Cambiar `b51f042d117a7f13` en `.claude/rules/sesiones.md:93` y en el criterio de la historia 009 (línea 28), o su sesión verá una regresión que no existe.
- **Soak**: las líneas base de 10 y 30 días divergen en el total. Renovarlas necesita el OK del usuario.
- **Guardados de desarrollo anteriores**: dejan de cargar porque les falta la sección `ditches`. Lo permite ADR-0012 D10 antes del vertical slice.
- **Tabla de la épica**: la 006 pasa a `Implementada` con 6 archivos; la 009 y la 013 dejan de estar bloqueadas por ella.
