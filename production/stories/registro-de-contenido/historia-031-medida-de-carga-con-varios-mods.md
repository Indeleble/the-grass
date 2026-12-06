# Historia 031: Medida de la carga con varios mods

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-mediciones
> **Versión del manifiesto**: 2026-12-05
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado)
**Pruebas**: criterios de ADR-0007 (M9)
**Requisitos**: TR-datos-001, TR-datos-002
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: 2 s para el juego base y 500 ms por mod.
**Versión del ADR**: 2026-11-30
**Ensamblado**: tests
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: medir en `Release`, con el equipo libre, y anotar máquina y cifras.
- Prohibido: meter las medidas en la batería normal; optimizar sin consultar.
- Límite: 500 ms por mod (a confirmar), juzgado con la primera carga.

## Criterios de aceptación
- [x] CA-RC022-2 (decisión 6, 2026-12-05): el test juzga los 500 ms con la primera carga y se cumple con un mod (163-198 ms plano, 313-336 ms con ramas) — `ContentLoaderPerformanceTests.Mod_PlainSchema` y `Mod_BranchedSchema`; se marca en la historia 022 (lo hace la principal).
- [x] TD-120: se mide lo que añade cada mod con 2, 5 y 10 mods, con y sin ramas, y se anota — `TwoMods_*`, `FiveMods_*`, `TenMods_*` (tabla en Evidencias). **El límite de 500 ms por mod NO se cumple con 5 mods con ramas ni con 10 mods**: la decisión es de la principal y del usuario.

## Archivos
- tests/Simulation.Tests/Content/ContentLoaderPerformanceTests.cs

## Casos de prueba
N/A — medida (tests explícitos, fuera de la batería normal)

## Evidencias
**Tipo**: Integración · **Exigido**: cifras anotadas.
**Fallo inicial**: `TheGrass.Simulation.Tests.exe -explicit only -method ...ContentLoaderPerformanceTests.TwoMods_PlainSchema` → `System.NotImplementedException : 2 mods, branched False` (commit 7871cb6).
**Verde final**: commit ed91bb1. `dotnet build` 0 warnings · `dotnet format --verify-no-changes` OK · `dotnet test TheGrass.sln` 2747 pasan, 0 fallan (los de medida son explícitos y no corren en la batería).

**Medida** (2026-12-06). Máquina: Intel i7-13700HX (16 núcleos, 24 hilos), 32 GB, Windows 11, equipo inactivo a propósito. Build `Release`, .NET 8. Cada método en su propio proceso (`-explicit only -method …`), 3 procesos por método, 7 rondas por proceso: la ronda 1 es la primera carga. Cada mod = 1.000 cambios (500 añadidos + 500 parches, en 2 tablas); base = 1.000 entradas. «Añade» = carga con mods − carga base de la misma ronda (la base se carga justo antes, en el mismo proceso, así que la primera carga con mods ya tiene el JIT de la base caliente). Cifras: ms por mod; rango de los 3 procesos.

| Mods | Esquema | 1.ª carga, por mod | Mediana posteriores, por mod | Máx. posteriores |
|---|---|---|---|---|
| 1 | plano | 163-198 | 220-313 | 370-389 |
| 1 | ramas | 313-336 | 360-406 | 498-560 |
| 2 | plano | 308-330 | 225-237 | 366-404 |
| 2 | ramas | 461-519 | 367-389 | 557-677 |
| 5 | plano | 412-426 | 280-297 | 304-323 |
| 5 | ramas | **635-703** | 487-504 | 512-534 |
| 10 | plano | **528-584** | 450-483 | 475-511 |
| 10 | ramas | **900-931** | 819-846 | 850-898 |

Base sin mods (1.000 entradas), 1.ª carga: 219-229 ms plano, 290-298 ms con ramas (límite 2.000 ms). Variación entre procesos: ≈ ±5 % en la primera carga del base; ±10-15 % en lo que añaden 1-2 mods (la resta amplifica el ruido); ≈ ±5 % con 5-10 mods.
**Hallazgo**: el coste por mod **crece con los mods ya cargados** (plano: 163-198 → 308-330 → 412-426 → 528-584 ms por mod con 1, 2, 5, 10 mods), es decir, el total crece más que linealmente (10 mods plano: 5,3-5,8 s; con ramas 9,0-9,3 s). Causa probable (sin perfilar): `LayerValidator` (línea ~269) vuelve a validar con el esquema **toda la tabla compuesta** tras cada capa (`Schema.ValidateComposed(layer.Origin, entries)`), de modo que cada mod paga las entradas acumuladas. Qué cambiaría si hace falta cumplir: validar tras cada capa solo las entradas tocadas por ella (y las que las referencian) y la tabla completa una vez al final; o bien confirmar que el límite se refiere a un mod aislado. Aceptar o optimizar lo decide la principal con el usuario.

## Dependencias
- Depende de: historias 022 y 029 de esta épica
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-06 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: tests/Simulation.Tests/Content/ContentLoaderPerformanceTests.cs
1. Los tests de 5 y 10 mods (y 2 con ramas) fallan su aserción de 500 ms por mod, que es el hallazgo medido — Consecuencia: ninguna en la batería (son explícitos); quien los ejecute verá FAIL hasta que se decida optimizar o cambiar el límite — Propuesta: deuda (disparador: decisión sobre TD-120)
2. La «primera carga con mods» se mide tras cargar el base en el mismo proceso, por lo que no incluye el JIT en frío del código base compartido — Consecuencia: subestima unos pocos ms el arranque real con mods — Propuesta: descartar
3. Cada método tarda hasta ~1 min con 10 mods y ramas (7 rondas) — Consecuencia: ninguna — Propuesta: descartar

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 2 de 2 · **Desviaciones**: sin soak (no cambia la simulación); límite de 500 ms por mod incumplido con 5+ mods, ver Evidencias · **Evidencias**: tests explícitos, tabla de medida
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- ninguna
