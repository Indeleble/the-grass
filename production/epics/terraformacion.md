# Épica: Terraformación
> **Capa**: Funcionalidad · **Estado**: Lista · **Historias**: 24
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` · **Módulo**: `TheGrass.Simulation.World.Terraforming`
> **Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: **borrador**)
> **Manifiesto de control**: 2026-12-08b · Creada el 2026-12-11 por orden del usuario, sin informe de puerta de fase propio.

## Visión general
Encargos de allanar, excavar y elevar que cambian la rejilla por tramos, con taludes, muros, roca, acopios y balance exacto de tierra. En el modo de validación los tramos se aplican directamente, sin colonos; obras y transporte son dobles en los tests.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0008 | Rejilla, columna de estratos, edición por comandos y orden canónico | aprobado |
| ADR-0016 | Evaluador puro del plano, incremental y fuera del hilo principal | aprobado |
| ADR-0003 | Comandos: validar sin mutar y orden total | aprobado |
| ADR-0004 | Números exactos | aprobado |
| ADR-0012 | Guardado por secciones | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-terra-002 a 006 | Entidades, volúmenes exactos, clave de comandos, rango de altura, invalidaciones | ✅ (ver registro TR) |
| TR-terra-008 a 011 | Escalón abierto, referencia de roca, columna de estratos, plano incremental | ✅ (ver registro TR) |

TR-terra-001 (render) está en la épica de render del terreno.

## Historias
Permisos: **P-F** `src/Simulation/World/Terraforming/` + `tests/Simulation.Tests/World/Terraforming/` · **P-D** `data/world/terraforming/`. La historia 001 pide los dos; las demás usan P-F.

| # | Historia | Tipo | Estado | ADR | Permiso |
|---|---|---|---|---|---|
| 001 | Parámetros en datos | Datos | Lista | 0004 | P-F, P-D |
| 002 | Trabajo y material | Lógica | Lista | 0004 | P-F |
| 003 | Talud y muro como fórmulas | Lógica | Lista | 0004 | P-F |
| 004 | Tramos y orden | Lógica | Lista | 0008 | P-F |
| 005 | Talud sobre la rejilla | Lógica | Lista | 0008, 0016 | P-F |
| 006 | Encargos como estado | Lógica | Lista | 0005, 0006 | P-F |
| 007 | Confirmar y validez | Lógica | Lista | 0003 | P-F |
| 008 | Aplicar tramo en validación | Integración | Lista | 0008 | P-F |
| 009 | Balance de tierra | Lógica | Lista | 0004, 0008 | P-F |
| 010 | Acopios | Lógica | Lista | 0006, 0008 | P-F |
| 011 | Reservas de tierra | Lógica | Lista | 0003, 0004 | P-F |
| 012 | Muros | Lógica | Lista | 0006, 0008 | P-F |
| 013 | Roca y paredes | Lógica | Lista | 0008, 0009 | P-F |
| 014 | Respetar caminos | Integración | Lista | 0016, 0003 | P-F, P-R de caminos |
| 015 | Cancelar | Lógica | Lista | 0003 | P-F |
| 016 | Cierres y escalón abierto | Lógica | Lista | 0006, 0008 | P-F |
| 017 | Agua sobre un tramo | Integración | Lista | 0001, 0002 | P-F, P-W de hidrología |
| 018 | Conexión con el agua | Lógica | Lista | 0009 | P-F |
| 019 | Lotes de terraza | Lógica | Lista | 0003 | P-F |
| 020 | Aceptación de extracción | Lógica | Lista | 0003, 0008 | P-F |
| 021 | Evaluador del plano | Lógica | Lista | 0016 | P-F |
| 022 | Guardado | Integración | Lista | 0012 | P-F |
| 023 | Balances, determinismo y soak | Integración | Lista | 0002, 0007 | P-F |
| 024 | Plantas y montones | Integración | **Bloqueada** (vegetación) | 0003, 0006 | P-F |

«Estado: Lista» no significa lanzable: cada historia dice sus dependencias.

Fuera de esta épica: marcas y avisos (regla 15, CA-34a a 34d), capturas (CA-38 a 38c), obras con colonos, transporte, la herramienta de terreno y el render.

## Dependencias
- Rejilla del terreno (hecha), comandos, entidades, recursos y materiales; generación del mapa (datos de roca y mapa del agua), hidrología (lámina por celda), caminos (huellas).
- Desbloquea: minería, caminos de rasante fija con colonos, herramienta de terreno.

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done.
- Casos de `docs/10-sistemas/mundo/terraformacion/pruebas.md` verificados.
