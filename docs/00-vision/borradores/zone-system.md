# Sistema de Zonas, Subzonas y Flujos de Producción
**Estado:** borrador de entrada (material del usuario). La mención anterior a una migración a Unreal Engine está obsoleta: el proyecto usa Godot 4 con C#.
**Última actualización:** 2026-11-21 (nota de actualización)

> **Nota de actualización (2026-11-21).** Donde choca con `docs/00-vision/descripcion-del-juego.md`, manda la descripción. El destino de cada sección está en `docs/10-sistemas/trazabilidad-borradores.md`. La fórmula de eficiencia de este archivo se unifica con las de `colonist-attributes.md` y `agriculture.md` en `colonos/trabajo` (C13).

---

## Concepto Central

El mundo de juego se organiza en **zonas** — áreas delimitadas por el jugador que agrupan edificios, subzonas y espacios de trabajo bajo un mismo propósito. La zona no tiene funcionalidad por sí sola: la obtiene de lo que el jugador coloca dentro de ella.

La funcionalidad emerge de la **combinación de subzonas y edificios**:
- Una subzona de almacén de troncos + un edificio de trabajadores = zona de tala de madera.
- Añadir una subzona de corte = zona de tala + producción de tablas.
- Añadir un almacén de serrín = la zona también captura y almacena ese subproducto.

Este sistema define la economía del juego: qué se produce, cuánto, quién lo hace y qué sobra.

---

## Jerarquía: Zona → Subzona / Edificio

```
ZONA (área delimitada por el jugador)
├── SUBZONAS (espacios exteriores con función específica)
│     ├── Almacén de troncos
│     ├── Zona de corte exterior
│     └── Almacén de serrín
└── EDIFICIOS (estructuras cerradas diseñadas en el editor)
      ├── Edificio de trabajadores (4x4m mínimo)
      └── (futuros: oficina, taller cubierto...)
```

### Zona
- Área delimitada libremente por el jugador (forma libre o rectangular).
- Tiene un **tipo** asignado que guía al jugador sobre qué puede contener, pero no impone restricciones duras:
  - **Trabajo / Producción** — extracción, manufactura, procesado.
  - **Vivienda** — residencia de colonos.
  - **Almacenamiento** — depósito general de recursos.
  - **Recreacional / Social** — plazas, parques, espacios comunitarios.
  - **Genérica** — sin tipo fijo, el jugador decide libremente.
- La funcionalidad real de la zona la determinan sus contenidos, no su tipo.

### Subzona
- Área designada **exterior** (sin muros ni tejado) dentro de una zona.
- Se delimita dentro de la zona principal con un propósito específico.
- Tiene escala física real: una subzona de almacén de troncos debe ser proporcional al volumen de troncos que puede albergar.
- **Otorga capacidades a la zona:** sin almacén de troncos no hay dónde depositar la madera talada; sin zona de corte no se pueden producir tablas.
- Ejemplos de subzonas:
  - Pila de troncos (almacenamiento de madera en bruto)
  - Mesa de corte exterior / zona de serrado al aire libre
  - Almacén de serrín / residuos
  - Corral (ganado)
  - Bancales de cultivo
  - Zona de secado (cueros, hierbas, fruta)
  - Hoguera / fogón exterior
  - Zona de compostaje

### Edificio
- Estructura cerrada que se debe generar proceduralmente. Hay que hacer un analisis y diseño sobre generacion procedural de edificios.
- Se coloca dentro de la zona una vez diseñado.
- Tendra una funcion determinada
- El tamaño del edificio determina la capacidad para albergar trabajadores.

---

## Capacidad de Trabajadores

La cantidad de trabajadores que puede tener una zona se determina por el **tamaño del edificio destinado a los trabajadores** dentro de esa zona.

### Fórmula base
```
Trabajadores = (metros cuadrados del edificio) / 4
```

| Tamaño del edificio | Trabajadores |
|---|---|
| 4×4 m (16 m²) — **mínimo** | 4 trabajadores |
| 4×6 m (24 m²) | 6 trabajadores |
| 6×6 m (36 m²) | 9 trabajadores |
| 6×8 m (48 m²) | 12 trabajadores |

