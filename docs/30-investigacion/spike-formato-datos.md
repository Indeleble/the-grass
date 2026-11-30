---
titulo: Spike — formato de data/ (TOML o JSON con esquema)
sistema: transversal
estado: borrador
fecha: 2026-11-30
relacionados:
  - docs/20-arquitectura/requisitos-tecnicos.md
  - docs/20-arquitectura/datos.md
  - docs/20-arquitectura/vision-general.md
  - docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md
  - docs/10-sistemas/produccion/recoleccion/pruebas.md
origen: SP-5 de vision-general.md (mini-spike pedido por el paquete, R-07)
resultado: pendiente
---

# Spike: formato de data/ (TOML o JSON con esquema)

## Pregunta
¿Qué formato de `data/` —JSON con comentarios (JSONC) o TOML— permite, con el .NET del proyecto (SDK 8.0.428), cargar un archivo real del juego y cumplir a la vez: validación con error «archivo, clave, motivo», versión de esquema con migración, parche por mod sobre un ID existente, convención `_mundo` validada y hash del conjunto de datos, con el menor coste en dependencias y código?

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-datos-002 | Formato de texto con comentarios y esquema (TOML o JSON con esquema), versión de esquema por archivo con migraciones, hash del conjunto de datos en el guardado y en SimCli | paquete R-07; `datos.md` |
| TR-datos-006 | Registro por ID que admite añadir, sustituir o parchear entradas (base y mods, en orden de carga); IDs de texto ASCII convertidos a enteros | paquete R-07, decisión 2; recursos, «Pendiente» |
| TR-datos-004 (de paso) | Convención `_mundo` (N-A1 a) y validación que la compruebe | revisión cruzada 30b |

## Decisiones que alimenta
ADR-0007 «Formato de datos, registro de contenido, validación y convenciones» (`vision-general.md`, decisión 4). Este spike no lo escribe.

## Restricciones
- Premisas de CLAUDE.md: `Simulation` en C# puro sin Godot (el cargador no puede usar `.tres` ni APIs de Godot); datos sin lógica; validación al arrancar y conversión a estructuras tipadas; mods de datos.
- ADRs vigentes: ninguno aprobado en este dominio.
- Determinismo exigido: los mismos datos dan el mismo hash en dos ejecuciones; además, el mismo contenido en JSON y en TOML debe dar el mismo hash (el hash se calcula sobre el modelo tipado, no sobre el texto).
- Hardware objetivo: [PREGUNTA] (abierto en R-04) · Máquina de medición: Windows 11 Home, Intel i7-13700HX, 32 GB, .NET SDK 8.0.428 (`global.json`). La GPU no interviene.
- Arranque: normal (sesión en paralelo `spike-datos`, sin usuario).
- Base de spikes: **no se copia** (`prototypes/base/`): ninguna pieza aplica (no hay terreno, Godot ni medición de rendimiento fina). [PREGUNTA: aplicada la recomendada — consola .NET propia]

## Opciones
### A. JSONC + JSON Schema (validador JsonSchema.Net)
JSON con comentarios y comas finales (`JsonCommentHandling.Skip`, `AllowTrailingCommas`, en la BCL). Esquema en JSON Schema 2020-12, que los editores usan para autocompletar. Origen: `datos.md` (inclinación recomendada). Ganaría si da errores con clave y línea y el esquema sirve también a los modders. Se descarta si la validación exige mucho código propio. Dependencia: la BCL **no trae validador de JSON Schema** (análisis propio, se comprueba) → NuGet `JsonSchema.Net` (MIT), solo en el prototipo.

### B. JSONC + modelo tipado (solo BCL)
El «esquema» son los registros C# (`required`, `JsonUnmappedMemberHandling.Disallow`) más reglas propias (rangos, conjuntos cerrados). Opción más simple que podría bastar: cero dependencias. Ganaría si los errores de System.Text.Json llevan ruta y línea. Se descarta si pierde errores (para en el primero) o no da esquema a los editores.

### C. TOML (Tomlyn) + el mismo JSON Schema tras convertir
TOML leído con NuGet `Tomlyn` (BSD-2), convertido a árbol JSON y validado con el mismo esquema que A. Origen: `datos.md` y paquete. Ganaría si es claramente más legible y la línea del error se recupera del árbol sintáctico. Se descarta si pierde información al convertir (tipos, fechas, enteros frente a decimales) o si las tablas largas son mucho más verbosas.

Comunes a las tres (código propio, independiente del formato, sobre el árbol genérico): migración de versión, capas base + mods con parche, comprobaciones cruzadas (masa = 1 si kg, IDs duplicados, `_mundo`) y hash canónico.

