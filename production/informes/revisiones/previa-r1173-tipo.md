# Revisión previa: r1173-tipo (obras 035, un solo tipo de acequia con rangos)

Sesión r1175-revisar-tipo, independiente y de solo lectura, 2026-12-30. Diff `main...sesion/r1173-tipo`, commit `6e691da8e` (último con código de producción, `4cac2b9e8`).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (2026-12-30, commit `646aaca01`, solo tests): los 2 hallazgos están cerrados. Lo que sigue es la primera revisión.

Serios 0 · medios 0 · menores 2. **Los datos y el código de producción están bien**; los dos hallazgos son de tests y caben en la vía corta.

## Hallazgos

### 1. Menor: cinco casos de rango pasarían aunque el esquema perdiera su límite
`tests/Simulation.Tests/Content/DitchTypeBindingTests.cs`, `Load_ValueOutOfRange_IsRejectedNamingTheParameter`.

- **Qué pasa:** el test solo pide que algún error contenga la clave. Al cambiar un único valor, estos casos rompen también el orden entre valores, y el mensaje del orden nombra las dos claves.
- **Casos:** `default_ditch_width_m` 0,19 y 1,01; `default_ditch_depth_m` 0,19 y 1,01; `max_ditch_depth_m` 0,49.
- **Escenario:** se borra `"minimum": 0.5` de `max_ditch_depth_m` en el esquema. El caso 0,49 sigue en verde por «max_chosen_ditch_depth_m = 1 must be at most max_ditch_depth_m = 0.49». Un mod con hondos de 0,4 y tope de 0,45 cargaría, fuera del rango aprobado (0,5–3).
- **Importancia de cada uno:** el del tope es el que cuenta, porque nada más protege ese mínimo. En los valores por defecto, el orden y los límites del mínimo y del máximo ya garantizan 0,2–1.
- El criterio pide «un caso por regla» y la ficha lo da por cumplido.
- **Arreglo:**
  1. Comprobar en ese test que el error es del esquema y no del orden (el del orden dice «must be at most»).
  2. Añadir el tope en su borde inferior: 0,5 pasa y 0,49 no, con el hondo mínimo, el de por defecto y el máximo elegible en 0,4.
- **Comprobado por lectura** (`ValidationPipeline.CrossCheck` corre en cuanto el esquema pasa); no he ejecutado la mutación. Los otros once casos no rompen el orden y sí prueban el esquema.

### 2. Menor: quedan nombres del tipo que ya no existe
El criterio dice que los tests que usaban `narrow` pasan a `earth`.

- `tests/Simulation.Tests/Content/DitchTypeBindingTests.cs:159`: `narrow => narrow[Width] = 0.505m`. En el resto del archivo es ya `type`.
- `tests/Simulation.Tests/HydraulicWorks/DitchBedTests.cs:19`: la constante `Narrow`, con sus usos. La rama toca ese mismo bloque. `Earth` o `Type` valen; sus medidas (0,5 × 0,3 m, tope 1,2) se quedan.

**Casos parecidos, buscados en `src`, `tests`, `tools` y `data`:** ninguno más. `DitchFieldTests` y `ChannelWaterMaps` usan `Narrow` y `Wide` para anchos puestos a mano, no para el tipo.

## Comprobado
- **Filtro sin modelo:** `comprobar-antes-de-revisar.ps1` completo en r1173, 0 avisos. Las 18 deudas que lista coinciden solo por carpeta.
- **Tests** (Debug, r1173): 189 de tipos de acequia, `HydraulicWorks`, `SessionDitch*`, `ChannelMouth` y contenido base; 0 fallos.
- **No repetido:** batería rápida entera, lentas y SimCli con río. Valen los de la ficha: después de ellos solo cambian un comentario de test y la propia ficha.
- **Valores:** los diez de `earth` y los rangos del esquema son los de «Parámetros» de la especificación, y las claves, las del glosario.
- **Conversión:** cada clave va a su propiedad y unidad. Las diez entran en el hash del contenido, con un test por cada una.
- **Orden:** mínimo ≤ defecto ≤ máximo elegible ≤ tope, en ancho y en hondo. La toma mínima no necesita regla cruzada: su máximo (0,2) es el menor hondo posible.
- **Pendiente 0:** carga como 0/1 y `DitchBed` la admite.
- **Quién lee el tipo:** `DitchBed` y `BuildDitchHandler` siguen con `WidthCm` y `DepthUnits`, ahora el valor por defecto, como pide la ficha. El guardado busca el tipo por nombre; ningún archivo del repositorio guarda `narrow` ni `wide`.
- **Valores esperados del agua:** no cambian. `SessionDitchesValleyTests` cava 0,5 m en vez de 0,3, y la ficha lo explica.
- **Orden de commits:** el test va antes que la implementación y el fallo inicial es de aserción.
- **Alcance:** 4 archivos de producción.

## Apuntado, con destino (no solucionable en esta rama)
- **Dibujo de menos de 0,5 m de ancho:** el esquema admite ya un tipo de mod con 0,2 m por defecto, y el campo del terreno, con muestras de 0,25 m, lo dibujaría a trozos. Ya lo recogen las historias 042, 043 y 045. Hoy no hay herramienta que lo construya.
- **La orden no lleva tamaño y nadie aplica aún los rangos al jugador:** historias 039 y 040.

## Para la principal
- La rama no cambia el estado de la partida: tras el arreglo, que es solo de tests, no hace falta repetir el hash con río ni el soak.
- Al integrar: fila 035 de la épica y estado de la 039, que está «Bloqueada (035)».
- **Para el usuario, al cerrar:** `schema_version` sigue en 1 sin migración, y los nombres nuevos de `DitchType`. Recomiendo aceptar las dos.