- El edificio de trabajadores de tamaño mínimo es **4×4 m → 4 trabajadores**.
- Para aumentar la capacidad hay que ampliar o reformar el edificio.
- No todos los trabajadores tienen que estar activos simultáneamente — la zona puede operar con menos colonos asignados, pero a menor eficiencia.

---

## Cómo Abre el Jugador el Editor de Zona

1. El jugador **delimita una zona** sobre el terreno (forma libre o rectangular).
2. Le asigna un **tipo** (opcional, orientativo).
3. En cualquier momento posterior, el jugador hace **clic dentro de la zona** → se abre el **editor de zona**.
4. Desde el editor de zona puede:
   - **Añadir subzonas:** delimita subáreas dentro de la zona y les asigna su tipo (almacén de troncos, zona de corte...).
   - **Colocar edificios:** carga un diseño guardado del editor de edificios y lo posiciona dentro de la zona.
   - **Ver la funcionalidad actual:** el sistema muestra qué capacidades tiene la zona según su contenido actual.
   - **Ver qué falta:** si quiere ampliar la funcionalidad, el sistema sugiere qué subzonas o edificios añadir.
5. Los cambios se aplican al confirmar. Los colonos construyen o acondicionen lo necesario.

---

## Funcionalidad Emergente

La zona calcula su funcionalidad sumando las capacidades de todo lo que contiene.

### Ejemplo completo: Zona maderera

**Paso 1 — Solo subzona de almacén de troncos:**
```
Zona contiene: [Pila de troncos]
Funcionalidad: Puede recibir y almacenar troncos
               (pero nadie los tala ni los procesa aún)
```

**Paso 2 — Añadir edificio de trabajadores (4×4):**
```
Zona contiene: [Pila de troncos] + [Edificio trabajadores 4×4]
Funcionalidad: ✓ Tala de madera (4 trabajadores)
               ✓ Almacenamiento de troncos
Producción:    Troncos → Pila de troncos
```

**Paso 3 — Añadir subzona de corte:**
```
Zona contiene: [Pila de troncos] + [Edificio trabajadores 4×4] + [Zona de corte]
Funcionalidad: ✓ Tala de madera (4 trabajadores)
               ✓ Almacenamiento de troncos
               ✓ Producción de tablas (trabajadores se reparten entre tala y corte)
Producción:    Árboles → Troncos → Tablas
```

**Paso 4 — Añadir almacén de serrín:**
```
Zona contiene: [Pila de troncos] + [Edificio 4×4] + [Zona de corte] + [Almacén serrín]
Funcionalidad: ✓ Tala de madera
               ✓ Almacenamiento de troncos
               ✓ Producción de tablas
               ✓ Captura de serrín (subproducto)
Producción:    Árboles → Troncos → Tablas
Subproducto:   Serrín → Almacén de serrín (disponible para transporte)
```

Si no hay almacén de serrín, el serrín **se pierde** — no se acumula en ningún sitio.

---

## Flujos de Producción y Subproductos

### Principio
Cada proceso productivo genera:
- **Producto principal** — lo que se busca producir.
- **Subproductos** — residuos o materiales secundarios del proceso.

Los subproductos solo se capturan si la zona tiene **espacio de almacenamiento designado** para ellos. Si no, se pierden o generan suciedad/ineficiencia.

### Subproductos y su valor

| Proceso | Producto principal | Subproductos | Uso del subproducto |
|---|---|---|---|
| Tala y corte de madera | Troncos, tablas | Serrín, astillas | Compostaje, combustible |
| Fundición de metal | Metal en bruto | Escoria | Construcción (relleno), desecho |
| Agricultura | Cultivo | Paja, residuos vegetales | Compostaje, ganadería |
| Ganadería | Carne, cuero, lana, leche | Estiércol | Abono, compostaje |
| Cocina / hornos | Comida cocinada | Ceniza | Abono, producción de jabón |
| Alfarería | Cerámica | Fragmentos de arcilla | Relleno, desecho |
| Carpintería fina | Muebles, herramientas de madera | Virutas | Compostaje, combustible |

### Captura de subproductos
- Cada subproducto requiere su propia **subzona de almacenamiento** designada.
- El jugador decide conscientemente qué subproductos captura y cuáles descarta.
- Capturar subproductos requiere espacio en la zona y colonos que lo gestionen.
- Con el tiempo, los subproductos encadenados crean **redes de producción** complejas.