## Métricas y criterios (fijados el 2026-11-30, antes de medir)
Sin usuario: los criterios salen de `datos.md` y TR-datos-002/006; donde no hay, se aplica el recomendado y se marca. [PREGUNTA: aplicada la recomendada — criterios propuestos por la sesión]

| # | Métrica | Unidad | Cómo se mide | Carga | Criterio | Origen del criterio |
|---|---|---|---|---|---|---|
| M1 | Dependencias nuevas | n.º de paquetes, licencia | `.csproj` y `dotnet list package` | — | Informativo; menos es mejor | `datos.md` («sin dependencias nuevas») |
| M2 | Tamaño del archivo real | líneas y caracteres sin comentarios | contar en `scripts/medir.ps1` | `recursos` (9 recursos del MVP) | Informativo (legibilidad) | — |
| M3 | Errores localizados | casos detectados con archivo + clave (y línea) / casos | 10 archivos con un error inyectado cada uno | ver lista de casos | **10/10 con archivo y clave**; línea, deseable | `datos.md` «archivo, clave, motivo» |
| M4 | Todos los errores de un archivo de una pasada | sí/no | un archivo con 3 errores | — | Deseable (sí) | [PREGUNTA: aplicada la recomendada] |
| M5 | Migración v1 → v2 | correcta sí/no; líneas de código propias del formato | archivo v1 con la clave antigua | — | Correcta y sin código por formato | TR-datos-002 |
| M6 | Parche por mod | resultado correcto, origen guardado | mod que añade, sustituye y parchea | — | Correcto en las tres operaciones | TR-datos-006 |
| M7 | Convención `_mundo` | violaciones detectadas / violaciones | archivo `campamento` con 3 violaciones | — | 3/3, con la clase declarada en el esquema, no en el código | TR-datos-004; `datos.md` N-A1 |
| M8 | Hash del conjunto | igual entre 2 ejecuciones; igual JSON frente a TOML | `--hash` dos veces | `recursos` + `campamento` | Igual en ambos casos | TR-datos-002; determinismo |
| M9 | Tiempo de carga y validación | ms (mediana y máximo de 3, tras calentar) | `--bench` en Release | real y sintético de 1.000 recursos | Informativo: sin presupuesto aprobado de arranque | [PREGUNTA] presupuesto de arranque |

Casos de error de M3: (1) sintaxis rota; (2) clave desconocida (errata `masa_por_unidad_k`); (3) campo obligatorio ausente (`unidad`); (4) tipo erróneo (masa como texto); (5) masa ≤ 0; (6) unidad fuera del conjunto cerrado; (7) recurso en kg con masa ≠ 1; (8) etiqueta no declarada; (9) ID duplicado; (10) ID no ASCII (`leña`).

Pasadas máximas: 3 por medida. Lista cerrada: lo que no está aquí va a «Pendiente».

Cambios posteriores a los criterios: ninguno.

## Plan
- Se construye: consola .NET 8 en `prototypes/spike-formato-datos/` con lectores JSONC y TOML a un árbol común, validación por esquema (A/C) y por modelo tipado (B), reglas cruzadas, migración, capas de mods, hash; archivos de datos y casos de error; `scripts/medir.ps1`.
- Se corta: interfaz, gestor de mods, referencias entre tablas distintas, validaciones cruzadas entre sistemas (TR-datos-003), conversión a IDs enteros más allá de lo mínimo.
- Orden: M1 y M3 primero (pueden descartar opciones), luego M5–M8, M9 al final.
- Tiempo máximo: una sesión. [PREGUNTA: aplicada la recomendada]
- Código: `prototypes/spike-formato-datos/` · Salidas: `prototypes/spike-formato-datos/resultados/`

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|

## Resultados
Pendiente.

## Hipótesis del análisis propio
| Hipótesis | Estado | Dato |
|---|---|---|
| H1. «JSON con esquema» no añade dependencias (`datos.md`) | NO PROBADA | |
| H2. TOML es «algo verboso» en catálogos (`datos.md`) | NO PROBADA | |
| H3. La migración, el parche y `_mundo` no dependen del formato | NO PROBADA | |

## Conclusión
Pendiente.

## ADR propuesto
Pendiente.

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada] No se copia la base de spikes.
- [PREGUNTA: aplicada la recomendada] Criterios M4–M9 propuestos por la sesión.
- [PREGUNTA] Presupuesto de tiempo de arranque (M9).

## Revisión
Pendiente.
