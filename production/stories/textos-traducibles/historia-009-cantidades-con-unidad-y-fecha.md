# Historia 009: Cantidades con unidad y fecha del mundo

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-textos-009
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), reglas 6, 9, 10 y 11
**Pruebas**: `pruebas.md`, CA-18, CA-19, CA-34
**Requisitos**: TR-idioma-002, TR-avisos-007
**ADR**: ADR-0027 (aprobado), D4 (números, unidades, fecha y hora del mundo)
**Resumen del ADR**: unidades solo métricas, con símbolos SI sin traducir; «piezas», «días» y similares son claves con plural. La fecha y la hora del mundo son patrones con parámetros (`{day}`, `{season}`, `{year}`); no dependen del formato del sistema operativo ni usan `date`/`time` de la librería (prohibidos).
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Presentation (`src/Presentation/Text/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cultura explícita; fecha y hora como patrón con parámetros; símbolos SI sin traducir.
- Prohibido: `date`, `time`, `currency`, `percent`; formato del sistema operativo; unidad imperial.
- Límite: una cantidad se entrega ya formateada como parámetro (D4).

## Criterios de aceptación
- [x] CA-18: GIVEN el día 12 de primavera a las 14:30 WHEN se muestra la fecha con hora THEN sale «Día 12, Primavera · 14:30» en `es` y «Day 12, Spring · 14:30» en `en`, con el formato de hora de 24 h aunque la cultura de la máquina use 12 h o AM/PM; sin hora, «Día 12, Primavera».
- [x] CA-34: GIVEN el día 12 de primavera del año 3 WHEN se muestra la fecha corta y el panel de calendario THEN la fecha corta no lleva año y el panel muestra «Año 3» / «Year 3»; los nombres de estación y la palabra «día» son claves del idioma, no literales.
- [x] CA-19: GIVEN una cantidad con unidad (12 m, 3.5 kg, 40 L, 8 m³) WHEN se muestra THEN usa el símbolo SI sin traducir y un espacio que no se parte (U+00A0) entre número y unidad, con los decimales que enseña cada pantalla y separadores del idioma; «3,5 kg» nunca sale con coma decimal.
- [x] Unidad no SI: GIVEN «piezas» o «días» WHEN se compone con cantidad 1 y 3 THEN es una clave con plural (`one`/`other`), no un símbolo.
- [x] Hora fuera de rango o estación desconocida: GIVEN hora 24, minuto 60 o una estación que el idioma no declara WHEN se muestra THEN `⟦clave⟧` con diagnóstico, nunca excepción ni texto vacío.
- [x] Tipo de valor y parseo: `WorldDate(int Year, SeasonId Season, int Day, int Hour, int Minute)`; año y día ≥ 1, hora 0–23, minuto 0–59, si no `ArgumentOutOfRangeException`; `default(WorldDate)` no es válido y lanza al formatear con `InvalidOperationException`. `Quantity(decimal Value, string UnitSymbol, int Decimals)` con símbolo ASCII del conjunto SI admitido (`m`, `m²`, `m³`, `kg`, `L`, …) o `ArgumentException`; el conjunto sale de `data/` [PREGUNTA: aplicada la recomendada — la lista de símbolos admitidos se escribe junto al contenido de recursos y unidades; hasta entonces el test usa un conjunto de prueba].

## Notas de implementación
- Los valores de día y estación llegan como enteros e ID de estación desde el modelo de vista (el reloj es de `partida/tiempo`, que no se toca aquí).
- El número se redondea a los decimales mostrados **antes** de elegir la categoría de plural (D4).
- Las claves reales de calendario las escribe la historia de contenido de `partida/tiempo`; las pruebas usan un `.po` de prueba propio.

## Fuera de alcance
- Qué pantalla muestra qué fecha (cada épica de UI).
- El panel de calendario en sí (pantallas.md §5).

## Archivos
- src/Presentation/Text/QuantityFormatter.cs
- src/Presentation/Text/WorldDateFormatter.cs
- src/Presentation/Text/WorldDate.cs
- tests/Presentation.Tests/Text/QuantityFormatterTests.cs
- tests/Presentation.Tests/Text/WorldDateFormatterTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: 00:00, 23:59, día 1 y último día de estación, 3.45 con 1 decimal (redondeo), 1.0 con plural.

## Evidencias
**Tipo**: Lógica · **Exigido**:
- Lógica: test xUnit en `tests/Presentation.Tests/Text/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): 2026-12-07, `dotnet test TheGrass.sln --filter "FullyQualifiedName~QuantityFormatterTests|FullyQualifiedName~WorldDateFormatterTests"` con solo las firmas. Compila sin warnings y los tests nuevos fallan por falta de implementación:
```
WorldDateFormatterTests.Ca18_AShortDateHasNoTime(language: "en") [FAIL]  System.NotImplementedException (WorldDateFormatter..ctor)
QuantityFormatterTests.NonSiUnit_DaysArePluralToo(value: 1) [FAIL]       System.NotImplementedException (QuantityFormatter..ctor)
QuantityFormatterTests.Types_TheDecimalsShownAreWithinWhatADecimalHolds [FAIL]  Expected ArgumentOutOfRangeException, Actual NotImplementedException (Quantity..ctor)
WorldDateFormatterTests.Types_ADateOutOfRangeCannotBeBuilt [FAIL]        NotImplementedException en SeasonId..ctor (TypeInitializationException del campo estático Spring)
```
**Verde final** (lo rellena /dev-story): 2026-12-07, tras el refactor: `dotnet build TheGrass.sln` 0 advertencias y 0 errores; `dotnet format TheGrass.sln --verify-no-changes` sin cambios; `dotnet test TheGrass.sln` 351 (Presentation) + 2893 (Simulation) superados, 0 con error.
Commits: test `68983f2` → feat `dc23225` → refactor `2635997`.

