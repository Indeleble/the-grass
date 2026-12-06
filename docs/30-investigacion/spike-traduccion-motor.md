---
titulo: Spike — Traducción con el motor (comprobaciones pendientes de ADR-0027)
sistema: transversal
estado: borrador
fecha: 2026-12-06
relacionados: [docs/40-decisiones/adr-0027-traduccion.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md, prototypes/spike-traduccion-motor/README.md]
origen: nuevo (comprobaciones de «Compatibilidad con el motor» de ADR-0027)
resultado: concluyente
---

# Spike: traducción con el motor

## Pregunta
¿Se cumplen en Godot 4.7.2 mono (editor y juego exportado de Windows) las comprobaciones que ADR-0027 dejó sin verificar: traducción automática de controles con un `Translation` creado en código, su refresco al cambiar de idioma, el comportamiento con claves que faltan, `CultureInfo` y formato de número, y los glifos del español en la tipografía por defecto?

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-idioma-002 | Textos por clave con respaldo a inglés | ADR-0027 D2, D3 |
| TR-idioma-005 | Ningún texto visible literal en código ni escenas | ADR-0027 D2 |
| Decisión T7 (2026-12-05) | Cambio de idioma sin reiniciar | ADR-0027 D3 |

## Decisiones que alimenta
ADR-0027 (aprobado): tabla «Compatibilidad con el motor», «Qué probar» (1) a (4). El spike no edita el ADR; propone una nota posterior.

## Restricciones
- Diseño aprobado (D6, D7): `Content` lee y funde los PO; `Presentation` compone; `Game` crea `Translation` en código (`AddMessage`) y los entrega a `TranslationServer`. Godot no lee los PO del juego.
- Sin dependencias NuGet (la librería ICU llega con su historia): solo BCL y GodotSharp.
- Prototipo desechable en `prototypes/spike-traduccion-motor/`; nunca entra en `src/`. Base de spikes **v1.1** (parte `godot`, `BASE-VERSION.txt`).
- Sin determinismo que medir (presentación).
- Hardware objetivo: [PREGUNTA] (abierto en R-04) · Máquina de medición: Windows 11 Home 10.0.26300, i7-13700HX, 32 GB, RTX 4070 Laptop; .NET SDK 8.0.428 (host 10.0.15); Godot 4.7.2 stable mono; plantillas de exportación 4.7.2.stable.mono instaladas.
- Arranque: sin sesión de usuario (sesión en paralelo sin ventana); los criterios se fijan aquí antes de medir y no se mueven.

## Opciones
No hay opciones que comparar: se verifica una sola, la del ADR (A. `Translation` en código + `TranslationServer` + traducción automática de `Control`). La comprobación (4) mide además, solo como dato, la vía que el ADR descartó (cargador de PO de Godot desde fuera de `res://`).

## Métricas y criterios (fijados el 2026-12-06, antes de medir)
Lista cerrada. Una pasada por comprobación; la (3) hasta 3 procesos para ver si el resultado es estable. Lo que no está aquí no se mide.