### Ejemplo de red: del serrín al compost
```
Zona maderera → produce serrín → Almacén de serrín
                                        ↓
                              Transportista lo recoge
                                        ↓
                              Zona de compostaje
                              (serrín + estiércol + residuos vegetales)
                                        ↓
                                     Compost
                                        ↓
                              Zona agrícola → mejora del suelo
```

---

## Escala Física de las Subzonas

Las subzonas tienen dimensiones mínimas realistas según lo que almacenan o procesan.

| Subzona | Escala mínima | Razón |
|---|---|---|
| Pila de troncos | 4×6 m | Los troncos miden 2-4m de largo; la pila ocupa volumen real |
| Zona de corte exterior | 3×4 m | Espacio para sierra y manejo del tronco |
| Almacén de serrín | 2×2 m | Volumen del subproducto |
| Bancal de cultivo | 1×4 m mínimo | Un bancal estándar de huerto |
| Corral pequeño | 4×4 m mínimo | Espacio mínimo para 2-4 animales |
| Zona de compostaje | 2×3 m | Volumen necesario para proceso de compostaje |

Estas dimensiones están en metros reales (1 celda = 1 metro).

---

## Capacidad y Eficiencia

- La **eficiencia** de una zona depende de la proporción entre trabajadores, subzonas y edificios.
- Una zona con muchos trabajadores pero poca capacidad de almacenamiento crea cuellos de botella.
- Una zona con mucho espacio pero pocos trabajadores infrautiliza el espacio.
- El jugador debe balancear estos factores para optimizar la producción.
- El sistema muestra indicadores de eficiencia por zona (producción actual vs. capacidad máxima).

---

## Flujos de Producción a Diseñar

Esta es la lista inicial de flujos que habrá que implementar. Cada uno requiere definir subzonas, edificios, assets funcionales, productos y subproductos.

### Madera
- [ ] Tala → Troncos
- [ ] Corte de troncos → Tablas / Serrín
- [ ] Carpintería → Muebles, herramientas, estructuras / Virutas

### Piedra y minerales
- [ ] Cantera → Piedra en bruto / Grava /Arena
- [ ] Pozo arcilla → Arcilla
- [ ] Talla de piedra → Piedra trabajada / Fragmentos
- [ ] Fundición → Metal en bruto / Escoria

### Agricultura
- [ ] Bancal → Cultivo (variable por especie) / Residuos vegetales
- [ ] Almacén → Conservación de alimentos
- [ ] Procesado → Harina, aceite, conservas / Subproductos varios

### Ganadería
- [ ] Corral → Carne, cuero, lana, leche, huevos / Estiércol
- [ ] Curtido → Cuero tratado / Residuos
- [ ] Textil → Tejidos / Hilos sobrantes

### Ciclos ecológicos
- [ ] Compostaje → Compost (de serrín + estiércol + residuos vegetales)
- [ ] Vermicultura → Humus (de compost + lombrices)
- [ ] Vivero → Plántulas (para reforestación y cultivo)

---

## Asignación de Trabajadores

Las zonas generan los puestos de trabajo (Job). El job contendra toda la informacion suficiente para que el colono realice la tarea (lugar al que acudir, horario, acciones, rutas, animaciones). Un colono recibira ese Job que se integrara en su programacion (revisar implementacion de las tareas para colonos). Los colonos se asignan a zonas **automáticamente** desde el pool de colonos libres. No es necesaria intervención manual del jugador para que la zona funcione.

### Priorización por atributos
Cada puesto de trabajo dentro de un edificio o subzona tiene un **atributo principal** asociado. El sistema prioriza a los colonos cuyos atributos encajan mejor con el puesto:

| Tipo de puesto | Atributo prioritario |
|---|---|
| Tala de madera | Fuerza |
| Talla / carpintería fina | Destreza |
| Coordinación / supervisión | Inteligencia |
| Transporte de cargas | Resistencia |
| Agricultura / cuidado de plantas | Conocimiento natural (TBD) |
| Cuidado de animales | Empatía / Conocimiento natural (TBD) |
| Investigación | Inteligencia |
| Medicina | Inteligencia + Destreza |

