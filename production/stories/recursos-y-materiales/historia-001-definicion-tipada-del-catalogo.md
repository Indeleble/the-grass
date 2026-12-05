# Historia 001: Definición tipada de un recurso y unidades

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-recursos-001
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), reglas 1, 3, 4 y 5; F2
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-01, CA-02, CA-05 (parte de datos)
**Requisitos**: TR-recur-004
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado); ADR-0004 (D3, aprobado)
**Resumen del ADR**: el catálogo se convierte al cargar en tipos de `Simulation` con IDs de texto a entero; las cantidades son enteros en unidad mínima.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tipos de datos en `Simulation`; cantidades `long` en cm³, g, 0,1 L; `checked`.
- Prohibido: IDs enteros entre ejecuciones; valores de balance en el código.
- Límite: los bucles no buscan por texto.

## Criterios de aceptación
- [x] CA-01: GIVEN un recurso con unidad «toneladas» WHEN se construye THEN se rechaza nombrando el recurso y el campo. — `Create_UnknownUnit_IsRejectedNamingTheResourceAndTheField`
- [x] CA-02: masa por unidad 0 o −1 se rechaza; 0,001 se acepta; un recurso en kg con masa 2 se rechaza y con 1 se acepta. — `Create_MassPerUnitNotPositive_…`, `Create_MassPerUnitOfOneGram_IsAccepted`, `Create_KilogramResourceWithAnotherMass_…`, `Create_KilogramResourceWithMassOne_IsAccepted`
- [x] CA-REC001-3: unidades admitidas: los textos `m3`, `kg`, `l`, `pieza`; `M3`, `m³`, ` kg `, vacío o `fanega` se rechazan con `FormatException` (confirmado por el usuario, 2026-12-05: textos y tipo de excepción); `default` de la unidad no es válido. — `Parse_AdmittedText_GivesItsUnit`, `Parse_AnyOtherText_IsAFormatError`, `DefaultUnit_IsNotValid`
- [x] CA-05 (datos): una cantidad de 2,5 de un recurso en piezas se rechaza al convertir. — `ToMinimumUnits_AmountFinerThanTheMinimumUnit_IsRejected`
- [x] CA-REC001-5: masa de una cantidad (F2) exacta en gramos, sin pérdida de resto no declarada. — `MassOf_WholeGrams_HasNoRemainder`, `MassOf_FractionOfAGram_IsDeclaredAsRemainder`, `MassOf_ProductBeyondLongWithAResultThatFits_IsExact`, `MassOf_ResultBeyondLong_Overflows`
- [x] Determinismo: la asignación de enteros depende solo del conjunto de IDs. — `Table_EntriesInAnotherOrder_GetTheSameIntegersAndHash`, `Hash_TagsAndAttributesDeclaredInAnotherOrder_IsTheSame`
- [x] Rendimiento: sin impacto por paso. — nada de lo añadido se ejecuta por paso (revisión de código; ningún proceso lo usa)

## Notas de implementación
- Reutiliza `ContentTable` y los tipos de cantidad de la épica de números. La lectura de JSONC es la historia 002.
- Los tipos de cantidad (`Mass`, `Volume`, `WaterVolume`, `Ratio`) viven en `TheGrass.ModApi` (manifiesto 2026-12-03d).

## Fuera de alcance
- Historia 002: esquema y validaciones cruzadas. 003: `data/`.

## Archivos
- src/Simulation/Resources/ResourceDefinition.cs
- src/Simulation/Resources/ResourceUnit.cs
- src/Simulation/Resources/ResourceAttributeDefinition.cs
- src/Simulation/Resources/ResourceMass.cs
- tests/Simulation.Tests/Recursos/ResourceDefinitionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Recursos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Tests.Recursos" --logger "console;verbosity=minimal"`, con solo las firmas:
```
Create_UnknownUnit_IsRejectedNamingTheResourceAndTheField [FAIL]
   Expected: typeof(System.FormatException)  Actual: typeof(System.NotImplementedException)
MassOf_FractionOfAGram_IsDeclaredAsRemainder [FAIL]
   System.NotImplementedException : The method or operation is not implemented. (ResourceDefinition.Create)
Con error! - Con error: 44, Superado: 0, Omitido: 0, Total: 44
```
Los 44 casos de `ResourceDefinitionTests` fallan por `NotImplementedException` en las firmas vacías.

