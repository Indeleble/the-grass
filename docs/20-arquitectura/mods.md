---
titulo: Arquitectura — mods y TheGrass.ModApi
sistema: arquitectura
estado: borrador
fecha: 2026-12-03
relacionados:
  - docs/20-arquitectura/vision-general.md
  - docs/20-arquitectura/requisitos-tecnicos.md
  - docs/20-arquitectura/datos.md
  - docs/20-arquitectura/determinismo.md
  - docs/10-sistemas/partida/opciones-y-mods/especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/00-vision/descripcion-del-juego.md
  - docs/40-decisiones/adr-0012-guardado-y-carga.md
  - docs/40-decisiones/adr-0022-avisos.md
  - docs/40-decisiones/adr-0023-microclima.md
  - docs/40-decisiones/adr-0021-modapi-y-mods.md
  - docs/30-investigacion/spike-mods.md
---

# Mods y `TheGrass.ModApi`

> **Actualizado 2026-12-02 con ADR-0009, 0012, 0013 y SP-1b/7b/9:** el guardado de los mods queda fijado por ADR-0012 (sección `mod:<id>`, huella, reglas al cargar); **ADR-0021 hereda el gancho**.

> **Actualizado 2026-12-03 con ADR-0022 y ADR-0023 (aprobados):** ADR-0022 D9 fija el contrato de los avisos de mods (TR-avisos-005 queda parcial: falta la superficie de ADR-0021); ADR-0023 añade `lado_microclima_celdas` a los parámetros que un mod no cambia en una partida empezada.

> **Actualizado 2026-12-03 con ADR-0021 (aprobado):** decididas carga, aislamiento, versionado, guardado y superficie de `ModApi`. Este documento es el resumen; **donde difiera, manda el ADR**. SP-10 hecho (SUFICIENTE).

Requisitos: TR-mods-001 a 008, TR-obras-003, TR-edif-008, TR-avisos-005, TR-capas-004, TR-panel-003, TR-ocio-007, TR-cult-003, TR-proc-005, TR-mapa-006, TR-opciones-002, TR-tiempo-013. Los decide ADR-0021 (quedan `parcial` TR-mods-008, TR-capas-004, TR-ocio-007 y TR-opciones-002; ver el registro TR). Opciones y mods pone el gestor en el vertical slice; en el MVP la partida se crea sin mods.