El sistema no excluye a colonos sin el atributo óptimo — simplemente los prioriza por último. Si no hay nadie con el atributo ideal disponible, se asigna el siguiente mejor candidato.

> **Nota de diseño:** El sistema de atributos de los colonos requiere su propio documento de diseño. Los atributos listados aquí son preliminares y deben definirse en detalle (escala, cuántos atributos hay, cómo se desarrollan).

### Proceso de asignación automática
1. La zona calcula cuántos trabajadores necesita según sus edificios.
2. Busca en el pool de colonos libres los que tienen el atributo adecuado.
3. Los asigna en orden de compatibilidad (mejor atributo primero).
4. Si hay escasez de colonos libres, la zona opera con menos trabajadores a menor eficiencia.
5. Si un colono asignado tiene necesidades urgentes (hambre, descanso), se ausenta temporalmente y vuelve cuando las cubre.

---

## Distribución Interna de Trabajadores

Cuando una zona tiene varios procesos simultáneos (ej: tala + corte de madera), los trabajadores se distribuyen **automáticamente según los cuellos de botella activos**. El jugador puede sobreescribir esta distribución si lo desea.

### Ajuste manual (opcional)
Desde el panel de la zona el jugador puede:
- Ver la distribución actual de trabajadores por proceso.
- Ajustar con sliders la proporción deseada.
- Fijar un reparto y que el sistema lo respete aunque cambie la demanda.

```
Zona [Aserradero] — 4 trabajadores
  Tala de troncos:  ███░  3
  Corte en tablas:  █░░░  1
  [modo: automático | fijar reparto]
```

---

## Almacenamiento: Local y Global

El sistema de almacenamiento tiene **dos niveles**:

### Almacenamiento local (dentro de la zona)
- Subzonas de almacenamiento propias de la zona (pila de troncos, almacén de serrín...).
- Solo la zona que los produce deposita aquí por defecto.
- Acceso rápido para los trabajadores de la zona.
- Capacidad limitada al espacio físico de la subzona.

### Almacenamiento global (almacenes centrales de la colonia)
- Zonas de tipo **Almacén general** accesibles por toda la colonia.
- Varias zonas productivas pueden depositar y retirar del mismo almacén global.
- Los transportistas son el puente entre el almacenamiento local y el global.

### Flujo típico
```
Zona maderera                     Almacén global
[Pila de troncos local]  →  Transportistas  →  [Almacén central de madera]
                                                        ↓
                                              Zona de construcción
                                              (retira troncos para construir)
```

---

## Transportistas

Los transportistas son un **rol específico** de colono, con sus propios atributos relevantes:
- **Resistencia** — cuánto peso pueden cargar y durante cuánto tiempo.
- **Velocidad** — qué tan rápido se mueven entre zonas.

### Responsabilidades
- Mover recursos del almacenamiento local de una zona al almacén global.
- Mover recursos del almacén global a zonas que los demandan.
- Llevar subproductos desde zonas productoras a zonas que los consumen (ej: serrín → compostera).

### Sin transportistas, el flujo se rompe
Si no hay colonos asignados al rol de Transportista, los recursos se acumulan en los almacenes locales de cada zona sin llegar al resto de la colonia. Es uno de los cuellos de botella más comunes de gestión.

---

## Prioridades de Producción

El jugador tiene dos mecanismos para controlar qué produce cada zona y cuánto:

### 1. Prioridad por proceso
Cada proceso dentro de una zona tiene un nivel de prioridad (baja / media / alta). El sistema asigna más trabajadores a los procesos de mayor prioridad.

```
Zona [Aserradero]
  Tala de troncos:  ●●○  prioridad media
  Corte en tablas:  ●●●  prioridad alta
  → más colonos van al corte
```

### 2. Límites de stock
El jugador puede fijar un máximo de unidades a almacenar de cada producto. Cuando se alcanza el límite, ese proceso se pausa y los trabajadores se redistribuyen al siguiente proceso prioritario.

```
Troncos:  almacenar hasta [50 unidades] → cuando hay 50, todos pasan a cortar
Tablas:   sin límite
```

Ambos mecanismos funcionan juntos. Las prioridades orientan el trabajo en condiciones normales; los límites de stock evitan acumulaciones innecesarias y gestionan cuellos de botella.
