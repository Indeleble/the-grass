# Historia 002: Fusión por capas y descubrimiento de idiomas

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Lista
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
**Fallo inicial** (lo rellena /dev-story): —
**Verde final** (lo rellena /dev-story): —

## Dependencias
- Depende de: `historia-001-lector-de-po.md`
- Desbloquea: 004, 016, 017

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