| # | Comprobación | Cómo se mide | Criterio PASS / FAIL |
|---|---|---|---|
| 1 | `Translation` creado en código (`new Translation { Locale }`, `AddMessage`, `TranslationServer.AddTranslation`) traduce un `Label` y un `Button` con `Text` = clave, y se refresca con `TranslationServer.SetLocale` sin recargar la escena | Proyecto Godot del spike, modo `checks`, en el editor (`--headless`). Para cada idioma (`en` y luego `es`, en el mismo proceso), tras 2 fotogramas: `Label.GetTotalCharacterCount()` y `GetMinimumSize()` del `Label` y del `Button` con clave, comparados con los de un control de referencia con el texto literal y `AutoTranslateMode = Disabled`; y `Tr(clave)` / `TranslationServer.Translate(clave)`. Además captura con ventana (modo `capture`) en `en` y en `es` en el mismo proceso | **PASS** si compila con esos nombres de la API de C#, y en los dos idiomas las medidas del control con clave son iguales a las de su referencia literal y distintas entre idiomas, y `Tr` devuelve el texto del idioma activo. **FAIL** en cualquier otro caso |
| 2 | Clave que falta en el idioma activo (`es`) pero está en el de respaldo del proyecto (`en`), y clave que falta en ambos | Mismo modo: `Tr` y un `Label` con cada clave | **PASS** si no hay excepción ni error del motor y el resultado no es vacío (se anota qué devuelve: texto de `en` o la clave). **FAIL** si lanza, deja vacío o rompe el `Label` |
| 3 | Dos `Translation` del mismo idioma añadidos por separado con la misma clave y valores distintos | Dos claves: en una se añade primero A y luego B; en la otra, al revés. Se anota quién gana, en 3 procesos | Sin PASS/FAIL: **ANOTADO** (el diseño no depende de ello). Se anota si es estable |
| 4 | `ResourceLoader.Load` de un `.po` en una ruta absoluta fuera de `res://` | Fichero `prototypes/spike-traduccion-motor/externo/external_es.po` (fuera de `res://`, que es `godot/`), cargado por su ruta absoluta; `GetMessageCount` y `Tr` tras añadirlo | Informativo: **PASS** si carga y traduce; **FAIL** si devuelve null o lanza. No cambia el diseño en ningún caso |
| 5 | `CultureInfo` en el proyecto Godot mono | `CultureInfo.GetCultureInfo` con `en`, `es`, `pt-BR` y `pt_BR`; interruptores `System.Globalization.Invariant` y `UseNls`; formato de `1234.5` con `"N1"` y un `NumberFormatInfo` clonado de la invariante con separadores explícitos | **PASS** si `en`, `es` y `pt-BR` no lanzan y el formato da exactamente `1,234.5` (separadores `,` y `.`) y `1.234,5` (separadores `.` y `,`). `pt_BR` (forma de carpeta del ADR) se anota: si lanza, la carpeta debe traducirse a `pt-BR` antes de crear la cultura |
| 6 | (1), (2) y (5) en el juego exportado (Windows Desktop, `--export-release`) | Mismo programa exportado, modo `checks` (`--headless`) y `capture` | Los mismos criterios. Si las plantillas faltan o la exportación falla: **NO VERIFICADO** con el motivo exacto |
| 7 | Tipografía por defecto con acentos, diéresis, «ñ», «¿» y «¡» | `ThemeDB.FallbackFont.HasChar` para `áéíóúüñÁÉÍÓÚÜÑ¿¡`, y captura del `Label` en `es` | **PASS** si `HasChar` es verdadero para todos y la captura los muestra. **FAIL** si falta alguno |

Cambios posteriores a los criterios: ninguno.

## Plan
- Se construye: escena Godot mínima (`Control` con dos `Label` y dos `Button`), `Main.cs` con los modos `checks` y `capture`, un `.po` externo, `export_presets.cfg` y `scripts/medir.ps1` que hace toda la tanda (compilar, importar, `checks` ×3 en el editor, captura, exportar, `checks` y captura del exportado) y deja cada salida en `resultados/`.
- Se corta: lector de PO propio, ICU, respaldo de `Presentation`, mods, rendimiento.
- Orden: (1)-(5) y (7) en el editor; luego (6).
- Tiempo máximo: una sesión.
- Código: `prototypes/spike-traduccion-motor/` · Salidas: `prototypes/spike-traduccion-motor/resultados/`

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|
| 2026-12-06 11:13 | 895eeab + prototipo sin commit (= d455d6d salvo la comprobación 3) | `powershell -NoProfile -File "…\prototypes\spike-traduccion-motor\scripts\medir.ps1"` | la de «Restricciones» | Todo PASS en editor y exportado; los 9 procesos salen con 0. **Fallo del prototipo:** la comprobación 3 añadía las dos parejas en el mismo orden; se corrige y se repite la tanda |
| 2026-12-06 11:14 | d455d6d | ídem | ídem | Todo PASS en editor (×3) y exportado; 9 procesos con salida 0, sin `ERROR` ni `WARNING` del motor. Es la tanda de referencia |

## Resultados
Archivos: `prototypes/spike-traduccion-motor/resultados/2026-12-06-1114-*` (referencia) y `2026-12-06-1113-*`. **ED** = binario del editor con `--path` (runtime .NET 10.0.15); **EXP** = exportado release Windows x86_64 (`--export-release`, runtime .NET 8.0.34). Godot `4.7.2-stable (official)`, Vulkan. Fallback del proyecto `en`. Cultura de la máquina `es-ES`.

