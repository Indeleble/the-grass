# Historia 002: Fusión por capas y descubrimiento de idiomas

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha — 2026-12-06. Cerrada por la principal al integrar la rama (tests en verde, revisión lean escrita en la historia); la sesión sin ventana no podía pasar el `/story-done` interactivo.
> **Capa**: Presentación (pieza en `Content`)
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/textos-traducibles-002-fusion-por-capas-y-descubrimiento
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), regla 1, casos límite 4, 5 y 6
**Pruebas**: `pruebas.md`, CA-08 (y la base de CA-09, CA-33)
**Requisitos**: TR-idioma-003, TR-idioma-002
**ADR**: ADR-0027 (aprobado), D3 y D8; ADR-0021 D4, D9 (rutas y huella del mod)
**Resumen del ADR**: los idiomas son carpetas `data/locale/<lang>/` del juego y de cada mod; la unidad de fusión es (idioma, clave) en el orden efectivo de carga, el juego base primero y gana el último; una entrada sin traducir no sustituye a nada; una carpeta sin `language.po` no es un idioma.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Content (`src/Content/Locale/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: fundir por (idioma, clave) en el orden efectivo de carga, juego base primero, gana el último; entrada sin traducir no sustituye; entregar por idioma entradas en tipos de la BCL; un error de forma en un mod marca el mod con error y en el juego base bloquea el arranque; los `.po` de un mod entran en su huella.
- Prohibido: interpretar ICU o componer; referenciar `Presentation` o Godot.
- Límite: 2 s el juego base y 500 ms por mod, también con idiomas (sin medir).

## Criterios de aceptación
- [ ] CA-08: GIVEN dos mods que definen el mismo idioma y la misma clave WHEN se cargan THEN se funden por clave y gana el último en el orden de carga; una clave que solo está en uno se conserva.
- [ ] Entrada sin traducir: GIVEN una entrada `fuzzy` o vacía en una capa posterior WHEN se funde THEN no sustituye a la traducida de una capa anterior.
- [ ] Descubrimiento: GIVEN la carpeta `data/locale/<lang>/` del juego y `mods/<id>/data/locale/<lang>/` de un mod WHEN se descubren THEN cada carpeta con `language.po` es un idioma (un mod puede traer un idioma nuevo), y una carpeta sin `language.po` no se ofrece y deja una advertencia asociada al mod (caso 4).
- [ ] Origen: GIVEN una clave fundida WHEN se consulta THEN conserva su origen (juego o `mod:<id>`), archivo y línea, para los diagnósticos.
- [ ] Género heredado (base de CA-09): GIVEN un mod que redefine `<tabla>.<id>.name` sin redefinir `<tabla>.<id>.name.gender` WHEN se funde THEN la entrada `.gender` anterior se conserva y se emite un aviso de «género heredado» con el origen del mod.
- [ ] Tipo de valor y parseo: el resultado es una lista inmutable por idioma ordenada por clave (orden ordinal, no cultural); errores de forma del lector (001) se agregan sin perder el origen; no hay `default` (un idioma sin entradas no existe).
- [ ] Rendimiento: carga de `en` + `es` del juego base dentro de 2 s; sin medir hasta la historia 017.

## Notas de implementación
- Entrada: la lista de capas (origen, ruta de carpeta) en orden de carga ya resuelto por el cargador de mods (ADR-0021 D5); esta historia no resuelve el orden de mods.
- El orden ordinal de claves evita depender de la cultura de la máquina (determinismo de diagnósticos).
- No lee la cabecera `language.*` como significado (eso es 004); solo detecta que `language.po` existe.

## Fuera de alcance
- Historia 004: validar los metadatos y el respaldo.
- Historia 016: el recorrido completo con mods hasta las advertencias.

## Archivos
- src/Content/Locale/LocaleLayer.cs
- src/Content/Locale/LocaleSet.cs
- src/Content/Locale/LocaleMerger.cs
- src/Content/Locale/LocaleNotice.cs
- tests/Simulation.Tests/Content/Locale/LocaleMergerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: tres capas con la misma clave; mod que solo traduce otro mod; carpeta de idioma vacía.

## Evidencias
**Tipo**: Lógica · **Exigido**:
- Lógica: test xUnit en `tests/Simulation.Tests/Content/Locale/`, escrito antes que la implementación y en verde.
**Fallo inicial**: commit de tests con esqueleto que lanza `NotImplementedException`: `dotnet test --filter LocaleMergerTests` → 17 con error, 0 superados (todos por «The method or operation is not implemented»).
**Verde final**: `dotnet test TheGrass.sln` → 2764 superados, 0 con error; `dotnet build` 0 advertencias; `dotnet format --verify-no-changes` limpio. Soak: N/A (no toca `Simulation` ni `data/`).

## Dependencias
- Depende de: `historia-001-lector-de-po.md`
- Desbloquea: 004, 016, 017

## Revisión de código
Resultado (revisión lean, misma sesión): **APPROVED WITH SUGGESTIONS**. Arquitectura, determinismo (orden ordinal, sin cultura ni reloj) y TDD correctos; sin Godot.
- **Carpeta sin `language.po` en un idioma que otra capa sí ofrece**: no se avisa y sus entradas se funden (un mod que corrige o traduce otro idioma, D8). Solo se avisa si ninguna capa lo ofrece. Consecuencia: es lectura propia del criterio «Descubrimiento»; si la principal prefiere avisar siempre, hay que cambiar `OfferedLanguages` y dos tests.
- **Si la única capa con `language.po` de un idioma falla por forma**, otra capa sin `language.po` aún podría dejar ese idioma con entradas pero sin metadatos. Consecuencia: la historia 004 (metadatos) debe rechazar un idioma sin `language.name`/`language.*`; no se corrige aquí.
- **Una capa con error de forma se excluye entera** (todos sus idiomas), según N8 «el mod queda con error». Consecuencia: en el juego base el llamador (historia 016/arranque) debe bloquear con `LocaleSet.HasErrors`; esta pieza no bloquea.
- **Entrada/Salida de disco dentro de `LocaleMerger`** (`Directory`/`File`). Consecuencia: los tests usan carpetas temporales; si el cargador de mods (ADR-0021) acaba entregando textos ya leídos o un sistema de archivos virtual, habrá que extraer una interfaz entonces, no antes.
- **`LanguageWithoutLanguageFile` lleva en `File` la carpeta y sin línea.** Consecuencia: el gestor de mods debe mostrar la carpeta, no un archivo.

## Notas de cierre (pendiente del sí de la principal/usuario)
**Criterios**: 7 de 7 con test (CA-08, sin traducir, descubrimiento, origen, género heredado, orden/errores/sin default; el rendimiento queda «sin medir» hasta la 017, como pide la historia) · **Archivos**: los 4 de `src/` y el test de la lista, sin añadidos · **Decisiones fuera del diseño**: (1) el idioma parcheado sin `language.po` no avisa (ver revisión); (2) un idioma cuyo único contenido es la cabecera no existe (criterio «sin default»); (3) el aviso de género heredado exige que la entrada `.gender` anterior exista y que la capa no la redefina, no que el nombre anterior exista.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