## Premisas (CLAUDE.md, paquete R-07 decidido por el usuario)
- Tres niveles: datos, recursos (`.pck`) y código (ensamblados C#, opción A: confianza en los modders con aviso claro). La API deja sitio a un lenguaje con sandbox más adelante.
- Los mods de código solo referencian `TheGrass.ModApi` (pública, con versión), nunca Godot ni lo interno de `Simulation`. Un mod no escribe estado: **envía comandos**. Se ejecutan dentro de la simulación para que los tests sin ventana los carguen.
- Cada mod tiene manifiesto; un guardado registra mods, versiones, orden y huella; la misma semilla solo reproduce el mismo mundo con los mismos mods.

## Lo decidido (ADR-0021)
| Tema | Decisión | ADR |
|---|---|---|
| Tipos numéricos | `TheGrass.ModApi.Numerics` (cantidades, `Ratio`, acumulador, `DetMath`, distribuciones); una sola implementación. `Apportion`, `StableHash` y `KeyedRandom` se quedan en `Simulation`; el azar llega por `IModRandom` | D1 |
| Reparto | Frontera en `ModApi`; anfitrión (`Simulation.Mods`: fase 4 por ID, retención, `fallo_de_mod`; sin reflexión, archivos ni reloj); cargador sin Godot en `Content.Mods`; `.pck`, rutas y gestor en `Game` | D2 |
| Contexto de carga | `AssemblyLoadContext` coleccionable por mod que solo comparte `ModApi`; nunca `LoadFile` ni `LoadFrom`. Antes de cargar se inspecciona sin ejecutar: referencias a Godot o a otro `TheGrass.*`, o destino distinto de `net8.0`, bloquean; reloj, azar y `float` propios avisan | D3 |
| Carpeta y manifiesto | `user://mods/<id>/` con `mod.jsonc`; el tipo del mod se deduce de lo que trae | D4 |
| Orden de carga | F2; gobierna **solo** las capas de datos y los `.pck`. `Initialize`, fase 4, comandos y avisos, por comparación ordinal del ID | D5 |
| Versión | Semántica con lista dorada de la superficie; `0.x` hasta el cargador, `1.0.0` con él | D6 |
| Aislamiento | Excepción o **presupuesto de operaciones** agotado: se descartan comandos y avisos de la llamada y se emite `fallo_de_mod` (determinista). El tiempo de reloj solo es diagnóstico. Sin suspensión. Un bucle sin llamadas a la API cuelga el paso: `Game` lo dice y ofrece cerrar | D8 |
| Guardado | `IModSaveHook` sobre `mod:<id>` (versión del mod, `StateVersion`, bytes); `Save` pura y canónica; huella SHA-256 de lo que el juego carga; misma versión con otra huella avisa y deja entrar | D9 |
| Recursos | `.pck` con `replace_files = false` bajo `res://mods/<id>/`, tabla de archivos validada, sin scripts ni escenas de mods | D10 |
| Runtime | Referencia .NET 8 (exportado, SimCli, tests); editor en .NET 10 sin fijar; ruta crítica que compara el hash editor/SimCli | D11 |

Parámetros (`data/partida/mods`, técnicos, no parcheables): `presupuesto_operaciones_por_llamada` = 10.000, `presupuesto_operaciones_inicio` = 1.000.000, `aviso_tiempo_llamada_ms` = 2, `mod_sin_respuesta_s` = 10. Un mod tampoco cambia en una partida empezada `subpasos_por_dia_natural`, `paso_mundo_s` ni `lado_microclima_celdas`.

## Puntos de extensión (ADR-0021 D7)
| Punto | Cómo | Cuándo |
|---|---|---|
| Anuncios (paso, día, estación, año), lectura del tiempo, resultado de comandos propios, azar, avisos propios | Código | Primera versión (`ModApi`) |
| Colocar y demoler edificios; emisor de tramos y anuncio de tramo terminado | Código: fachadas tipadas | Primera versión, con cada sistema |
| Tipos de edificio, recursos, materiales, tipos de aviso, capas y columnas sobre campos publicados, cultivos, procesos, actividades de ocio, necesidades, sustratos y rasgos, opciones y teclas | **Solo datos** | Con el cargador |
| Estado propio en el guardado | Código: `IModSaveHook` | Con el cargador |
| Dueño de entradas y salidas de recursos; acción del jugador hacia un mod (`accion_de_mod`) | Código | Segunda tanda |
| Capa o columna calculada por código; tipos de comando propios | Código | Aplazados |
| Procesos de mod en las fases 2 y 3 | — | No entra |

Los lectores concretos de cada sistema entran en `ModApi` con la historia que los necesite, como versión MENOR.

## MVP y vertical slice (D12)
- **MVP:** tipos numéricos y contratos `0.x` en `ModApi`, test de superficie, anfitrión mínimo (fase 4, retención, excepciones, `fallo_de_mod`) probado con mods compilados en la solución, y el registro de contenido con `anadir`, `sustituir`, `parchear`. La partida se crea sin mods.
- **Vertical slice:** cargador, gestor, presupuesto de operaciones, `IModSaveHook`, `.pck`, `anadir_a` y `quitar_de`.

Lo que no es `ModApi`: el solver de agua (ADR-0001: los mods no lo ven), los procesos internos y el registro de contenido como objeto. La forma de las interfaces está en «Interfaces» de ADR-0021.

## Preguntas abiertas
1. Cerrada (SP-10 y ADR-0021 D3): contexto coleccionable por mod.
2. Cerrada (ADR-0021 D7): puntos de extensión de la primera versión.
3. Cerrada (ADR-0021 D8): presupuesto de operaciones y sin suspensión.
4. [PREGUNTA] Sin verificar en la historia del cargador (ADR-0021): desmontar un `.pck`, leer su tabla sin montarlo, `AssemblyDependencyResolver` sin `.deps.json`, los tres archivos de `--export-pack`; Linux y macOS.