**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"` → 1723 pasan, 0 fallan, 0 omitidos. `dotnet build` sin advertencias; `dotnet format --verify-no-changes` sin cambios.

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario); desviación aceptada.
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-04c (opción (a), decisión del usuario). Las reglas de la historia no cambian; los tipos de cantidad viven en `ModApi`. Las versiones de los ADR coinciden.
- `ResourceAttribute.cs` pasa a `ResourceAttributeDefinition.cs`: el analizador CA1711 prohíbe tipos acabados en `Attribute`.
- Implementada por la propia sesión, sin `godot-csharp-specialist` (el prompt pedía no usar subagentes).
- Sin constancia de `/story-readiness` previo.

## Decisiones propias
- Nombres de campo en los errores: `unidad` y `masa_por_unidad_kg`; la historia 002 debe usarlos en el esquema. (`ResourceDefinition.cs`)
- Unidad desconocida → `FormatException`; masa no válida y cantidad no exacta → `ArgumentException`; cantidad negativa → `ArgumentOutOfRangeException`; desbordamiento → `OverflowException`.
- La masa por unidad se recibe como `Mass` (g enteros): una masa más fina que 1 g la rechaza la conversión desde texto. (`ResourceDefinition.cs`)
- Las cantidades en `l` van en 0,1 L (ADR-0004, agua) y las piezas en unidades. (`ResourceUnit.cs`)
- F2 devuelve gramos enteros y el resto como `Ratio` de gramo. (`ResourceMass.cs`)
- Etiquetas, atributos y valores discretos se guardan en orden ordinal: el orden de escritura no cuenta, tampoco en el hash. (`ResourceDefinition.cs`, `ResourceAttributeDefinition.cs`)
- La definición no guarda el ID (es la clave de `ContentTable`) ni, todavía, el nombre visible ni el deterioro.

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-001-registro-por-id.md; production/stories/numeros-exactos/historia-002-cantidades-por-magnitud.md
- Condición previa cumplida: permiso del usuario concedido (2026-12-05) para crear `src/Simulation/Resources/` y `tests/Simulation.Tests/Recursos/`.
- Desbloquea: historias 002 y 005

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — no ejecutado: no existe SimCli; desviación aceptada por el usuario
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, no cambia lo visible
- [x] /revisar-codigo aprobado. — APPROVED WITH SUGGESTIONS, sin cambios obligatorios

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 7 de 7 (aplazados: ninguno). CA-05 solo en su parte de datos (conversión); la entrada por comando durante la partida no es de esta historia.
**Desviaciones**: aceptadas por el usuario: soak no ejecutado (no existe SimCli); sin `/story-readiness`; sin especialista; rendimiento comprobado por revisión; `ResourceAttribute.cs` renombrado a `ResourceAttributeDefinition.cs`. Las demás, en «Desviaciones».
**Evidencias**: al cerrar, `dotnet build --no-incremental` con 0 advertencias y 0 errores; `dotnet test tests/Simulation.Tests` 1723 pasan, 0 fallan, 0 omitidos; `dotnet format --verify-no-changes` sin cambios; `68d58b8` (test, con las firmas) anterior a `d83258f` (feat); `5914b64` añade después casos al test del hash. Soak: no ejecutado. Capturas: N/A.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (en la sesión de desarrollo, sin cambios obligatorios); sugerencias 1 a 4 pasan como notas a la historia 002 (las pone la sesión principal), 5 y 6 descartadas · **Captura revisada por**: N/A

## Decisiones fuera del diseño
Todas se quedan (decisión del usuario, 2026-12-05).
- Nombres de campo en los errores: `unidad` y `masa_por_unidad_kg`; la historia 002 debe usarlos en el esquema (`ResourceDefinition.cs`).
- Textos de unidad admitidos `m3`, `kg`, `l`, `pieza`, exactos; `default` no es una unidad (`ResourceUnit.cs`).
- Tipos de excepción: unidad desconocida `FormatException`; masa no válida y cantidad no exacta `ArgumentException`; cantidad negativa `ArgumentOutOfRangeException`; desbordamiento `OverflowException` (`ResourceDefinition.cs`, `ResourceUnit.cs`, `ResourceMass.cs`).
- La masa por unidad se recibe como `Mass` en gramos enteros: una más fina que 1 g la rechaza la conversión desde texto (`ResourceDefinition.cs`).
- Las cantidades en `l` van en 0,1 L y las piezas en unidades (`ResourceUnit.cs`).
- F2 devuelve gramos enteros y el resto como `Ratio` de gramo (`ResourceMass.cs`).
- Etiquetas, atributos y valores discretos en orden ordinal: el orden de escritura no cuenta, tampoco en el hash (`ResourceDefinition.cs`, `ResourceAttributeDefinition.cs`).
- La definición no guarda el ID ni, todavía, el nombre visible ni el deterioro (`ResourceDefinition.cs`).
