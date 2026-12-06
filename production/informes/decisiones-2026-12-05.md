# Decisiones del usuario (2026-12-05)

Repaso una a una de lo que estaba aplicado sin confirmar o sin decidir. Encargo posterior: cerrar todo lo abierto y después arreglar toda la deuda técnica.

| # | Tema | Decisión | Qué hay que hacer | Estado |
|---|---|---|---|---|
| 1 | Mods y archivos de parámetros sueltos | Dejarlo para más adelante (hoy no pueden) | Pregunta abierta en registro-de-contenido 014 | Pendiente |
| 2 | `x-ref` hacia un archivo de parámetros | No se permite | Quitar la marca; TD-121 se arregla con la deuda | Pendiente |
| 3 | `.jsonc` sin cargador | Sigue siendo error, pero se ignoran los ocultos y los que empiezan por punto | Código | Pendiente |
| 4 | `$ref` en esquemas | Permitir entre archivos | Historia nueva | Pendiente |
| 5 | Datos de tiempo del mundo | Conforme | Quitar la marca en bucle-y-hash 004 | Pendiente |
| 6 | Límite de 500 ms por mod | Se juzga con la primera carga | CA-RC022-2 cumplido; el test exige la primera carga; TD-120 se reduce a varios mods y esquemas reales | Pendiente |
| 7 | Textos para modders | El de migración se queda; el de anidamiento excesivo se aclara en español | Código | Pendiente |
| 8 | Errores de carga en cascada | Conforme | Quitar las marcas | Pendiente |
| 9 | Tasas frente a duraciones | Marca obligatoria en el esquema; no se deduce del nombre | Historia nueva | Pendiente |
| 10 | Formato de las huellas | Conforme, sin byte de versión | Quitar las marcas | Pendiente |
| 11 | Marcas técnicas antiguas en historias cerradas | Confirmadas todas | Quitar las marcas | Pendiente |
| 12 | Derribo de un almacén | Reparto a partes iguales entre sus celdas | Quitar la marca en recursos 015 | Pendiente |
| 13 | Archivos de guardado (TR-guardado-007) | Redactar un ADR en borrador | ADR | Pendiente |
| 14 | Descarte de un viaje encadenado | Lo hace la cola | Quitar la marca en comandos 009 | Pendiente |
| 15 | CA-56 y regla 11 de tiempo | Corregir según ADR-0002 D9 | Documentos aprobados | Pendiente |
| 16 | Marcas de historias sin programar | Confirmadas todas | Quitar las marcas | Pendiente |
| 17 | Límites de código | Umbrales confirmados como guía; el límite de 6 archivos deja de contar los tests | `CLAUDE.md`, reglas y skills | Pendiente |

Encargo posterior del usuario: «arreglamos la deuda que tenga sentido y se pueda arreglar».

## Segunda ronda (2026-12-05): ADR-0025 y rutas
| # | Tema | Decisión |
|---|---|---|
| A1 | Carpeta de partidas | `%APPDATA%\The Grass` (carpeta de usuario propia) |
| A2 | Subcarpeta | `partidas` |
| A3 | Nombre de archivo | El nombre visible saneado, con contador si se repite |
| A4 | Extensión | `.tgsave` |
| A5 | Escritura | Temporal con volcado a disco y renombrado |
| A6 | Temporal propio tras un fallo | Se borra al momento |
| A7 | Temporales huérfanos | Se barren al arrancar |
| A8 | Ensamblado | `Content` (carpeta nueva `src/Content/Saves/`) |
| A9 | Plataformas del MVP | Solo Windows se comprueba |
| G1 | Diagonal junto a una celda ocupada sin muro | Se permite (se recogerá en ADR-0014) |

## Tercera ronda (2026-12-05): idioma y traducción
El usuario: «Programación, modding, etc exclusivamente en inglés pero el juego debe poder traducirse a varios idiomas».

| # | Tema | Decisión |
|---|---|---|
| I1 | Claves de `data/`, marcas de esquema, operaciones de mod, identificadores y rutas en español | Pasan a inglés ya, antes de seguir con contenido nuevo |
| I2 | Mensajes de error de la carga de datos | Solo inglés |
| I3 | Idiomas del juego | Inglés como texto de referencia y respaldo, más español |
| I4 | Documentos de diseño, ADR, historias y conversación | Siguen en español; solo cambian los identificadores técnicos que citan, con tabla de equivalencias |

Antes de programar: ADR de identificadores en inglés (con la tabla) y ADR del sistema de traducción, ambos para aprobación del usuario.

Responder no aprueba ADR-0025: sigue en borrador hasta su revisión y aprobación. Estado de la primera ronda: aplicadas las decisiones 3, 7, 15 y 17; la 4 y la 9 hechas en las historias 028 y 029 (cerradas e integradas el 2026-12-06); la 6 en la 031; la 13 en ADR-0025.