| # | Comprobación | ED | EXP | Prueba |
|---|---|---|---|---|
| 1 | `Translation` en código traduce `Label` y `Button` con clave y se refresca con `SetLocale` | **PASS** (×3) | **PASS** | `en`: 5/5 caracteres, `Label` 40×23 = referencia, `Button` 46×31 = referencia, `Tr` = «Hello». `es` en el mismo proceso, sin recargar: 42/42, 327×23, 136×31, `Tr` = texto `es`. Capturas `*-captura-en.png` y `*-captura-es.png` (ED y EXP): control con clave idéntico a su referencia literal. Compila con `new Translation { Locale = … }`, `Translation.AddMessage`, `TranslationServer.AddTranslation`, `TranslationServer.SetLocale`, `TranslationServer.GetLocale`, `TranslationServer.Translate`, `GodotObject.Tr` y `Control.AutoTranslateMode = AutoTranslateModeEnum.Disabled` |
| 2 | Clave ausente en `es` pero presente en `en` (respaldo del proyecto) | **PASS** | **PASS** | `Tr` devuelve el texto de `en` («Only in English»); el `Label` lo pinta. Sin errores |
| 2 | Clave ausente en todos | **PASS** | **PASS** | `Tr` devuelve la **clave** (`ui.spike.missing`) y el `Label` la pinta tal cual. Sin excepción ni error del motor |
| 3 | Dos `Translation` de `es` con la misma clave | **ANOTADO** | **ANOTADO** | Gana el **primero añadido**, en los dos órdenes (`A→B` da `A`; `B→A` da `B`), igual en los 4 procesos de la tanda de referencia. El motor los guarda en un conjunto: es lo observado, no una garantía |
| 4 | `ResourceLoader.Load` de un `.po` por ruta absoluta fuera de `res://` | **PASS** | **PASS** | Devuelve `Translation` (`Locale = es`, 1 mensaje) y traduce tras `AddTranslation`. Informativo: el diseño no lo usa |
| 5 | `CultureInfo` y formato de número | **PASS** (×3) | **PASS** | Globalización con ICU (ni invariante ni NLS; ningún interruptor activo). `en`, `es` y `pt-BR` se crean. `NumberFormatInfo` clonado de la invariante: `1,234.5` y `1.234,5`. **`pt_BR` no lanza:** devuelve una cultura equivocada (`pt_br`, «Portuguese (Sort Order=br)») |
| 6 | (1), (2) y (5) en el exportado | — | **PASS** | Columna EXP. Plantillas `4.7.2.stable.mono` instaladas; exportación sin errores (`SpikeGodot.exe`, `.pck`, `data_SpikeGodot_windows_x86_64`) |
| 7 | Tipografía por defecto con `áéíóúüñÁÉÍÓÚÜÑ¿¡` | **PASS** | **PASS** | `ThemeDB.FallbackFont` = «Open Sans SemiBold», `HasChar` verdadero para los 16; las capturas `es` los muestran |

NO MEDIDO (fuera de la lista cerrada): la librería ICU (MessageFormat 8.0.0) en el exportado — punto (3) de «Qué probar» del ADR, que exige una dependencia NuGet prohibida en este spike; `TranslationServer.RemoveTranslation`; idiomas con otro alfabeto; rendimiento.

## Hipótesis del ADR
| Afirmación de ADR-0027 sin verificar | Estado | Dato |
|---|---|---|
| Traducción automática de un `Control` con un `Translation` creado en código y su refresco al cambiar de idioma | **CONFIRMADA** | Comprobación 1, ED y EXP |
| Nombres en C# (`TranslationServer.SetLocale`, `Translation.AddMessage`) | **CONFIRMADA** | Compila y se ejecuta |
| `tr` prueba un solo idioma de respaldo, el del proyecto | **CONFIRMADA** (en parte: un nivel) | Comprobación 2: con la clave en `en` devuelve `en`; sin ella, la clave |
| Qué traducción gana entre dos del mismo idioma | **ANOTADA**: la primera añadida (observado, no garantizado) | Comprobación 3 |
| `ResourceLoader.load` de una ruta absoluta fuera de `res://`, editor y exportado | **CONFIRMADA** | Comprobación 4 |
| `CultureInfo` de cada idioma en el exportado | **CONFIRMADA** para `en`, `es`, `pt-BR`; **REFUTADA la forma `pt_BR`** como nombre de cultura | Comprobación 5 |
| Tipografía con los glifos de `es` | **CONFIRMADA** | Comprobación 7 |

