---
titulo: Arquitectura — mods y TheGrass.ModApi
sistema: arquitectura
estado: borrador
fecha: 2026-11-30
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
---

# Mods y `TheGrass.ModApi`

> **Actualizado 2026-12-02 con ADR-0009, 0012, 0013 y SP-1b/7b/9:** el guardado de los mods queda fijado por ADR-0012 (sección `mod:<id>`, huella, reglas al cargar); **ADR-0021 hereda el gancho**.

> **Actualizado 2026-12-03 con ADR-0022 y ADR-0023 (aprobados):** ADR-0022 D9 fija el contrato de los avisos de mods (TR-avisos-005 queda parcial: falta la superficie de ADR-0021); ADR-0023 añade `lado_microclima_celdas` a los parámetros que un mod no cambia en una partida empezada.

Requisitos: TR-mods-001 a 008, TR-obras-003, TR-edif-008, TR-avisos-005, TR-capas-004, TR-panel-003, TR-ocio-007, TR-cult-003, TR-proc-005, TR-mapa-006, TR-opciones-002, TR-tiempo-013. Decide ADR-0021 (Fable, tras SP-10). Opciones y mods pone el gestor en el vertical slice; en el MVP la partida se crea sin mods.

## Premisas (CLAUDE.md, paquete R-07 decidido por el usuario)
- Tres niveles: datos, recursos (`.pck`) y código (ensamblados C#, opción A: confianza en los modders con aviso claro). La API deja sitio a un lenguaje con sandbox más adelante.
- Los mods de código solo referencian `TheGrass.ModApi` (pública, con versión), nunca Godot ni lo interno de `Simulation`. Un mod no escribe estado: **envía comandos**. Se ejecutan dentro de la simulación para que los tests sin ventana los carguen.
- Cada mod tiene manifiesto (id, versión, versión de ModApi, dependencias); un guardado registra mods, versiones y orden; la misma semilla solo reproduce el mismo mundo con los mismos mods.

## Qué falta decidir (ADR-0021)
| Tema | Requisito | Notas |
|---|---|---|
| Versionado | TR-mods-004 | F1 de opciones y mods: semántico; mayor distinto incompatible; `modapi_min` ≤ V < `modapi_max_excl` |
| Carga | TR-mods-003 | Orden F2 (dependencias primero, luego el orden del jugador). Ensamblado antes que su `.pck` (documentación 4.7, verificado). `ProjectSettings.LoadResourcePack` sobrescribe rutas iguales salvo con `replace_files = false` (verificado): carpeta propia por mod |
| Contexto de carga | TR-mods-003, 005 | `Assembly.LoadFile` (lo que muestra la documentación) frente a `AssemblyLoadContext` coleccionable (descarga, conflictos de versión): **sin verificar** con Godot 4.7.2; los mods solo cambian en el menú principal, así que la descarga en caliente no hace falta en el MVP |
| Aislamiento | TR-mods-005 | Cada llamada a un mod con captura de excepción y medida de tiempo; excedido o fallido: aviso informativo con el nombre, comandos pendientes descartados (opciones y mods, regla 21). Mismo proceso: no hay límite de memoria real; se mide y se avisa |
| Determinismo | TR-mods-006 | Azar con la clave del mod (`determinismo.md` §4); sin reloj; suscriptores por identificador estable (tiempo, regla 12) |
| Guardado | TR-mods-006 | **Ya fijado (ADR-0012):** sección `mod:<id>` de bytes opacos con la versión del mod, dentro del hash; cabecera con ID, versión y orden de los mods. **Queda para ADR-0021:** la superficie del gancho sobre esa sección y la huella de contenido por mod |
| Mods e IDs al cargar | TR-guardado-003 (resuelto) | ADR-0012 D11 y D12: mandan el orden y el conjunto del guardado; mod ausente, de otro mayor o con error bloquea (regla 20); otra versión menor avisa y entra; un ID ausente se resuelve con alias de migración o se rechaza la carga; un valle que no se regenera igual, instantánea o rechazo |
| Parámetros guardados | — | `subpasos_por_dia_natural`, `paso_mundo_s` y `lado_microclima_celdas` no los cambia un mod en una partida empezada (ADR-0002 P7, ADR-0013, ADR-0023 D1) |
| Registro de opciones y acciones | TR-mods-007 | Mismo formato que `data/`; conflictos de teclas por contexto validados al activar |

## Puntos de extensión que piden las especificaciones (TR-mods-008)
| Especificación | Qué pide |
|---|---|
| construccion/obras | Emisor de tramos: comandos de encargo, cancelación y prioridad; evento de tramo terminado |
| construccion/edificios | Colocar y demoler por comando; declarar tipos (datos) |
| interfaz/avisos | Tipos de aviso declarados en datos (también críticos); emisión desde un mod de código. **Contrato fijado por ADR-0022 D9:** el mod declara sus tipos en el catálogo con la misma validación; un mod de código emite en la fase 4 por una interfaz de `ModApi` equivalente a `IAlertSink`, limitada a los tipos de su mod, y sus filas entran en el búfer del paso en el orden de los suscriptores (por identificador de mod); `fallo_de_mod` lo emite el anfitrión dentro de `Simulation` con clave (mod, día). Falta la superficie (ADR-0021), y si un fallo por tiempo excedido es determinista |
| interfaz/capas-de-informacion | Publicar una capa (datos o código) |
| capas/panel-del-colono | Añadir atributos, categorías, secciones o columnas |
| agricultura/cultivos | Añadir un cultivo por código y registrarlo en el guardado |
| produccion/procesos | Si un mod de código puede añadir tipos de proceso o solo datos |
| colonos/ocio | Qué parte de una actividad es dato y qué comportamiento es declarable |
| colonos/necesidades | Serializar la lista de necesidades de un mod |
| mundo/generacion-del-mapa | Sustratos y rasgos del valle por datos |

Recomendada para el MVP: solo la frontera (contratos de lectura y comandos) y el registro de contenido con capas de carga (`datos.md`); el cargador y los puntos de código, con el gestor en el vertical slice.

## Esbozo de contratos (propuesta, sin versión todavía)
```csharp
namespace TheGrass.ModApi;

public interface IMod
{
    // Called once after the mod's data is registered; no state access yet.
    void Initialize(IModContext context);
}

public interface IModContext
{
    string ModId { get; }
    IWorldReader World { get; }          // read-only, published state of the current step
    ICommandSink Commands { get; }       // commands applied in phase 1 of the next step
    IKeyedRandom Random { get; }         // seed-derived, keyed by (mod, entity, day, purpose, index)
    void Subscribe(Announcement kind, string subscriberId, Action<AnnouncementInfo> handler);
    void RegisterSaveHook(IModSaveHook hook);
}

// Maps to the mod:<id> section of the save file (ADR-0012); final surface is ADR-0021.
public interface IModSaveHook
{
    int Version { get; }
    byte[] Save();
    void Load(int version, ReadOnlySpan<byte> data);
}
```
Lo que no es ModApi: el solver de agua (ADR-0001: los mods no lo ven), los procesos internos, el registro de contenido como objeto (los mods aportan datos, no código que lo toque).

## Preguntas abiertas
1. [PREGUNTA] Contexto de carga de ensamblados con Godot 4.7.2 (SP-10).
2. [PREGUNTA] Qué puntos de extensión de código entran en la primera versión de ModApi.
3. [PREGUNTA] Límite de tiempo por llamada y política de reintento.