## Cuarta ronda (2026-12-05): preguntas de ADR-0026, ADR-0027 y ADR-0025
Responder no aprueba ningún ADR: siguen en borrador. Respuestas recogidas en los tres el 2026-12-05; pendientes `TR-idioma-001` a `005`, el glosario y las preguntas nuevas de los ADR.

| # | Tema | Decisión |
|---|---|---|
| P1 | «partida» en inglés | `game` (no la recomendada; ojo a la confusión con el ensamblado `src/Game`) |
| P2 | Ortografía | Británica (se quedan `CubicMetre` y `Litre`) |
| P3 | Reparto de la migración | 6 historias de ≤6 archivos sin contar tests |
| P4 | Migración de esquema | Excepción: sin pasos, `schema_version` sigue en 1 |
| P5 | Nombres en especificaciones aprobadas | Sistema a sistema, antes de su primera historia de datos |
| P6 | Glosario | Aceptado, con ortografía británica |
| P7 | `TR-idioma-001` | Se añade |
| P8 | Glosario vivo | `docs/20-arquitectura/glosario-de-identificadores.md` |
| T1 | Formato de los textos | PO de Godot (no la recomendada) |
| T2 | Ubicación | Carpeta central `data/locale/<lang>/` |
| T3 | Sintaxis de las frases | ICU MessageFormat con librería externa (no la recomendada; la librería concreta se propone y se verifica su licencia antes de añadirla) |
| T4 | Géneros | Concordancia desde el inicio (no la recomendada) |
| T5 | Textos de mods | Fusión por clave, gana el último |
| T6 | Nombres de colonos | Lista única para todos los idiomas |
| T7 | Cambio de idioma | Sin reiniciar |
| T8 | Unidades | Solo métrico |
| T9 | `TR-idioma-002` a `005` | Se añaden |
| T10 | API de texto para mods de código | Fuera del MVP |
| T11 | Especificación | Nueva: `interfaz/idioma-y-textos` |
| A2' | Subcarpeta de guardado | `saves` (sustituye a `partidas` de A2) |

## Quinta ronda (2026-12-05): preguntas nuevas de ADR-0025, 0026 y 0027
Pendiente llevarlas a los ADR y proponer el cambio de `colonos/ciclo-de-vida` (aprobada).

| # | Tema | Decisión |
|---|---|---|
| N1 | Sexo del colono | Los colonos tienen sexo; poder gestar es consecuencia del sexo femenino; los textos se personalizan por sexo |
| N1b | Parejas | Se forma cualquier pareja; solo tiene hijos la de mujer y hombre |
| N1c | Nombres de colonos | Lista única entre idiomas, separada en mujer, hombre y neutra; quien no se relaciona solo de forma heterosexual lleva nombre neutro |
| N1d | Orientación | Fijada al nacer: heterosexual, homosexual o bisexual, con probabilidades en `data/`; cada cual se empareja según la suya; heterosexual lleva nombre según su sexo y las otras dos, neutro |
| N2 | Librería ICU | MessageFormat 8.0.0, con permiso para añadirla cuando llegue la historia que la use |
| N3 | Lector de PO | Propio, en `Content` |
| N4 | Género de un nombre | Clave `<key>.gender` |
| N5 | Plural de un nombre | El `.name` puede ser un patrón `plural` |
| N6 | `#` en plurales | Prohibido |
| N7 | Mod que cambia un nombre sin su género | Hereda y diagnostica |
| N8 | Errores de texto en un mod | De forma, mod con error; de significado, se descarta la entrada |
| N9 | Huella del mod | Los `.po` cuentan |
| N10 | PO sin JSON Schema | Se valida por código y se anota la excepción |
| N11 | Carpetas nuevas | Permitidas: `src/Content/Locale/` y `src/Presentation/Text/` |
| Q1 | `Game` en C# | Prohibido como carpeta, espacio de nombres o tipo fuera de `src/Game`; `GameSession` si hace falta |
| Q2 | Verbos británicos | `-ise` |
| A10 | Nombre de archivo de reserva | `game` |

## Sexta ronda (2026-12-06): propuesta de sexo y orientación (ciclo de vida)
Sobre `docs/10-sistemas/colonos/ciclo-de-vida/propuesta-sexo-y-orientacion-2026-12-06.md`. Todas las recomendadas salvo la 7. Pendiente llevarlas a la propuesta y ejecutar `/propagate-design-change`.

| # | Tema | Decisión |
|---|---|---|
| S1 | `prob_mujer` | 0,5 |
| S2 | `pesos_orientacion` (hetero / homo / bi) | 90 / 5 / 5 |
| S3 | Fundadores | Sorteo como en un nacimiento, sin forzar |
| S4 | Sexo, orientación y nombre | Se guardan en la ficha |
| S5 | Panel del colono | Muestra el sexo, no la orientación |
| S6 | Elección entre candidatos compatibles | Todos pesan igual |
| S7 | Edad del hombre en la concepción | Tabla de fertilidad propia, en datos (no la recomendada; valores por proponer con [PREGUNTA]) |
| S8 | Listas de nombres | Unas 30 por lista, las propone Claude y revisa el usuario |
| S9 | Aspecto | Sin diferencia por sexo en el greybox |
| S10 | Concordancia con nombre neutro | Por el sexo del colono |