## Decisiones propias (sesión sin ventana)
- [PREGUNTA: aplicada la recomendada — los criterios de hora fuera de rango se contradicen (el tipo lanza; al mostrar no): `WorldDate` lanza `ArgumentOutOfRangeException` y `WorldDateFormatter.Time(hour, minute)` muestra `⟦ui.calendar.time⟧` con diagnóstico en su propia lista `Diagnostics`.]
- [PREGUNTA: aplicada la recomendada — la estación se resuelve como contenido, clave `seasons.<id>.name`; si falta, sale esa clave marcada dentro de la fecha y el diagnóstico queda en el catálogo.]
- [PREGUNTA: aplicada la recomendada — claves `ui.calendar.date` (`{day}`, `{season}`), `ui.calendar.date_time` (`{day}`, `{season}`, `{time}`), `ui.calendar.time` (`{hour}`, `{minute}`, ya con dos dígitos) y `ui.calendar.year` (`{year}`).]
- [PREGUNTA: aplicada la recomendada — redondeo con los medios alejándose de cero (3.45 → 3.5).]
- [PREGUNTA: aplicada la recomendada — el criterio pide un símbolo «ASCII» pero incluye `m²` y `m³`: no se exige ASCII, solo pertenecer al conjunto admitido, que `QuantityFormatter` recibe al construirse y comprueba al formatear. `Quantity` solo rechaza un símbolo vacío y decimales fuera de 0–28.]
- [PREGUNTA: aplicada la recomendada — `SeasonId` se declara en `WorldDate.cs` (no existía): letras ASCII minúsculas, dígitos y `_`.]

## Dependencias
- Depende de: `historia-007-cultura-explicita-y-composicion.md`, `historia-008-concordancia-contenido-colonos-grupos.md`
- Desbloquea: 012, 015

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: no cambia la simulación ni `data/`.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: nada visible todavía.)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `QuantityFormatter.cs`, `WorldDate.cs`, `WorldDateFormatter.cs` y sus dos archivos de test
Comprobaciones automáticas OK · ADR-0027 COMPLIANT · Arquitectura CLEAN · TDD OK · Godot N/A. Hecha por la propia sesión, sin revisor aparte (sin subagentes).
1. `WorldDateFormatter.cs` repite la marca `⟦clave⟧` de `TextCatalogue` y lleva su propia lista de diagnósticos (`TextCatalogue.cs` quedaba fuera de las rutas reclamadas) — Consecuencia: quien lea solo `TextCatalogue.Diagnostics` no ve las horas fuera de rango — Propuesta: deuda (disparador: primera historia que lea los diagnósticos desde `Game` o que cambie `TextCatalogue`).
2. `QuantityFormatter` recibe los metadatos de idioma aparte del catálogo y crea sus culturas — Consecuencia: si las dos listas no coinciden (por ejemplo, un pseudoidioma añadido solo al catálogo), `Format` lanza `KeyNotFoundException` — Propuesta: deuda (disparador: enlace en `Game` del catálogo y los formateadores, o integración de textos 010).
3. En `FormatCounted`, las cifras que se ven las pone `{count, number}` del patrón, no `decimals`, que solo redondea; solo probado con 0 decimales y con 3.45 a 1 — Consecuencia: una pantalla que pida «3.0 piezas» puede ver «3 piezas» — Propuesta: deuda (disparador: primera unidad contada con decimales).
4. `WorldDate` tiene 5 parámetros (umbral orientativo: 4) — Consecuencia: ninguna; la firma la fija el criterio — Propuesta: descartar.

## Notas de cierre
**Cerrada**: 2026-12-07 · **Criterios**: 6 de 6 (aplazados: ninguno) · **Evidencias**: `tests/Presentation.Tests/Text/QuantityFormatterTests.cs` (CA-19, unidad no SI, `Quantity`) y `WorldDateFormatterTests.cs` (CA-18, CA-34, fuera de rango, `WorldDate`)
**Desviaciones** (ADVISORY):
- Cierre sin `/soak-test`: no existe SimCli; además la historia no toca `src/Simulation` ni `data/`.
- Manifiesto: la historia cita 2026-12-06c y el vigente es 2026-12-06d; las reglas de textos de `TheGrass.Presentation` se contrastaron con el vigente.
- El «`.po` de prueba propio» son entradas `TextEntry` en memoria dentro de los tests, no un archivo.
- Las claves `ui.calendar.*` y `seasons.<id>.name` y la lista de símbolos admitidos aún no existen en `data/`: las escriben sus historias de contenido.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Las seis de «Decisiones propias» · se quedan [PREGUNTA: aplicada la recomendada — sin usuario delante], 2026-12-07.