## Conclusión
Resultado: **CONCLUYENTE** — todas las comprobaciones con criterio dan **PASS** en el editor y en el exportado de Windows. El diseño de D6 y D7 (`Game` crea un `Translation` por idioma en código y lo entrega a `TranslationServer`) funciona sin cambios.

### Qué cambia en ADR-0027
Nada falla; no hay que cambiar ninguna decisión. Tres precisiones para la implementación:
1. **Código de carpeta frente a nombre de cultura.** `CultureInfo.GetCultureInfo("pt_BR")` no lanza: devuelve en silencio una cultura distinta. Antes de crear el `CultureInfo` (D4, «Números»), el código de carpeta se convierte a BCP 47 (`_` → `-`). Godot sí usa `pt_BR`. Un test debe cubrirlo.
2. **Sustituir, no apilar.** Como gana el primer `Translation` añadido, al recomponer un idioma (mods, recarga) `Game` debe quitar el anterior con `RemoveTranslation` antes de añadir el nuevo; añadir otro encima no cambia lo que se ve. Un `Translation` por idioma y por motor, como dice D6. (`RemoveTranslation` no se midió.)
3. **El respaldo de Godot es redundante pero inofensivo.** Con el catálogo de cada idioma ya completo por `Presentation` (D6), el respaldo de un nivel de Godot nunca actúa; si una clave faltase en todo, Godot pinta la clave sin error, no `⟦clave⟧`: la marca de D3 la pone `Presentation` al volcar, no el motor.

Sigue pendiente el punto (3) de «Qué probar» en su parte ICU: la librería MessageFormat en el exportado, que verifica la historia que la añada.

### Propuesta de nota posterior (la aplica la principal en modo admin; este spike no edita el ADR)
> **Nota posterior (2026-12-06, `spike-traduccion-motor`).** Verificado por ejecución en Godot 4.7.2 mono, editor y exportado de Windows (`docs/30-investigacion/spike-traduccion-motor.md`): un `Translation` creado en código traduce `Label` y `Button` con clave y se refresca con `TranslationServer.SetLocale` sin recargar; nombres de C# confirmados; clave ausente: Godot devuelve el texto del respaldo del proyecto o la propia clave, sin error; entre dos `Translation` del mismo idioma gana el primero añadido (observado), por lo que al recomponer se quita el anterior con `RemoveTranslation`; un PO fuera de `res://` carga con `ResourceLoader.Load` (no se usa); `CultureInfo` de `en`, `es` y `pt-BR` con ICU y formato con `NumberFormatInfo` explícito correctos; `pt_BR` no lanza pero da otra cultura: el código de carpeta se convierte a BCP 47 antes de crear la cultura; la tipografía por defecto (Open Sans SemiBold) tiene los glifos de `es`. Queda sin verificar la librería ICU en el exportado (su historia). En «Compatibilidad con el motor», las filas «Sin verificar» pasan a «Comprobado por ejecución».

### ADR propuesto
Ninguno nuevo: nota posterior en ADR-0027.

## Preguntas nuevas
- Para la historia de `Game`: ¿`TranslationServer.RemoveTranslation` + `AddTranslation` refresca los controles igual que `SetLocale`? (no medido; aparece al recomponer por mods).
- Para la historia de la librería ICU: MessageFormat 8.0.0 en el exportado con runtime .NET 8.0.34 (el editor usa 10.0.15, como ya vio SP-10).

## Revisión
Autorrevisión (sin agentes: sesión sin subagentes).
- ¿Medición justa? Sí: cada control con clave se compara con un control gemelo con el texto literal y sin traducción automática, en el mismo proceso y tras 2 fotogramas; las capturas lo muestran. Un fallo del prototipo en la comprobación 3 (mismo orden en las dos parejas) se detectó en la primera tanda, se corrigió y se repitió la tanda entera; los criterios no se movieron.
- ¿La conclusión se sigue de los datos? Sí para Windows con Vulkan y esta máquina. La comprobación 3 es una observación de 4 procesos sobre un conjunto sin orden garantizado: por eso la recomendación es no depender de ella (quitar antes de añadir).