## Séptima ronda (2026-12-06): aprobaciones
| # | Tema | Decisión |
|---|---|---|
| V1 | registro-de-contenido 028 con 8 archivos fuera de tests | Aceptada la desviación (arreglo del cierre del juego por `$ref` cíclico) |
| V2 | Pregunta 11 (condición de muerte del hombre) | Ninguno de los dos sorteado para morir ese día |
| V3 | Pregunta 12 (fertilidad del hombre) | 16→0; 18→1; 50→1; 65→0 |
| V4 | ADR-0025, ADR-0026 y ADR-0027 | **Aprobados** (sin `/architecture-review`; las comprobaciones de motor de ADR-0027 se hacen en su primera historia) |
| V5 | Cambio de sexo y orientación en documentos aprobados | Aprobada la aplicación de la propuesta: `ciclo-de-vida`, `inicio-y-fin`, panel del colono y sus pruebas, y nota en ADR-0005 |
| V6 | Migración a inglés (M-1 a M-6) | Aprobado lanzarla en una sola sesión |

## Octava ronda (2026-12-06): permisos de carpetas nuevas
El usuario da permiso para todas las carpetas nuevas pedidas: `src/Simulation/Settlers/Lifecycle/`, `tests/Simulation.Tests/Settlers/Lifecycle/`, `data/settlers/lifecycle/`, `data/game/text/` y `tools/SimCli`. Además, `src/Content/Locale/` y `src/Presentation/Text/` (N11, ya autorizadas) y `src/Content/Saves/` (ADR-0025).

## Novena ronda (2026-12-06): revisión de arquitectura de los ADR 0014 a 0019 y 0025 a 0027
Veredicto CONCERNS (`docs/20-arquitectura/revision-arquitectura-2026-12-06.md`). El usuario decide con la primera opción (la recomendada) en las ocho; las ~65 preguntas de los borradores esperan a su corrección.

| # | Tema | Decisión |
|---|---|---|
| U1 | Reservas entre sistemas (ADR-0015 D3) | Por comando, con la prioridad como orden de emisión del consumidor; sin cambios en recursos, ADR-0003 ni historia 008 |
| U2 | Invalidación de caché y campos de ruta (ADR-0014) | Cualquier cambio de la rejilla de rutas invalida lo afectado, y el campo se reconstruye desde una copia |
| U3 | Presupuesto del paso en turnos y franjas | Provisional 2 + 1 + 1 ms, tope propio para pasos de frontera, decidir tras SP-6b |
| U4 | Tabla del fotograma de ADR-0017 D11 | Corregirla antes de SP-8 |
| U5 | ADR-0015 | Partirlo: lo independiente de ADR-0014 se aprueba antes; la parte dependiente espera |
| U6 | SP-6b | Hacerla antes de aprobar ADR-0014 |
| U7 | SP-8 | Hacerla antes de aprobar ADR-0017, 0018 y 0019 (juntos) |
| U8 | Render de colonos | Alta de TR-render-004 y decisión en ADR-0018 |

## Décima ronda (2026-12-06): notas y marca de clave ausente
- **Notas posteriores:** aprobadas para los ADR aprobados 0021, 0025, 0026 y 0027 (hechas); las de ADR-0001, 0002, 0003, 0010 y 0011 esperan a aprobar los borradores de los que dependen (0014, 0015, 0028 y 0017 a 0019).
- **Marca `⟦clave⟧`:** el literal del código usa los escapes `⟦` y `⟧`; el test de restos en español no se afloja.

## Reparto de las 16 deudas abiertas
| Deuda | Qué se hace | Motivo si se deja |
|---|---|---|
| TD-113, TD-115, TD-117, TD-118, TD-119, TD-120, TD-121, TD-122 | Se arreglan ahora (TD-117, TD-118 y TD-120: medir e investigar; optimizar solo si es barato y la medida lo pide) | — |
| TD-028 | Se deja | No hay nada que arreglar hasta que cambie la versión de JsonSchema.Net; los tests ya lo cubren |
| TD-079, TD-080, TD-102 | Se dejan | Son reglas sobre tablas de vegetación y montones, que no existen |
| TD-105 | Se deja | Decisión anterior: hasta el cargador de mods; hoy no hay mods compilados |
| TD-112 | Se deja | Pide `Simulation.Preview` o una cuantización en `Presentation`, que no existen |
| TD-114 | Se deja | Cambia la superficie de `ModApi` sin ningún mod que tire azar |
| TD-116 | Se deja | Los huecos que quedan piden un análisis desproporcionado; SimCli verificará el hash entre procesos |
