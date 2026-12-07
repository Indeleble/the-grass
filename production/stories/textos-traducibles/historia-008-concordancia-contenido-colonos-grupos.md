# Historia 008: Concordancia: contenido, colonos y grupos

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-textos-008
> **Versión del manifiesto**: 2026-12-06d
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), reglas 7 y 8; casos límite 6, 8 y 9
**Pruebas**: `pruebas.md`, CA-09 (parte de composición), CA-11, CA-12, CA-13 (parte de ejecución), CA-14, CA-31
**Requisitos**: TR-idioma-002, TR-avisos-007
**ADR**: ADR-0027 (aprobado), D5
**Resumen del ADR**: por cada parámetro que es una referencia a contenido (`{resource}`) el compositor entrega además `{resource_gender}` (valor de `language.genders` del idioma, o `other`); por cada colono (`{settler}`) entrega `{settler_sex}` (`female`, `male`, `other`, iguales en todos los idiomas). Un `.name` puede ser un patrón con `count` (N5). Un grupo de colonos no entrega `X_sex`.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Presentation (`src/Presentation/Text/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: entregar `X_gender` por contenido y `X_sex` por colono leído de su ficha (`other` solo sin dato); nombres propios insertados tal cual.
- Prohibido: `X_gender` para colonos; artículo delante de un nombre de contenido; concatenar trozos traducidos; ninguna clave que mencione la orientación.
- Límite: sin impacto en el paso de simulación.

## Criterios de aceptación
- [ ] CA-11: GIVEN dos colonos, una mujer y un hombre, y la frase `{settler_sex, select, female {{settler} ha muerto} …}` de `es` WHEN se compone THEN cada uno concuerda con su sexo; en `en`, con una frase sin `X_sex`, la forma no cambia.
- [ ] CA-12: GIVEN un colono con nombre de la lista neutra y sexo `female` o `male` WHEN se compone una frase con su nombre THEN concuerda con su sexo y no usa la rama `other`.
- [ ] CA-14: GIVEN un colono cuyo sexo no se puede obtener (`SettlerSex.Unknown`, o argumento ausente) WHEN se compone THEN `X_sex` vale `other` y usa esa rama.
- [ ] CA-13 (ejecución): GIVEN un aviso con un grupo de colonos (`SettlerGroupArgument` con `count`) WHEN se compone en español THEN la plantilla de grupo recibe `count` y no `X_sex`; con `count` = 1 usa la misma plantilla de grupo, nunca la de un colono. El rechazo estructural de `settlers_sex` lo hace la historia 005.
- [ ] CA-31: GIVEN el recurso agua (femenino) y el recurso leña WHEN se componen las frases con nombre de contenido («agotada», cantidades) THEN no llevan artículo («Agua agotada», «Leña agotada»); una clave `<clave>.article`, si existe, es la única fuente de un artículo, y el compositor no la inserta por su cuenta.
- [ ] Género de contenido: GIVEN `resources.firewood.name` con `.gender` = `feminine` WHEN se pasa como `ContentArgument` THEN la frase recibe `{resource}` (el nombre) y `{resource_gender}` = `feminine`; un idioma sin géneros o un nombre sin `.gender` entrega `other`; el nombre propio de un colono no lleva `.gender`.
- [ ] Nombre con plural (N5): GIVEN `resources.hut.name` = `{count, plural, one {Caseta} other {Casetas}}` WHEN se usa como contenido THEN el compositor le pasa `count` (1 si la frase no da otro).
- [ ] CA-09 (composición): GIVEN un mod que cambia `name` sin repetir `.gender` (historia 002 deja el género anterior) WHEN se compone una frase con él THEN usa el género anterior.
- [ ] Tipo de valor y parseo: `ContentArgument(string Id)`, `SettlerArgument(string Name, SettlerSex Sex)` con `SettlerSex { Female, Male, Unknown }` (valores de texto `female`, `male`, `other`), `SettlerGroupArgument(int Count)`; `Id` o `Name` vacíos o `Count` < 0 lanzan `ArgumentException`; `default(SettlerSex)` es `Unknown`.
- [ ] Argumento de un tipo que la frase no espera, o referencia a contenido sin `name` en ningún idioma: `⟦clave⟧` y diagnóstico (nunca el ID como texto, regla 16).

## Notas de implementación
- La clave de un contenido sale de su ID y su tabla (`<tabla>.<id>.name`); la tabla la entrega el argumento: `ContentArgument(string Table, string Id)` [PREGUNTA: aplicada la recomendada — la tabla viaja con el argumento, no se adivina por el ID].
- El sexo lo entrega la ficha del colono (`colonos/ciclo-de-vida`, que lo publica también de los fallecidos). Presentation define `SettlerSex`; el modelo de vista del sistema que compone la frase lo mapea desde `Simulation`. Esta historia no toca `Simulation`.
- Redacción de grupo y «Sexo» del panel: textos de las épicas de avisos y del panel del colono.

## Fuera de alcance
- Historia 005: el rechazo estructural de `X_sex` en grupos.
- Historia 012: que no exista ninguna clave sobre orientación.

## Archivos
- src/Presentation/Text/TextArguments.cs (cambia)
- src/Presentation/Text/ContentArgument.cs
- src/Presentation/Text/SettlerArguments.cs
- src/Presentation/Text/AgreementArguments.cs
- src/Presentation/Text/MessageComposer.cs (cambia)
- tests/Presentation.Tests/Text/AgreementTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: colono con nombre `O'Neil {x}`, `count` = 0, mod que redeclara `.gender`, idioma sin `language.genders` válido.

## Evidencias
**Tipo**: Lógica · **Exigido**:
- Lógica: test xUnit en `tests/Presentation.Tests/Text/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~AgreementTests`, con solo las firmas (constructores con `NotImplementedException`): 40 fallan y 1 pasa (`Types_DefaultSexIsUnknown`, que solo comprueba el orden del enum).
- `Ca31_TheArticleKeyIsNeverInsertedByTheComposer`, `Ca14_AnUnknownSexUsesTheOtherBranch`, `PluralName_…`: `System.NotImplementedException`.
- `Ca14_AnAbsentSettlerUsesTheOtherBranch` (`Expected: "Ha muerto alguien"`) y `Ca14_ASettlerGivenOnlyAsTextUsesTheOtherBranch` (`Expected: "Alex ha muerto"`): la aserción, porque nadie entrega `settler_sex`.
**Verde final** (lo rellena /dev-story): —

## Dependencias
- Depende de: `historia-002-fusion-por-capas-y-descubrimiento.md`, `historia-005-validador-de-entradas.md`, `historia-007-cultura-explicita-y-composicion.md`
- Desbloquea: 009, 016

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
